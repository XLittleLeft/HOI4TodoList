using System.Drawing.Drawing2D;
using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI.Controls
{
    public sealed class DecisionsViewControl : UserControl
    {
        private enum DecisionFilter
        {
            All,
            TimedActive,
            Available,
            Completed
        }

        private readonly GameEngine _engine;
        private DecisionFilter _filter = DecisionFilter.All;
        private string? _selectedDecisionId;

        private readonly DecisionsCanvasControl _canvas;
        private readonly Panel _inspectorPanel;
        private readonly Panel _toolbarPanel;
        private readonly CheckBox _chkShowLocked;
        private readonly TextBox _txtSearch;
        private readonly Dictionary<DecisionFilter, Button> _filterButtons = new();

        public event Action<DecisionItem?>? RequestEditDecision;
        public event Action<DecisionCategory?>? RequestEditCategory;
        public event Action<string>? RequestNavigateToFocus;

        public DecisionsViewControl(GameEngine engine)
        {
            _engine = engine;
            Dock = DockStyle.Fill;
            BackColor = Hoi4Theme.BgWindow;
            DoubleBuffered = true;

            // Top action/filter toolbar
            _toolbarPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Hoi4Theme.BgPanelAlt,
                Padding = new Padding(10, 7, 10, 7)
            };
            _toolbarPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(Hoi4Theme.BorderSteel, 1f);
                e.Graphics.DrawLine(pen, 0, _toolbarPanel.Height - 1, _toolbarPanel.Width, _toolbarPanel.Height - 1);
            };

            int tx = 10;
            tx = AddFilterButton("全部决议", DecisionFilter.All, tx, 82);
            tx = AddFilterButton("倒计时中", DecisionFilter.TimedActive, tx + 6, 82);
            tx = AddFilterButton("可执行", DecisionFilter.Available, tx + 6, 70);
            tx = AddFilterButton("已完成", DecisionFilter.Completed, tx + 6, 70);

            _txtSearch = new TextBox
            {
                Location = new Point(tx + 12, 10),
                Width = 155,
                PlaceholderText = "搜索决议标题...",
                BorderStyle = BorderStyle.FixedSingle
            };
            Hoi4Theme.StyleInputControl(_txtSearch);
            _txtSearch.TextChanged += (_, _) => RefreshView();
            _toolbarPanel.Controls.Add(_txtSearch);

            _chkShowLocked = new CheckBox
            {
                Text = "显示未解锁国策决议",
                Checked = _engine.State.ShowLockedFocusDecisions,
                AutoSize = true,
                Location = new Point(_txtSearch.Right + 12, 13),
                ForeColor = Hoi4Theme.TextSecondary,
                Font = Hoi4Theme.FontSmall,
                Cursor = Cursors.Hand
            };
            _chkShowLocked.CheckedChanged += (_, _) =>
            {
                _engine.State.ShowLockedFocusDecisions = _chkShowLocked.Checked;
                StorageService.Save(_engine.State);
                RefreshView();
            };
            _toolbarPanel.Controls.Add(_chkShowLocked);

            var btnNewCat = new Button
            {
                Text = "+ 新建分类",
                Size = new Size(96, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(_toolbarPanel.Width - 212, 8)
            };
            Hoi4Theme.StyleNativeButton(btnNewCat);
            btnNewCat.Click += (_, _) => RequestEditCategory?.Invoke(null);
            _toolbarPanel.Controls.Add(btnNewCat);

            var btnNewDec = new Button
            {
                Text = "+ 新建决议",
                Size = new Size(102, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(_toolbarPanel.Width - 110, 8)
            };
            Hoi4Theme.StyleNativeButton(btnNewDec, gold: true);
            btnNewDec.Click += (_, _) => RequestEditDecision?.Invoke(null);
            _toolbarPanel.Controls.Add(btnNewDec);

            // Split main area: Left Decisions List + Right Inspector Panel
            var body = new SplitContainer
            {
                Size = new Size(1100, 650),
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                BackColor = Hoi4Theme.BorderDark,
                SplitterWidth = 4
            };
            body.Panel1MinSize = 320;
            body.Panel2MinSize = 280;

            _canvas = new DecisionsCanvasControl(_engine) { Dock = DockStyle.Fill };
            _canvas.DecisionSelected += id =>
            {
                _selectedDecisionId = id;
                RebuildInspector();
            };
            _canvas.RequestEditDecision += dec => RequestEditDecision?.Invoke(dec);
            _canvas.RequestEditCategory += cat => RequestEditCategory?.Invoke(cat);
            body.Panel1.Controls.Add(_canvas);

            _inspectorPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Hoi4Theme.BgPanelAlt,
                AutoScroll = true,
                Padding = new Padding(0)
            };
            int lastInspectorW = 0;
            _inspectorPanel.SizeChanged += (_, _) =>
            {
                int curW = _inspectorPanel.ClientSize.Width;
                if (curW > 120 && Math.Abs(curW - lastInspectorW) > 6)
                {
                    lastInspectorW = curW;
                    RebuildInspector();
                }
            };
            body.Panel2.Controls.Add(_inspectorPanel);

            Controls.Add(body);
            Controls.Add(_toolbarPanel);

            HandleCreated += (_, _) =>
            {
                BeginInvoke(() =>
                {
                    if (body.Width > 760)
                    {
                        body.SplitterDistance = (int)(body.Width * 0.63);
                    }
                    lastInspectorW = _inspectorPanel.ClientSize.Width;
                    RebuildInspector();
                });
            };

            // Select first active mission by default for immediate clarity
            _selectedDecisionId = _engine.State.Decisions.FirstOrDefault(d => d.Status == DecisionStatus.InProgress)?.Id
                ?? _engine.State.Decisions.FirstOrDefault()?.Id;
            UpdateFilterStyles();
            RefreshView();
        }

        private int AddFilterButton(string text, DecisionFilter filter, int x, int w)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, 8),
                Size = new Size(w, 30)
            };
            Hoi4Theme.StyleNativeButton(btn);
            btn.Click += (_, _) =>
            {
                _filter = filter;
                UpdateFilterStyles();
                RefreshView();
            };
            _toolbarPanel.Controls.Add(btn);
            _filterButtons[filter] = btn;
            return x + w;
        }

        private void UpdateFilterStyles()
        {
            foreach (var kv in _filterButtons)
            {
                Hoi4Theme.StyleNativeButton(kv.Value, gold: kv.Key == _filter);
            }
        }

        public void RefreshView()
        {
            if (_selectedDecisionId is null || _engine.GetDecision(_selectedDecisionId) is null)
            {
                _selectedDecisionId = _engine.State.Decisions.FirstOrDefault(d => d.Status == DecisionStatus.InProgress)?.Id
                    ?? _engine.State.Decisions.FirstOrDefault()?.Id;
            }
            _chkShowLocked.Checked = _engine.State.ShowLockedFocusDecisions;
            _canvas.SetQuery(_filter.ToString(), _txtSearch.Text.Trim(), _selectedDecisionId);
            _canvas.Invalidate();
            RebuildInspector();
        }

        public void TickVisualRefresh()
        {
            _canvas.Invalidate();
            UpdateInspectorCountdownOnly();
        }

        private Label? _lblInspectorCountdown;
        private Panel? _pnlInspectorProgress;

        private void UpdateInspectorCountdownOnly()
        {
            if (_selectedDecisionId is null || _lblInspectorCountdown is null || _lblInspectorCountdown.IsDisposed) return;
            var dec = _engine.GetDecision(_selectedDecisionId);
            if (dec is null) return;

            if (dec.Status == DecisionStatus.InProgress)
            {
                string prefix = dec.SyncWithNaturalDay
                    ? $"⏱ 今日剩余（24:00截止，已过 {(1.0 - dec.RemainingSeconds / 86400.0):P0}）："
                    : (dec.Type == DecisionType.TimedMission ? "⏱ 截止倒计时：" : "⏳ 执行剩余：");
                _lblInspectorCountdown.Text = prefix + GameEngine.FormatDuration(dec.RemainingSeconds);
                _pnlInspectorProgress?.Invalidate();
            }
            else if (dec.Status == DecisionStatus.Cooldown)
            {
                _lblInspectorCountdown.Text = "❄ 冷却剩余：" + GameEngine.FormatDuration(dec.CooldownRemainingSeconds);
                _pnlInspectorProgress?.Invalidate();
            }
        }

        private void RebuildInspector()
        {
            _inspectorPanel.SuspendLayout();
            _inspectorPanel.AutoScrollPosition = Point.Empty;
            _inspectorPanel.Controls.Clear();
            _lblInspectorCountdown = null;
            _pnlInspectorProgress = null;

            var dec = _engine.GetDecision(_selectedDecisionId);
            if (dec is null)
            {
                var empty = new Label
                {
                    Text = "点击左侧任意决议查看详细简报、勾选完成条件或执行管理。\n\n将鼠标悬停在左侧决议条上即可直接预览钢铁雄心4风格的实时浮窗提示！",
                    ForeColor = Hoi4Theme.TextSecondary,
                    Font = Hoi4Theme.FontBody,
                    Dock = DockStyle.Top,
                    Height = 120,
                    Padding = new Padding(12)
                };
                _inspectorPanel.Controls.Add(empty);
                _inspectorPanel.ResumeLayout();
                return;
            }

            var cat = _engine.GetCategory(dec.CategoryId);
            bool unlocked = _engine.IsDecisionUnlocked(dec);
            int y = 12;
            // Reserve room for vertical scrollbar so horizontal scrollbar never appears
            int w = Math.Max(220, _inspectorPanel.ClientSize.Width - 36);

            // Header badge panel
            var headerCard = new Panel
            {
                Location = new Point(12, y),
                Size = new Size(w, 72),
                BackColor = Color.Transparent
            };
            headerCard.Paint += (_, e) =>
            {
                Hoi4Theme.DrawBevelPanel(e.Graphics, new Rectangle(0, 0, headerCard.Width, headerCard.Height),
                    Color.FromArgb(44, 54, 62), Color.FromArgb(26, 33, 39), Hoi4Theme.BrassMid, goldTrim: true, drawRivets: true);
                Hoi4Icons.DrawEmblemBadge(e.Graphics, new Rectangle(12, 16, 40, 40), dec.Icon,
                    unlocked ? Hoi4Theme.BrassBright : Hoi4Theme.TextMuted, locked: !unlocked, goldRim: unlocked);

                TextRenderer.DrawText(e.Graphics, dec.Title, Hoi4Theme.FontTitle,
                    new Rectangle(62, 12, headerCard.Width - 74, 24), Hoi4Theme.TextGold,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                string sub = $"{GameEngine.GetDecisionTypeLabel(dec.Type)}  ·  分类：{cat?.Name ?? "未分类"}";
                TextRenderer.DrawText(e.Graphics, sub, Hoi4Theme.FontSmall,
                    new Rectangle(62, 38, headerCard.Width - 74, 20), Hoi4Theme.TextSecondary,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            _inspectorPanel.Controls.Add(headerCard);
            y += 82;

            // Live Countdown Section (when applicable)
            if (dec.Type != DecisionType.Standard || dec.Status == DecisionStatus.Cooldown)
            {
                string cText = dec.Status switch
                {
                    DecisionStatus.InProgress when dec.SyncWithNaturalDay => $"⏱ 今日剩余（24:00截止，已过 {(1.0 - dec.RemainingSeconds / 86400.0):P0}）：{GameEngine.FormatDuration(dec.RemainingSeconds)}",
                    DecisionStatus.Completed when dec.SyncWithNaturalDay => $"✓ 今日打卡已完成（次日 00:00 自动刷新新一轮）",
                    DecisionStatus.InProgress when dec.Type == DecisionType.TimedMission => $"⏱ 截止倒计时：{GameEngine.FormatDuration(dec.RemainingSeconds)}",
                    DecisionStatus.InProgress => $"⏳ 执行剩余：{GameEngine.FormatDuration(dec.RemainingSeconds)}",
                    DecisionStatus.Cooldown => $"❄ 冷却剩余：{GameEngine.FormatDuration(dec.CooldownRemainingSeconds)}",
                    DecisionStatus.Failed => "✕ 该限时任务已逾期超时",
                    DecisionStatus.Completed => $"✓ 已于 {dec.LastCompletedAt:MM-dd HH:mm} 完成",
                    _ => $"⏱ 预设时长：{GameEngine.FormatDuration(dec.DurationSeconds)}"
                };

                _lblInspectorCountdown = new Label
                {
                    Text = cText,
                    Location = new Point(14, y),
                    Size = new Size(w, 22),
                    Font = Hoi4Theme.FontBodyBold,
                    ForeColor = dec.Type == DecisionType.TimedMission && dec.Status == DecisionStatus.InProgress
                        ? Hoi4Theme.TextAmber
                        : (dec.Status == DecisionStatus.Failed ? Hoi4Theme.TextRed : Hoi4Theme.TextGreen)
                };
                _inspectorPanel.Controls.Add(_lblInspectorCountdown);
                y += 24;

                if (dec.Status == DecisionStatus.InProgress || dec.Status == DecisionStatus.Cooldown)
                {
                    _pnlInspectorProgress = new Panel
                    {
                        Location = new Point(14, y),
                        Size = new Size(w, 16)
                    };
                    _pnlInspectorProgress.Paint += (_, e) =>
                    {
                        double ratio;
                        Color c1, c2;
                        if (dec.Status == DecisionStatus.Cooldown)
                        {
                            ratio = 1.0 - dec.CooldownRemainingSeconds / Math.Max(1, dec.CooldownSeconds);
                            c1 = Color.FromArgb(40, 102, 146);
                            c2 = Hoi4Theme.TextCyan;
                        }
                        else if (dec.Type == DecisionType.TimedMission)
                        {
                            ratio = dec.RemainingSeconds / Math.Max(1, dec.DurationSeconds);
                            c1 = Hoi4Theme.MissionBarStart;
                            c2 = Hoi4Theme.MissionBarEnd;
                        }
                        else
                        {
                            ratio = 1.0 - dec.RemainingSeconds / Math.Max(1, dec.DurationSeconds);
                            c1 = Hoi4Theme.ActiveBarStart;
                            c2 = Hoi4Theme.ActiveBarEnd;
                        }
                        Hoi4Theme.DrawProgressBar(e.Graphics, new Rectangle(0, 0, _pnlInspectorProgress.Width, _pnlInspectorProgress.Height),
                            ratio, c1, c2, $"{ratio:P0}");
                    };
                    _inspectorPanel.Controls.Add(_pnlInspectorProgress);
                    y += 24;
                }
            }

            // Primary Action Buttons Row
            bool canRun = _engine.CanExecuteOrCompleteDecision(dec, out string blockReason);
            string mainText = GetPrimaryActionText(dec, unlocked);
            var btnPrimary = new Button
            {
                Text = mainText,
                Location = new Point(12, y),
                Size = new Size(w, 34),
                Enabled = canRun || dec.Status == DecisionStatus.Failed
            };
            if (dec.Status == DecisionStatus.Failed)
            {
                btnPrimary.Text = "↺ 重新挑战此限时任务";
                Hoi4Theme.StyleNativeButton(btnPrimary, gold: true);
                btnPrimary.Click += (_, _) => _engine.RestartOrResetDecision(dec.Id);
            }
            else
            {
                Hoi4Theme.StyleNativeButton(btnPrimary, green: canRun);
                btnPrimary.Click += (_, _) => _engine.ExecuteOrCompleteDecision(dec.Id);
            }
            _inspectorPanel.Controls.Add(btnPrimary);
            y += 40;

            if (!canRun && dec.Status != DecisionStatus.Failed && !string.IsNullOrEmpty(blockReason))
            {
                var lblReason = new Label
                {
                    Text = $"✕ {blockReason}",
                    Location = new Point(14, y),
                    Size = new Size(w, 20),
                    Font = Hoi4Theme.FontSmall,
                    ForeColor = Hoi4Theme.TextRed
                };
                _inspectorPanel.Controls.Add(lblReason);
                y += 22;
            }

            // If locked by a focus, provide a one-click jump button to that Focus!
            string? lockFocusId = !string.IsNullOrEmpty(dec.RequiredFocusId) ? dec.RequiredFocusId : cat?.RequiredFocusId;
            if (!unlocked && !string.IsNullOrEmpty(lockFocusId))
            {
                var f = _engine.GetFocus(lockFocusId);
                if (f is not null)
                {
                    var btnJump = new Button
                    {
                        Text = $"⭐ 前往国策树开启：「{f.Title}」",
                        Location = new Point(12, y),
                        Size = new Size(w, 30)
                    };
                    Hoi4Theme.StyleNativeButton(btnJump, gold: true);
                    btnJump.Click += (_, _) => RequestNavigateToFocus?.Invoke(f.Id);
                    _inspectorPanel.Controls.Add(btnJump);
                    y += 38;
                }
            }

            // Conditions & Interactive Sub-Conditions Checklist
            AddSectionHeader("完成与解锁条件", ref y, w);
            var checks = _engine.GetDecisionConditions(dec);
            foreach (var c in checks)
            {
                if (c.SubConditionId is not null)
                {
                    var chk = new CheckBox
                    {
                        Text = c.Text,
                        Checked = c.IsMet,
                        Location = new Point(16, y),
                        Size = new Size(w - 8, 24),
                        Font = Hoi4Theme.FontBody,
                        ForeColor = c.IsMet ? Hoi4Theme.TextGreen : Hoi4Theme.TextPrimary,
                        Cursor = Cursors.Hand
                    };
                    string subId = c.SubConditionId;
                    chk.CheckedChanged += (_, _) => _engine.ToggleSubCondition(dec.Id, subId);
                    _inspectorPanel.Controls.Add(chk);
                    y += 26;
                }
                else
                {
                    var lbl = new Label
                    {
                        Text = (c.IsMet ? "✓ " : "✕ ") + c.Text,
                        Location = new Point(16, y),
                        Size = new Size(w - 8, 22),
                        Font = Hoi4Theme.FontSmall,
                        ForeColor = c.IsMet ? Hoi4Theme.TextGreen : Hoi4Theme.TextRed
                    };
                    _inspectorPanel.Controls.Add(lbl);
                    y += 22;
                }
            }

            // Quick inline add sub-condition box
            var txtQuickSub = new TextBox
            {
                Location = new Point(12, y + 4),
                Size = new Size(w - 70, 24),
                PlaceholderText = "快速追加一条完成子条件...",
                BorderStyle = BorderStyle.FixedSingle
            };
            Hoi4Theme.StyleInputControl(txtQuickSub);
            var btnAddSub = new Button
            {
                Text = "添加",
                Location = new Point(12 + w - 64, y + 3),
                Size = new Size(64, 25)
            };
            Hoi4Theme.StyleNativeButton(btnAddSub);
            Action addSubAction = () =>
            {
                string val = txtQuickSub.Text.Trim();
                if (string.IsNullOrEmpty(val)) return;
                dec.SubConditions.Add(new SubCondition { Text = val, IsMet = false });
                StorageService.Save(_engine.State);
                RefreshView();
            };
            btnAddSub.Click += (_, _) => addSubAction();
            txtQuickSub.KeyDown += (_, ke) =>
            {
                if (ke.KeyCode == Keys.Enter)
                {
                    ke.SuppressKeyPress = true;
                    addSubAction();
                }
            };
            _inspectorPanel.Controls.Add(txtQuickSub);
            _inspectorPanel.Controls.Add(btnAddSub);
            y += 38;

            // Effects & Penalties summary
            AddSectionHeader("效果与奖惩", ref y, w);
            int effPp = _engine.CalculateEffectivePpReward(dec.RewardPoliticalPower);
            string effectsText =
                $"完成奖励：政治点数 +{effPp}  |  稳定度 {dec.RewardStability:+0.#;-0.#}%  |  斗志 {dec.RewardFocusMorale:+0.#}%";
            if (dec.PoliticalPowerCost > 0)
                effectsText = $"执行消耗：政治点数 -{dec.PoliticalPowerCost}\n" + effectsText;
            if (dec.Type == DecisionType.TimedMission)
                effectsText += $"\n超时惩罚：稳定度 -{dec.PenaltyStability:0.#}%  |  斗志 -{dec.PenaltyFocusMorale:0.#}%";
            if (dec.IsRepeatable)
                effectsText += $"\n可重复执行（已累计完成 {dec.CompletionCount} 次）";

            int effH = TextRenderer.MeasureText(effectsText, Hoi4Theme.FontSmall, new Size(w - 4, 1000), TextFormatFlags.WordBreak).Height + 8;
            var lblEffects = new Label
            {
                Text = effectsText,
                Location = new Point(14, y),
                Size = new Size(w - 4, Math.Max(36, effH)),
                Font = Hoi4Theme.FontSmall,
                ForeColor = Hoi4Theme.TextGreen
            };
            _inspectorPanel.Controls.Add(lblEffects);
            y += lblEffects.Height + 10;

            // Flavor description
            AddSectionHeader("决议简报", ref y, w);
            string descStr = string.IsNullOrWhiteSpace(dec.Description) ? "暂无描述。" : dec.Description;
            int descH = TextRenderer.MeasureText(descStr, Hoi4Theme.FontFlavor, new Size(w - 4, 1000), TextFormatFlags.WordBreak).Height + 10;
            var lblDesc = new Label
            {
                Text = descStr,
                Location = new Point(14, y),
                Size = new Size(w - 4, Math.Max(42, descH)),
                Font = Hoi4Theme.FontFlavor,
                ForeColor = Hoi4Theme.TextSecondary
            };
            _inspectorPanel.Controls.Add(lblDesc);
            y += lblDesc.Height + 14;

            // Management buttons
            int btnW = (w - 12) / 3;
            var btnEdit = new Button { Text = "编辑决议", Location = new Point(12, y), Size = new Size(btnW, 30) };
            Hoi4Theme.StyleNativeButton(btnEdit);
            btnEdit.Click += (_, _) => RequestEditDecision?.Invoke(dec);

            var btnReset = new Button
            {
                Text = dec.Type == DecisionType.ActiveTimed && dec.Status == DecisionStatus.InProgress ? "中止计时" : "重置状态",
                Location = new Point(12 + btnW + 6, y),
                Size = new Size(btnW, 30)
            };
            Hoi4Theme.StyleNativeButton(btnReset);
            btnReset.Click += (_, _) =>
            {
                if (dec.Type == DecisionType.ActiveTimed && dec.Status == DecisionStatus.InProgress)
                    _engine.CancelRunningDecision(dec.Id);
                else
                    _engine.RestartOrResetDecision(dec.Id);
            };

            var btnDel = new Button { Text = "删除", Location = new Point(12 + (btnW + 6) * 2, y), Size = new Size(btnW, 30) };
            Hoi4Theme.StyleNativeButton(btnDel, danger: true);
            btnDel.Click += (_, _) =>
            {
                if (MessageBox.Show($"确定要删除决议「{dec.Title}」吗？", "确认删除",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    _engine.DeleteDecision(dec.Id);
                    _selectedDecisionId = _engine.State.Decisions.FirstOrDefault()?.Id;
                    RefreshView();
                }
            };

            _inspectorPanel.Controls.AddRange([btnEdit, btnReset, btnDel]);
            // Bottom padding spacer
            _inspectorPanel.Controls.Add(new Panel { Location = new Point(12, y + 36), Size = new Size(10, 12) });
            _inspectorPanel.ResumeLayout();
        }

        private void AddSectionHeader(string title, ref int y, int w)
        {
            var lbl = new Label
            {
                Text = title,
                Location = new Point(12, y),
                Size = new Size(w, 20),
                Font = Hoi4Theme.FontSection,
                ForeColor = Hoi4Theme.TextGold
            };
            _inspectorPanel.Controls.Add(lbl);
            y += 22;
        }

        internal static string GetPrimaryActionText(DecisionItem dec, bool unlocked)
        {
            if (!unlocked) return "🔒 未解锁";
            if (dec.Status == DecisionStatus.Completed) return "✓ 已完成";
            if (dec.Status == DecisionStatus.Cooldown) return "❄ 冷却中";
            if (dec.Status == DecisionStatus.Failed) return "↺ 重试";
            if (dec.Type == DecisionType.ActiveTimed)
                return dec.Status == DecisionStatus.InProgress ? "✓ 提前完成" : "▶ 开始计时";
            if (dec.Type == DecisionType.TimedMission)
                return "✓ 达成完成";
            return "✓ 执行完成";
        }
    }

    /// <summary>
    /// Custom-drawn HOI4 scrollable Decisions & Categories list with metallic headers, countdown strips, hover tooltips, and crisp hit testing.
    /// </summary>
    internal sealed class DecisionsCanvasControl : Control
    {
        private readonly GameEngine _engine;
        private string _filterName = "All";
        private string _search = string.Empty;
        private string? _selectedDecisionId;

        private int _scrollY;
        private int _contentHeight;
        private readonly VScrollBar _vScroll;

        private sealed class HitBox
        {
            public Rectangle Bounds;
            public Rectangle? ActionButtonBounds;
            public DecisionCategory? Category;
            public DecisionItem? Decision;
        }

        private readonly List<HitBox> _hitBoxes = [];
        private HitBox? _hoveredBox;
        private bool _hoveringActionBtn;

        public event Action<string>? DecisionSelected;
        public event Action<DecisionItem>? RequestEditDecision;
        public event Action<DecisionCategory>? RequestEditCategory;

        public DecisionsCanvasControl(GameEngine engine)
        {
            _engine = engine;
            DoubleBuffered = true;
            BackColor = Hoi4Theme.BgWindow;

            _vScroll = new VScrollBar
            {
                Dock = DockStyle.Right,
                Width = 16,
                SmallChange = 28,
                LargeChange = 140
            };
            _vScroll.Scroll += (_, e) =>
            {
                _scrollY = e.NewValue;
                Invalidate();
            };
            Controls.Add(_vScroll);
        }

        public void SetQuery(string filterName, string search, string? selectedDecisionId)
        {
            _filterName = filterName;
            _search = search;
            _selectedDecisionId = selectedDecisionId;
            Invalidate();
        }

        private bool MatchesFilter(DecisionItem d)
        {
            if (!string.IsNullOrEmpty(_search) &&
                !d.Title.Contains(_search, StringComparison.OrdinalIgnoreCase) &&
                !d.Description.Contains(_search, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            bool unlocked = _engine.IsDecisionUnlocked(d);
            if (!_engine.State.ShowLockedFocusDecisions && !unlocked) return false;

            return _filterName switch
            {
                "TimedActive" => d.Status == DecisionStatus.InProgress || d.Type == DecisionType.TimedMission,
                "Available" => unlocked && (d.Status == DecisionStatus.Available || d.Status == DecisionStatus.InProgress),
                "Completed" => d.Status == DecisionStatus.Completed || d.CompletionCount > 0,
                _ => true
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            _hitBoxes.Clear();

            int availW = ClientSize.Width - (_vScroll.Visible ? _vScroll.Width : 0) - 20;
            if (availW < 220) return;

            int x = 10;
            int y = 10 - _scrollY;
            int startY = y;

            var categories = _engine.State.Categories.OrderBy(c => c.SortOrder).ToList();

            foreach (var cat in categories)
            {
                bool catUnlocked = _engine.IsCategoryUnlocked(cat);
                var items = _engine.State.Decisions
                    .Where(d => d.CategoryId == cat.Id && MatchesFilter(d))
                    .OrderByDescending(d => d.Status == DecisionStatus.InProgress)
                    .ThenBy(d => d.Status == DecisionStatus.Completed)
                    .ToList();

                if (!_engine.State.ShowLockedFocusDecisions && !catUnlocked) continue;
                if (items.Count == 0 && !string.IsNullOrEmpty(_search)) continue;

                // Category header bar
                var catRect = new Rectangle(x, y, availW, 42);
                var catBox = new HitBox { Bounds = catRect, Category = cat };
                _hitBoxes.Add(catBox);

                if (catRect.Bottom >= -10 && catRect.Top <= ClientSize.Height + 10)
                {
                    DrawCategoryHeader(g, catRect, cat, catUnlocked, items, _hoveredBox?.Category?.Id == cat.Id);
                }
                y += 46;

                if (!cat.IsExpanded) continue;

                // Optional subtle category flavor banner if locked or pinned
                if (!catUnlocked && !string.IsNullOrEmpty(cat.RequiredFocusId))
                {
                    var reqFocus = _engine.GetFocus(cat.RequiredFocusId);
                    var lockBanner = new Rectangle(x + 8, y - 2, availW - 16, 26);
                    if (lockBanner.Bottom >= 0 && lockBanner.Top <= ClientSize.Height)
                    {
                        using var bFill = new SolidBrush(Color.FromArgb(46, 24, 24));
                        using var bPen = new Pen(Color.FromArgb(132, 54, 48), 1f);
                        g.FillRectangle(bFill, lockBanner);
                        g.DrawRectangle(bPen, lockBanner);
                        string timing = cat.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted ? "启动或完成" : "完成";
                        TextRenderer.DrawText(g,
                            $"🔒 需要{timing}国策：「{reqFocus?.Title ?? cat.RequiredFocusId}」方可启用此分类决议",
                            Hoi4Theme.FontSmallBold, lockBanner, Hoi4Theme.TextRed,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    }
                    y += 30;
                }

                if (items.Count == 0)
                {
                    var emptyRect = new Rectangle(x + 10, y, availW - 20, 26);
                    if (emptyRect.Bottom >= 0 && emptyRect.Top <= ClientSize.Height)
                    {
                        TextRenderer.DrawText(g, "（当前筛选条件下此分类暂无决议）", Hoi4Theme.FontSmall,
                            emptyRect, Hoi4Theme.TextMuted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    }
                    y += 30;
                }
                else
                {
                    foreach (var dec in items)
                    {
                        bool hasBar = dec.Status == DecisionStatus.InProgress || dec.Status == DecisionStatus.Cooldown;
                        int itemH = hasBar ? 66 : 52;
                        var itemRect = new Rectangle(x + 8, y, availW - 16, itemH);
                        var btnRect = new Rectangle(itemRect.Right - 96, itemRect.Top + (itemH - 30) / 2, 86, 30);

                        var decBox = new HitBox
                        {
                            Bounds = itemRect,
                            ActionButtonBounds = btnRect,
                            Decision = dec
                        };
                        _hitBoxes.Add(decBox);

                        if (itemRect.Bottom >= -10 && itemRect.Top <= ClientSize.Height + 10)
                        {
                            bool isHovered = _hoveredBox?.Decision?.Id == dec.Id;
                            bool isSelected = _selectedDecisionId == dec.Id;
                            DrawDecisionRow(g, itemRect, btnRect, dec, isSelected, isHovered, isHovered && _hoveringActionBtn);
                        }
                        y += itemH + 6;
                    }
                }

                y += 8;
            }

            _contentHeight = y - startY + 24;
            SyncScrollBar();
        }

        private void DrawCategoryHeader(Graphics g, Rectangle rect, DecisionCategory cat, bool unlocked, List<DecisionItem> items, bool hovered)
        {
            var (top, bottom, accent) = Hoi4Theme.GetToneColors(cat.Tone);
            if (!unlocked)
            {
                top = Color.FromArgb(34, 38, 42);
                bottom = Color.FromArgb(22, 26, 29);
                accent = Hoi4Theme.TextMuted;
            }
            else if (hovered)
            {
                top = ControlPaint.Light(top, 0.14f);
            }

            Hoi4Theme.DrawBevelPanel(g, rect, top, bottom, unlocked ? accent : Hoi4Theme.BorderSteel, goldTrim: cat.Tone == AccentTone.Gold && unlocked);

            // Left accent military bar
            using (var stripe = new SolidBrush(accent))
                g.FillRectangle(stripe, rect.X + 2, rect.Y + 2, 4, rect.Height - 4);

            // Expand chevron
            string chevron = cat.IsExpanded ? "▼" : "►";
            TextRenderer.DrawText(g, chevron, Hoi4Theme.FontSmallBold,
                new Rectangle(rect.X + 10, rect.Y, 18, rect.Height), accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // Emblem
            Hoi4Icons.DrawEmblemBadge(g, new Rectangle(rect.X + 30, rect.Y + 7, 28, 28), cat.Icon, accent, locked: !unlocked);

            // Title
            TextRenderer.DrawText(g, cat.Name, Hoi4Theme.FontTitle,
                new Rectangle(rect.X + 66, rect.Y + 2, rect.Width - 220, rect.Height - 4),
                unlocked ? Hoi4Theme.TextGold : Hoi4Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // Right counters
            int runningCount = items.Count(i => i.Status == DecisionStatus.InProgress);
            string badge = !unlocked
                ? "🔒 国策锁定"
                : (runningCount > 0 ? $"⏱ {runningCount} 计时中 · 共 {items.Count} 项" : $"共 {items.Count} 项决议");

            TextRenderer.DrawText(g, badge, Hoi4Theme.FontSmallBold,
                new Rectangle(rect.Right - 175, rect.Y, 165, rect.Height),
                runningCount > 0 ? Hoi4Theme.TextAmber : (unlocked ? Hoi4Theme.TextSecondary : Hoi4Theme.TextRed),
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private void DrawDecisionRow(Graphics g, Rectangle rect, Rectangle btnRect, DecisionItem dec, bool selected, bool hovered, bool btnHovered)
        {
            bool unlocked = _engine.IsDecisionUnlocked(dec);
            bool canRun = _engine.CanExecuteOrCompleteDecision(dec, out _);

            Color top, bottom, border;
            if (!unlocked || dec.Status == DecisionStatus.Completed)
            {
                top = Color.FromArgb(29, 35, 40);
                bottom = Color.FromArgb(21, 26, 30);
                border = selected ? Hoi4Theme.BrassMid : Color.FromArgb(52, 62, 68);
            }
            else if (dec.Type == DecisionType.TimedMission && dec.Status == DecisionStatus.InProgress)
            {
                top = hovered ? Color.FromArgb(68, 44, 42) : Color.FromArgb(54, 34, 34);
                bottom = hovered ? Color.FromArgb(46, 28, 28) : Color.FromArgb(35, 22, 23);
                border = selected ? Hoi4Theme.BrassBright : (hovered ? Hoi4Theme.TextAmber : Color.FromArgb(148, 72, 58));
            }
            else if (dec.Type == DecisionType.ActiveTimed && dec.Status == DecisionStatus.InProgress)
            {
                top = hovered ? Color.FromArgb(36, 66, 52) : Color.FromArgb(28, 52, 42);
                bottom = hovered ? Color.FromArgb(24, 46, 36) : Color.FromArgb(19, 36, 30);
                border = selected ? Hoi4Theme.BrassBright : Hoi4Theme.TextGreen;
            }
            else
            {
                top = hovered ? Hoi4Theme.BgItemHoverTop : Hoi4Theme.BgItemTop;
                bottom = hovered ? Hoi4Theme.BgItemHoverBottom : Hoi4Theme.BgItemBottom;
                border = selected ? Hoi4Theme.BrassBright : (hovered ? Hoi4Theme.BrassMid : Hoi4Theme.BorderSteel);
            }

            Hoi4Theme.DrawBevelPanel(g, rect, top, bottom, border, goldTrim: selected);

            // Left Icon Badge
            Color iconAccent = !unlocked
                ? Hoi4Theme.TextMuted
                : dec.Type switch
                {
                    DecisionType.TimedMission => Hoi4Theme.TextAmber,
                    DecisionType.ActiveTimed => Hoi4Theme.TextGreen,
                    _ => Hoi4Theme.BrassBright
                };
            Hoi4Icons.DrawEmblemBadge(g, new Rectangle(rect.X + 10, rect.Y + 9, 34, 34), dec.Icon, iconAccent, locked: !unlocked);

            // Middle content area
            int contentLeft = rect.X + 52;
            int costAreaW = dec.PoliticalPowerCost > 0 ? 52 : 8;
            int contentRight = btnRect.Left - costAreaW - 8;
            int contentW = Math.Max(80, contentRight - contentLeft);

            // Title row
            Color titleColor = !unlocked
                ? Hoi4Theme.TextMuted
                : (dec.Status == DecisionStatus.Completed ? Hoi4Theme.TextGreen : Hoi4Theme.TextPrimary);

            bool isZsb = _engine.State.EnableDailyZsbRotation;
            var rot = _engine.GetDailyRotationSchedule();
            string titleText = dec.Title;
            bool isRecommendedRot = isZsb && dec.SubjectRoleTag == rot.RecommendedRotationTag;
            if (isRecommendedRot)
            {
                titleText = (rot.IsPreviewTomorrow ? "★ [明日轮值] " : "★ [今日轮值] ") + titleText;
            }
            if (dec.SubConditions.Count > 0 && dec.Status != DecisionStatus.Completed)
            {
                int met = dec.SubConditions.Count(s => s.IsMet);
                titleText += $"  [{met}/{dec.SubConditions.Count}]";
            }

            Color finalTitleColor = isRecommendedRot && unlocked
                ? Hoi4Theme.TextGold
                : titleColor;

            TextRenderer.DrawText(g, titleText, Hoi4Theme.FontBodyBold,
                new Rectangle(contentLeft, rect.Y + 6, contentW, 20), finalTitleColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // Subtitle / Countdown Bar
            if (dec.Status == DecisionStatus.InProgress)
            {
                double total = Math.Max(1, dec.DurationSeconds);
                bool isMission = dec.Type == DecisionType.TimedMission;
                double ratio = isMission ? (dec.RemainingSeconds / total) : (1.0 - dec.RemainingSeconds / total);
                string barLabel = dec.SyncWithNaturalDay
                    ? $"⏱ 今日剩余 {GameEngine.FormatDuration(dec.RemainingSeconds)}  (今日已过 {(1.0 - ratio):P0} · 24:00刷新)"
                    : (isMission
                        ? $"⏱ 剩余 {GameEngine.FormatDuration(dec.RemainingSeconds)}"
                        : $"⏳ 专注中 · 剩 {GameEngine.FormatDuration(dec.RemainingSeconds)}");

                var barRect = new Rectangle(contentLeft, rect.Y + 32, contentW, 22);
                Hoi4Theme.DrawProgressBar(g, barRect, ratio,
                    isMission ? Hoi4Theme.MissionBarStart : Hoi4Theme.ActiveBarStart,
                    isMission ? Hoi4Theme.MissionBarEnd : Hoi4Theme.ActiveBarEnd,
                    barLabel);
            }
            else if (dec.Status == DecisionStatus.Completed && dec.SyncWithNaturalDay)
            {
                TextRenderer.DrawText(g, "✓ 今日1小时任务已圆满达成 · 今晚 24:00 自动刷新明日新一轮", Hoi4Theme.FontSmallBold,
                    new Rectangle(contentLeft, rect.Y + 27, contentW, 18),
                    Hoi4Theme.TextGreen,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else if (dec.Status == DecisionStatus.Cooldown)
            {
                double ratio = 1.0 - dec.CooldownRemainingSeconds / Math.Max(1, dec.CooldownSeconds);
                var barRect = new Rectangle(contentLeft, rect.Y + 32, contentW, 22);
                Hoi4Theme.DrawProgressBar(g, barRect, ratio,
                    Color.FromArgb(40, 102, 146), Hoi4Theme.TextCyan,
                    $"❄ 冷却中 · 剩 {GameEngine.FormatShortDuration(dec.CooldownRemainingSeconds)}");
            }
            else
            {
                string sub = dec.Status switch
                {
                    DecisionStatus.Completed => $"✓ 已完成 · 奖励 +{dec.RewardPoliticalPower} 政治点数",
                    DecisionStatus.Failed => "✕ 已超时失败 · 点击右侧重新挑战",
                    _ when !unlocked => "🔒 需先推进对应国策或前置决议（悬停查看详情）",
                    _ when dec.Type == DecisionType.ActiveTimed => $"⏳ 持续计时 {GameEngine.FormatDuration(dec.DurationSeconds)} · 奖励 +{dec.RewardPoliticalPower} PP",
                    _ when dec.Type == DecisionType.TimedMission => $"⏱ 限时任务 {GameEngine.FormatDuration(dec.DurationSeconds)} · 奖励 +{dec.RewardPoliticalPower} PP",
                    _ => $"常规决议 · 奖励 +{dec.RewardPoliticalPower} PP" + (dec.IsRepeatable ? $" · 可重复(已完成{dec.CompletionCount}次)" : "")
                };
                TextRenderer.DrawText(g, sub, Hoi4Theme.FontSmall,
                    new Rectangle(contentLeft, rect.Y + 27, contentW, 18),
                    dec.Status == DecisionStatus.Failed ? Hoi4Theme.TextRed : Hoi4Theme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            // Political power cost badge (classic yellow HOI4 number beside the button!)
            if (dec.PoliticalPowerCost > 0 && dec.Status == DecisionStatus.Available)
            {
                bool enough = _engine.State.PoliticalPower >= dec.PoliticalPowerCost;
                var ppRect = new Rectangle(btnRect.Left - 52, rect.Y + (rect.Height - 24) / 2, 46, 24);
                Hoi4Icons.DrawIcon(g, new Rectangle(ppRect.X, ppRect.Y + 4, 15, 15), IconKind.Star, enough ? Hoi4Theme.TextGold : Hoi4Theme.TextRed);
                TextRenderer.DrawText(g, dec.PoliticalPowerCost.ToString(), Hoi4Theme.FontBodyBold,
                    new Rectangle(ppRect.X + 16, ppRect.Y, 30, 24),
                    enough ? Hoi4Theme.TextGold : Hoi4Theme.TextRed,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            // Right Action Button
            string btnText = DecisionsViewControl.GetPrimaryActionText(dec, unlocked);
            bool btnEnabled = canRun || dec.Status == DecisionStatus.Failed;
            Hoi4Theme.DrawActionButton(g, btnRect, btnText,
                enabled: btnEnabled,
                hovered: btnHovered,
                highlightGold: dec.Status == DecisionStatus.Failed || (dec.Type == DecisionType.ActiveTimed && dec.Status == DecisionStatus.Available && canRun),
                highlightGreen: canRun && (dec.Status == DecisionStatus.InProgress || dec.Type == DecisionType.Standard));
        }

        private void SyncScrollBar()
        {
            int maxScroll = Math.Max(0, _contentHeight - ClientSize.Height);
            if (maxScroll <= 0)
            {
                _scrollY = 0;
                _vScroll.Visible = false;
            }
            else
            {
                _vScroll.Visible = true;
                _vScroll.Minimum = 0;
                _vScroll.Maximum = maxScroll + _vScroll.LargeChange;
                _scrollY = Math.Clamp(_scrollY, 0, maxScroll);
                if (_vScroll.Value != _scrollY)
                {
                    _vScroll.Value = _scrollY;
                }
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!_vScroll.Visible) return;
            int maxScroll = Math.Max(0, _contentHeight - ClientSize.Height);
            _scrollY = Math.Clamp(_scrollY - Math.Sign(e.Delta) * 56, 0, maxScroll);
            _vScroll.Value = _scrollY;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            HitBox? found = null;
            bool onBtn = false;

            foreach (var box in _hitBoxes)
            {
                if (box.Bounds.Contains(e.Location))
                {
                    found = box;
                    onBtn = box.ActionButtonBounds.HasValue && box.ActionButtonBounds.Value.Contains(e.Location);
                    break;
                }
            }

            bool enteredNewItem = found?.Decision is not null && found.Decision.Id != _hoveredBox?.Decision?.Id;
            bool enteredBtn = onBtn && !_hoveringActionBtn;
            bool changed = enteredNewItem
                || found?.Decision?.Id != _hoveredBox?.Decision?.Id
                || found?.Category?.Id != _hoveredBox?.Category?.Id
                || onBtn != _hoveringActionBtn;

            _hoveredBox = found;
            _hoveringActionBtn = onBtn;
            Cursor = found is not null ? Cursors.Hand : Cursors.Default;

            if (changed)
            {
                if (enteredNewItem || enteredBtn)
                {
                    Hoi4SoundService.Play(Hoi4Sfx.UiHover);
                }
                Invalidate();
                if (found?.Decision is not null)
                {
                    var decId = found.Decision.Id;
                    Hoi4TooltipForm.ShowTooltip(this, () =>
                    {
                        var d = _engine.GetDecision(decId);
                        return d is null ? null : Hoi4TooltipBuilder.BuildDecisionTooltip(_engine, d);
                    }, PointToScreen(e.Location));
                }
                else if (found?.Category is not null)
                {
                    var catId = found.Category.Id;
                    Hoi4TooltipForm.ShowTooltip(this, () =>
                    {
                        var c = _engine.GetCategory(catId);
                        return c is null ? null : Hoi4TooltipBuilder.BuildCategoryTooltip(_engine, c);
                    }, PointToScreen(e.Location));
                }
                else
                {
                    Hoi4TooltipForm.HideTooltip(this);
                }
            }
            else if (found is not null)
            {
                Hoi4TooltipForm.UpdateCursor(this, PointToScreen(e.Location));
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoveredBox = null;
            _hoveringActionBtn = false;
            Hoi4TooltipForm.HideTooltip(this);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();

            HitBox? found = _hitBoxes.FirstOrDefault(b => b.Bounds.Contains(e.Location));
            if (found is null) return;

            if (e.Button == MouseButtons.Right)
            {
                Hoi4TooltipForm.HideTooltip(this);
                ShowContextMenu(found, e.Location);
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            if (found.Category is not null)
            {
                Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
                found.Category.IsExpanded = !found.Category.IsExpanded;
                StorageService.Save(_engine.State);
                Invalidate();
                return;
            }

            if (found.Decision is not null)
            {
                _selectedDecisionId = found.Decision.Id;
                DecisionSelected?.Invoke(found.Decision.Id);

                if (found.ActionButtonBounds.HasValue && found.ActionButtonBounds.Value.Contains(e.Location))
                {
                    if (found.Decision.Status == DecisionStatus.Failed)
                    {
                        Hoi4SoundService.Play(Hoi4Sfx.DecisionEnact);
                        _engine.RestartOrResetDecision(found.Decision.Id);
                    }
                    else
                    {
                        _engine.ExecuteOrCompleteDecision(found.Decision.Id);
                    }
                }
                else
                {
                    Hoi4SoundService.Play(Hoi4Sfx.UiClick);
                }
                Invalidate();
            }
        }

        private void ShowContextMenu(HitBox box, Point location)
        {
            var menu = new ContextMenuStrip
            {
                BackColor = Hoi4Theme.BgPanel,
                ForeColor = Hoi4Theme.TextPrimary,
                ShowImageMargin = false
            };

            if (box.Decision is not null)
            {
                var dec = box.Decision;
                _selectedDecisionId = dec.Id;
                DecisionSelected?.Invoke(dec.Id);

                var miExec = new ToolStripMenuItem("执行 / 完成决议") { ForeColor = Hoi4Theme.TextGreen };
                miExec.Click += (_, _) => _engine.ExecuteOrCompleteDecision(dec.Id);

                var miEdit = new ToolStripMenuItem("编辑决议属性...") { ForeColor = Hoi4Theme.TextPrimary };
                miEdit.Click += (_, _) => RequestEditDecision?.Invoke(dec);

                var miReset = new ToolStripMenuItem("重置 / 重新激活") { ForeColor = Hoi4Theme.TextAmber };
                miReset.Click += (_, _) => _engine.RestartOrResetDecision(dec.Id);

                var miDel = new ToolStripMenuItem("删除此决议") { ForeColor = Hoi4Theme.TextRed };
                miDel.Click += (_, _) =>
                {
                    if (MessageBox.Show($"确定要删除决议「{dec.Title}」吗？", "确认删除",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        _engine.DeleteDecision(dec.Id);
                    }
                };

                menu.Items.AddRange([miExec, miEdit, miReset, new ToolStripSeparator(), miDel]);
            }
            else if (box.Category is not null)
            {
                var cat = box.Category;
                var miEdit = new ToolStripMenuItem("编辑分类...") { ForeColor = Hoi4Theme.TextPrimary };
                miEdit.Click += (_, _) => RequestEditCategory?.Invoke(cat);

                var miDel = new ToolStripMenuItem("删除分类（下属决议将保留）") { ForeColor = Hoi4Theme.TextRed };
                miDel.Click += (_, _) =>
                {
                    if (MessageBox.Show($"确定删除分类「{cat.Name}」吗？下属决议会移动到其他分类。", "确认删除",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        _engine.DeleteCategory(cat.Id);
                    }
                };
                menu.Items.AddRange([miEdit, miDel]);
            }

            menu.Show(this, location);
        }
    }
}
