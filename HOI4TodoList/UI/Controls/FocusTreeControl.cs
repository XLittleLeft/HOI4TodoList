using System.ComponentModel;
using System.Drawing.Drawing2D;
using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI.Controls
{
    public sealed class FocusTreeControl : UserControl
    {
        private readonly GameEngine _engine;
        private readonly FocusCanvasControl _canvas;
        private readonly Panel _inspectorPanel;
        private string? _selectedFocusId;

        private Label? _lblLiveTime;
        private Panel? _pnlLiveBar;

        public event Action<NationalFocus?>? RequestEditFocus;
        public event Action<NationalFocus>? RequestAddDecisionForFocus;
        public event Action? RequestGoToDecisions;

        public FocusTreeControl(GameEngine engine)
        {
            _engine = engine;
            Dock = DockStyle.Fill;
            BackColor = Hoi4Theme.BgDeep;
            DoubleBuffered = true;

            // Toolbar
            var toolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Hoi4Theme.BgPanelAlt
            };
            toolbar.Paint += (_, e) =>
            {
                using var pen = new Pen(Hoi4Theme.BorderSteel, 1f);
                e.Graphics.DrawLine(pen, 0, toolbar.Height - 1, toolbar.Width, toolbar.Height - 1);
            };

            var lblHint = new Label
            {
                Text = "国家焦点树 (National Focus Tree)  ·  左键选中 · 双击直接启动 · 拖拽平移 · 滚轮缩放",
                Location = new Point(12, 14),
                AutoSize = true,
                Font = Hoi4Theme.FontSmall,
                ForeColor = Hoi4Theme.TextSecondary
            };
            toolbar.Controls.Add(lblHint);

            var btnCenter = new Button
            {
                Text = "居中复位",
                Size = new Size(88, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(toolbar.Width - 216, 8)
            };
            Hoi4Theme.StyleNativeButton(btnCenter);
            btnCenter.Click += (_, _) => _canvas?.ResetViewport();
            toolbar.Controls.Add(btnCenter);

            var btnNewFocus = new Button
            {
                Text = "+ 新建国策",
                Size = new Size(106, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(toolbar.Width - 118, 8)
            };
            Hoi4Theme.StyleNativeButton(btnNewFocus, gold: true);
            btnNewFocus.Click += (_, _) => RequestEditFocus?.Invoke(null);
            toolbar.Controls.Add(btnNewFocus);

            // Split: Focus Canvas + Inspector
            var split = new SplitContainer
            {
                Size = new Size(1100, 650),
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 4,
                BackColor = Hoi4Theme.BorderDark
            };
            split.Panel1MinSize = 340;
            split.Panel2MinSize = 280;

            _canvas = new FocusCanvasControl(_engine) { Dock = DockStyle.Fill };
            _canvas.FocusSelected += id =>
            {
                _selectedFocusId = id;
                RebuildInspector();
            };
            _canvas.FocusDoubleClicked += id =>
            {
                _selectedFocusId = id;
                _engine.StartFocus(id);
                RebuildInspector();
            };
            split.Panel1.Controls.Add(_canvas);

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
            split.Panel2.Controls.Add(_inspectorPanel);

            Controls.Add(split);
            Controls.Add(toolbar);

            HandleCreated += (_, _) =>
            {
                BeginInvoke(() =>
                {
                    if (split.Width > 760) split.SplitterDistance = (int)(split.Width * 0.65);
                    lastInspectorW = _inspectorPanel.ClientSize.Width;
                    RebuildInspector();
                    _canvas.ResetViewport();
                });
            };

            // Default select "学习一星期" so user immediately sees it clearly
            _selectedFocusId = _engine.GetFocus("focus_study_week")?.Id
                ?? _engine.State.ActiveFocusId
                ?? _engine.State.Focuses.FirstOrDefault()?.Id;
            _canvas.SelectedFocusId = _selectedFocusId;
            RebuildInspector();
        }

        public void SelectFocus(string focusId)
        {
            _selectedFocusId = focusId;
            _canvas.SelectedFocusId = focusId;
            _canvas.Invalidate();
            RebuildInspector();
        }

        public void OnModeSwitched()
        {
            _selectedFocusId = _engine.GetFocus("focus_study_week")?.Id
                ?? _engine.State.ActiveFocusId
                ?? _engine.State.Focuses.FirstOrDefault()?.Id;
            _canvas.SelectedFocusId = _selectedFocusId;
            _canvas.ResetViewport();
            RebuildInspector();
        }

        public void RefreshView()
        {
            if (_selectedFocusId is null || _engine.GetFocus(_selectedFocusId) is null)
            {
                _selectedFocusId = _engine.GetFocus("focus_study_week")?.Id
                    ?? _engine.State.Focuses.FirstOrDefault()?.Id;
            }
            _canvas.SelectedFocusId = _selectedFocusId;
            _canvas.Invalidate();
            RebuildInspector();
        }

        public void TickVisualRefresh()
        {
            _canvas.Invalidate();
            if (_selectedFocusId is null || _lblLiveTime is null || _lblLiveTime.IsDisposed) return;
            var f = _engine.GetFocus(_selectedFocusId);
            if (f is null) return;
            if (_engine.GetFocusStatus(f) == FocusStatus.InProgress)
            {
                double remain = Math.Max(0, f.DurationSeconds - f.ElapsedSeconds);
                double ratio = Math.Clamp(f.ElapsedSeconds / Math.Max(1, f.DurationSeconds), 0, 1);
                _lblLiveTime.Text = $"⏳ 推进中：{ratio:P1} · 剩余 {GameEngine.FormatDuration(remain)}";
                _pnlLiveBar?.Invalidate();
            }
        }

        private void RebuildInspector()
        {
            _inspectorPanel.SuspendLayout();
            _inspectorPanel.AutoScrollPosition = Point.Empty;
            _inspectorPanel.Controls.Clear();
            _lblLiveTime = null;
            _pnlLiveBar = null;

            var focus = _engine.GetFocus(_selectedFocusId);
            if (focus is null)
            {
                _inspectorPanel.Controls.Add(new Label
                {
                    Text = "点击左侧国策树中的任意国策以查看详情、启动推进或编辑配置。",
                    ForeColor = Hoi4Theme.TextSecondary,
                    Font = Hoi4Theme.FontBody,
                    Dock = DockStyle.Top,
                    Height = 80,
                    Padding = new Padding(12)
                });
                _inspectorPanel.ResumeLayout();
                return;
            }

            var status = _engine.GetFocusStatus(focus);
            int y = 12;
            int w = Math.Max(220, _inspectorPanel.ClientSize.Width - 36);

            // Header badge
            var header = new Panel
            {
                Location = new Point(12, y),
                Size = new Size(w, 74)
            };
            header.Paint += (_, e) =>
            {
                Hoi4Theme.DrawBevelPanel(e.Graphics, new Rectangle(0, 0, header.Width, header.Height),
                    Color.FromArgb(52, 46, 30), Color.FromArgb(26, 28, 32), Hoi4Theme.BrassMid, goldTrim: true, drawRivets: true);
                Hoi4Icons.DrawEmblemBadge(e.Graphics, new Rectangle(12, 16, 42, 42), focus.Icon,
                    status == FocusStatus.Locked || status == FocusStatus.Excluded ? Hoi4Theme.TextMuted : Hoi4Theme.BrassBright,
                    locked: status == FocusStatus.Locked, goldRim: status == FocusStatus.Completed || status == FocusStatus.InProgress);

                TextRenderer.DrawText(e.Graphics, focus.Title, Hoi4Theme.FontTitle,
                    new Rectangle(64, 12, header.Width - 74, 24), Hoi4Theme.TextGold,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string stText = status switch
                {
                    FocusStatus.Completed => $"✓ 已完成 · 耗时 {GameEngine.FormatDuration(focus.DurationSeconds)}",
                    FocusStatus.InProgress => "⏳ 正在推进中（当前国家焦点）",
                    FocusStatus.Available => $"可立即启动 · 预计耗时 {GameEngine.FormatDuration(focus.DurationSeconds)}",
                    FocusStatus.Excluded => "✕ 与已选路线互斥，无法启动",
                    _ => $"🔒 前置国策未完成 · 耗时 {GameEngine.FormatDuration(focus.DurationSeconds)}"
                };
                TextRenderer.DrawText(e.Graphics, stText, Hoi4Theme.FontSmall,
                    new Rectangle(64, 40, header.Width - 74, 20), Hoi4Theme.TextSecondary,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            _inspectorPanel.Controls.Add(header);
            y += 84;

            // Progress bar if in progress or partially progressed
            if (status == FocusStatus.InProgress || (!focus.IsCompleted && focus.ElapsedSeconds > 0))
            {
                double remain = Math.Max(0, focus.DurationSeconds - focus.ElapsedSeconds);
                double ratio = Math.Clamp(focus.ElapsedSeconds / Math.Max(1, focus.DurationSeconds), 0, 1);
                _lblLiveTime = new Label
                {
                    Text = status == FocusStatus.InProgress
                        ? $"⏳ 推进中：{ratio:P1} · 剩余 {GameEngine.FormatDuration(remain)}"
                        : $"已暂存进度：{ratio:P1} · 剩余 {GameEngine.FormatDuration(remain)}",
                    Location = new Point(14, y),
                    Size = new Size(w, 20),
                    Font = Hoi4Theme.FontSmallBold,
                    ForeColor = Hoi4Theme.BrassBright
                };
                _inspectorPanel.Controls.Add(_lblLiveTime);
                y += 22;

                _pnlLiveBar = new Panel
                {
                    Location = new Point(14, y),
                    Size = new Size(w, 16)
                };
                _pnlLiveBar.Paint += (_, e) =>
                {
                    double r = Math.Clamp(focus.ElapsedSeconds / Math.Max(1, focus.DurationSeconds), 0, 1);
                    Hoi4Theme.DrawProgressBar(e.Graphics, new Rectangle(0, 0, _pnlLiveBar.Width, _pnlLiveBar.Height),
                        r, Hoi4Theme.FocusBarStart, Hoi4Theme.FocusBarEnd, $"{r:P0}");
                };
                _inspectorPanel.Controls.Add(_pnlLiveBar);
                y += 24;
            }

            // Primary Controls
            if (status == FocusStatus.Available)
            {
                var btnStart = new Button
                {
                    Text = _engine.State.ActiveFocusId is null ? "▶ 开始推进此国策" : "▶ 切换并开始此国策",
                    Location = new Point(12, y),
                    Size = new Size(w, 34)
                };
                Hoi4Theme.StyleNativeButton(btnStart, gold: true);
                btnStart.Click += (_, _) => _engine.StartFocus(focus.Id);
                _inspectorPanel.Controls.Add(btnStart);
                y += 42;
            }
            else if (status == FocusStatus.InProgress)
            {
                double stepSec = focus.DurationSeconds >= 2 * 86400 ? 86400 : Math.Max(60, focus.DurationSeconds * 0.25);
                string stepLabel = focus.DurationSeconds >= 2 * 86400 ? "✓ 每日打卡推进 (+1天)" : $"✓ 打卡推进 (+{GameEngine.FormatShortDuration(stepSec)})";

                var btnAdvance = new Button
                {
                    Text = stepLabel,
                    Location = new Point(12, y),
                    Size = new Size(w, 32)
                };
                Hoi4Theme.StyleNativeButton(btnAdvance, green: true);
                btnAdvance.Click += (_, _) => _engine.AdvanceFocusProgress(focus.Id, stepSec);
                _inspectorPanel.Controls.Add(btnAdvance);
                y += 38;

                int halfW = (w - 6) / 2;
                var btnFinish = new Button { Text = "★ 立即完成", Location = new Point(12, y), Size = new Size(halfW, 28) };
                Hoi4Theme.StyleNativeButton(btnFinish, gold: true);
                btnFinish.Click += (_, _) => _engine.ForceCompleteFocus(focus.Id);

                var btnCancel = new Button { Text = "暂停/取消国策", Location = new Point(12 + halfW + 6, y), Size = new Size(halfW, 28) };
                Hoi4Theme.StyleNativeButton(btnCancel, danger: true);
                btnCancel.Click += (_, _) => _engine.CancelActiveFocus();

                _inspectorPanel.Controls.AddRange([btnFinish, btnCancel]);
                y += 36;
            }
            else if (status == FocusStatus.Completed)
            {
                var lblDone = new Label
                {
                    Text = $"✓ 已于 {focus.CompletedAt:yyyy-MM-dd HH:mm} 完成此国家焦点",
                    Location = new Point(14, y),
                    Size = new Size(w, 22),
                    Font = Hoi4Theme.FontBodyBold,
                    ForeColor = Hoi4Theme.TextGreen
                };
                _inspectorPanel.Controls.Add(lblDone);
                y += 28;
            }

            // Mutually exclusive notice in inspector
            if (focus.MutuallyExclusiveIds.Count > 0)
            {
                string exNames = string.Join("、", focus.MutuallyExclusiveIds.Select(id => $"「{_engine.GetFocus(id)?.Title ?? id}」"));
                string exNotice = $"⚔ 互斥路线：{exNames}\n（一旦启动或完成其中一条路线，另一条互斥国策将锁定）";
                int exH = TextRenderer.MeasureText(exNotice, Hoi4Theme.FontSmallBold, new Size(w - 8, 200), TextFormatFlags.WordBreak).Height + 8;
                _inspectorPanel.Controls.Add(new Label
                {
                    Text = exNotice,
                    Location = new Point(14, y),
                    Size = new Size(w - 4, Math.Max(34, exH)),
                    Font = Hoi4Theme.FontSmallBold,
                    ForeColor = Hoi4Theme.TextAmber
                });
                y += Math.Max(34, exH) + 6;
            }

            // Prerequisites
            AddSection("启动前提条件", ref y, w);
            foreach (var c in _engine.GetFocusConditions(focus))
            {
                _inspectorPanel.Controls.Add(new Label
                {
                    Text = (c.IsMet ? "✓ " : "✕ ") + c.Text,
                    Location = new Point(16, y),
                    Size = new Size(w - 8, 22),
                    Font = Hoi4Theme.FontSmall,
                    ForeColor = c.IsMet ? Hoi4Theme.TextGreen : Hoi4Theme.TextRed
                });
                y += 22;
            }
            y += 6;

            // Linked Decisions & Categories unlocked by this Focus
            AddSection("联动开启的决议与分类", ref y, w);
            var unlockedCats = _engine.GetCategoriesUnlockedByFocus(focus.Id);
            var unlockedDecs = _engine.GetDecisionsUnlockedByFocus(focus.Id);

            if (unlockedCats.Count == 0 && unlockedDecs.Count == 0)
            {
                _inspectorPanel.Controls.Add(new Label
                {
                    Text = "暂无绑定的决议。可点击下方按钮为此国策添加一个开启的决议！",
                    Location = new Point(16, y),
                    Size = new Size(w - 8, 34),
                    Font = Hoi4Theme.FontSmall,
                    ForeColor = Hoi4Theme.TextMuted
                });
                y += 36;
            }
            else
            {
                foreach (var c in unlockedCats)
                {
                    string when = c.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted ? "开始时" : "完成后";
                    _inspectorPanel.Controls.Add(new Label
                    {
                        Text = $"📁 [{when}开启分类] 「{c.Name}」",
                        Location = new Point(16, y),
                        Size = new Size(w - 8, 22),
                        Font = Hoi4Theme.FontSmallBold,
                        ForeColor = Hoi4Theme.TextGold
                    });
                    y += 22;
                }
                foreach (var d in unlockedDecs)
                {
                    string when = d.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted ? "开始时" : "完成后";
                    string icon = d.Type == DecisionType.TimedMission ? "⏱" : "📜";
                    _inspectorPanel.Controls.Add(new Label
                    {
                        Text = $"{icon} [{when}开启] {d.Title}",
                        Location = new Point(16, y),
                        Size = new Size(w - 8, 21),
                        Font = Hoi4Theme.FontSmall,
                        ForeColor = Hoi4Theme.TextCyan
                    });
                    y += 21;
                }

                var btnViewDecs = new Button
                {
                    Text = "前往决议面板查看 →",
                    Location = new Point(12, y + 4),
                    Size = new Size(w, 28)
                };
                Hoi4Theme.StyleNativeButton(btnViewDecs);
                btnViewDecs.Click += (_, _) => RequestGoToDecisions?.Invoke();
                _inspectorPanel.Controls.Add(btnViewDecs);
                y += 38;
            }

            // Button to directly add a new decision unlocked by this focus!
            var btnAddLinked = new Button
            {
                Text = "+ 为此国策添加一条开启的决议",
                Location = new Point(12, y),
                Size = new Size(w, 30)
            };
            Hoi4Theme.StyleNativeButton(btnAddLinked, gold: true);
            btnAddLinked.Click += (_, _) => RequestAddDecisionForFocus?.Invoke(focus);
            _inspectorPanel.Controls.Add(btnAddLinked);
            y += 38;

            // Rewards & Spirit
            AddSection("完成奖励与国家精神", ref y, w);
            string rew = $"政治点数 +{focus.RewardPoliticalPower}  |  稳定度 +{focus.RewardStability:0.#}%  |  斗志 +{focus.RewardFocusMorale:0.#}%";
            if (!string.IsNullOrWhiteSpace(focus.GrantSpiritName))
                rew += $"\n🎖 授予国家精神：「{focus.GrantSpiritName}」(政治点数 +{focus.GrantSpiritPpBonusPercent:0.#}%)";
            int rewH = TextRenderer.MeasureText(rew, Hoi4Theme.FontSmall, new Size(w - 4, 500), TextFormatFlags.WordBreak).Height + 8;
            _inspectorPanel.Controls.Add(new Label
            {
                Text = rew,
                Location = new Point(14, y),
                Size = new Size(w - 4, Math.Max(36, rewH)),
                Font = Hoi4Theme.FontSmall,
                ForeColor = Hoi4Theme.TextGreen
            });
            y += Math.Max(36, rewH) + 8;

            // Flavor description
            AddSection("国策说明", ref y, w);
            string descStr = string.IsNullOrWhiteSpace(focus.Description) ? "暂无描述。" : focus.Description;
            int descH = TextRenderer.MeasureText(descStr, Hoi4Theme.FontFlavor, new Size(w - 4, 1000), TextFormatFlags.WordBreak).Height + 10;
            _inspectorPanel.Controls.Add(new Label
            {
                Text = descStr,
                Location = new Point(14, y),
                Size = new Size(w - 4, Math.Max(42, descH)),
                Font = Hoi4Theme.FontFlavor,
                ForeColor = Hoi4Theme.TextSecondary
            });
            y += Math.Max(42, descH) + 12;

            // Edit & Delete
            int bw = (w - 6) / 2;
            var btnEdit = new Button { Text = "编辑国策", Location = new Point(12, y), Size = new Size(bw, 30) };
            Hoi4Theme.StyleNativeButton(btnEdit);
            btnEdit.Click += (_, _) => RequestEditFocus?.Invoke(focus);

            var btnDel = new Button { Text = "删除国策", Location = new Point(12 + bw + 6, y), Size = new Size(bw, 30) };
            Hoi4Theme.StyleNativeButton(btnDel, danger: true);
            btnDel.Click += (_, _) =>
            {
                if (MessageBox.Show($"确定要删除国策「{focus.Title}」吗？", "确认删除",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    _engine.DeleteFocus(focus.Id);
                }
            };
            _inspectorPanel.Controls.AddRange([btnEdit, btnDel]);
            _inspectorPanel.Controls.Add(new Panel { Location = new Point(12, y + 36), Size = new Size(10, 12) });

            _inspectorPanel.ResumeLayout();
        }

        private void AddSection(string text, ref int y, int w)
        {
            _inspectorPanel.Controls.Add(new Label
            {
                Text = text,
                Location = new Point(12, y),
                Size = new Size(w, 20),
                Font = Hoi4Theme.FontSection,
                ForeColor = Hoi4Theme.TextGold
            });
            y += 22;
        }
    }

    internal sealed class FocusCanvasControl : Control
    {
        private readonly GameEngine _engine;

        private float _panX = 80f;
        private float _panY = 48f;
        private float _zoom = 1.0f;

        private bool _dragging;
        private Point _dragStart;
        private float _panStartX;
        private float _panStartY;

        private const float CellW = 194f;
        private const float CellH = 148f;
        private const float NodeW = 166f;
        private const float NodeH = 88f;

        private readonly Dictionary<string, RectangleF> _nodeRects = new();
        private string? _hoveredId;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? SelectedFocusId { get; set; }
        public event Action<string>? FocusSelected;
        public event Action<string>? FocusDoubleClicked;

        public FocusCanvasControl(GameEngine engine)
        {
            _engine = engine;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(17, 23, 28);
        }

        public void ResetViewport()
        {
            if (_engine.State.Focuses.Count == 0)
            {
                _zoom = 1.0f;
                _panX = 60;
                _panY = 50;
                Invalidate();
                return;
            }

            float minX = _engine.State.Focuses.Min(f => f.GridColumn * CellW);
            float maxX = _engine.State.Focuses.Max(f => f.GridColumn * CellW + NodeW);
            float minY = _engine.State.Focuses.Min(f => f.GridRow * CellH);
            float maxY = _engine.State.Focuses.Max(f => f.GridRow * CellH + NodeH);

            float treeW = Math.Max(NodeW, maxX - minX);
            float treeH = Math.Max(NodeH, maxY - minY);
            float availW = Math.Max(300, Width - 56);
            float availH = Math.Max(260, Height - 64);

            float zoomW = availW / treeW;
            float zoomH = availH / treeH;
            _zoom = Math.Clamp(Math.Min(zoomW, zoomH), 0.65f, 1.0f);
            _panX = (Width - treeW * _zoom) / 2f - minX * _zoom;
            _panY = Math.Max(28, (Height - treeH * _zoom) / 2f - minY * _zoom);
            Invalidate();
        }

        private PointF WorldToScreen(float wx, float wy) =>
            new(wx * _zoom + _panX, wy * _zoom + _panY);

        private RectangleF GetNodeWorldRect(NationalFocus f) =>
            new(f.GridColumn * CellW, f.GridRow * CellH, NodeW, NodeH);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            _nodeRects.Clear();

            DrawBlueprintGrid(g);

            // 1. Draw connector lines first (prerequisites & mutually exclusive)
            foreach (var focus in _engine.State.Focuses)
            {
                var childWorld = GetNodeWorldRect(focus);
                var childTop = WorldToScreen(childWorld.X + childWorld.Width / 2f, childWorld.Y);

                foreach (var preId in focus.PrerequisiteIds)
                {
                    var parent = _engine.GetFocus(preId);
                    if (parent is null) continue;

                    var parentWorld = GetNodeWorldRect(parent);
                    var parentBot = WorldToScreen(parentWorld.X + parentWorld.Width / 2f, parentWorld.Bottom);

                    bool pathComplete = parent.IsCompleted;
                    var lineColor = pathComplete ? Hoi4Theme.BrassBright : Color.FromArgb(88, 106, 118);
                    float midY = (parentBot.Y + childTop.Y) / 2f;

                    using var pen = new Pen(lineColor, pathComplete ? 2.6f : 1.8f);
                    if (focus.RequireAnyPrerequisite && !pathComplete)
                    {
                        pen.DashStyle = DashStyle.Dash;
                    }

                    // Orthogonal HOI4 focus tree connector
                    g.DrawLines(pen,
                    [
                        parentBot,
                        new PointF(parentBot.X, midY),
                        new PointF(childTop.X, midY),
                        childTop
                    ]);

                    // Small downward arrow tip
                    using var bTip = new SolidBrush(lineColor);
                    g.FillPolygon(bTip,
                    [
                        new PointF(childTop.X, childTop.Y - 1),
                        new PointF(childTop.X - 5, childTop.Y - 8),
                        new PointF(childTop.X + 5, childTop.Y - 8)
                    ]);
                }

                // Mutually exclusive iconic HOI4 crimson-brass "< 互斥 >" connector bar!
                foreach (var exId in focus.MutuallyExclusiveIds)
                {
                    if (string.CompareOrdinal(focus.Id, exId) >= 0) continue;
                    var other = _engine.GetFocus(exId);
                    if (other is null) continue;

                    var r1 = GetNodeWorldRect(focus);
                    var r2 = GetNodeWorldRect(other);

                    // Connect facing edges so the bar & badge sit cleanly in the gap between the two nodes
                    var leftRect = r1.X <= r2.X ? r1 : r2;
                    var rightRect = r1.X <= r2.X ? r2 : r1;

                    PointF p1, p2;
                    if (Math.Abs(leftRect.Y - rightRect.Y) < 20 && rightRect.Left > leftRect.Right)
                    {
                        p1 = WorldToScreen(leftRect.Right, leftRect.Y + leftRect.Height * 0.56f);
                        p2 = WorldToScreen(rightRect.Left, rightRect.Y + rightRect.Height * 0.56f);
                    }
                    else
                    {
                        p1 = WorldToScreen(leftRect.X + leftRect.Width / 2f, leftRect.Y + leftRect.Height * 0.56f);
                        p2 = WorldToScreen(rightRect.X + rightRect.Width / 2f, rightRect.Y + rightRect.Height * 0.56f);
                    }

                    using (var exPenGlow = new Pen(Color.FromArgb(90, Hoi4Theme.TextRed), 5f))
                        g.DrawLine(exPenGlow, p1, p2);
                    using (var exPen = new Pen(Hoi4Theme.TextRed, 2.2f))
                        g.DrawLine(exPen, p1, p2);

                    // Draw authentic HOI4 central "< ! >" / "◄ 互斥 ►" badge at midpoint
                    if (_zoom >= 0.62f)
                    {
                        float mx = (p1.X + p2.X) / 2f;
                        float my = (p1.Y + p2.Y) / 2f;
                        int bw = (int)Math.Round(68 * _zoom);
                        int bh = (int)Math.Round(22 * _zoom);
                        var badgeRect = new Rectangle((int)(mx - bw / 2f), (int)(my - bh / 2f), Math.Max(46, bw), Math.Max(18, bh));

                        Hoi4Theme.DrawBevelPanel(g, badgeRect,
                            Color.FromArgb(96, 28, 28),
                            Color.FromArgb(56, 16, 18),
                            Hoi4Theme.TextRed,
                            goldTrim: false);

                        TextRenderer.DrawText(g, "◄ 互斥 ►", Hoi4Theme.FontSmallBold, badgeRect,
                            Hoi4Theme.TextAmber,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    }
                }
            }

            // 2. Draw Focus Nodes
            foreach (var focus in _engine.State.Focuses)
            {
                var wRect = GetNodeWorldRect(focus);
                var pTopLeft = WorldToScreen(wRect.X, wRect.Y);
                var sRect = new RectangleF(pTopLeft.X, pTopLeft.Y, wRect.Width * _zoom, wRect.Height * _zoom);
                _nodeRects[focus.Id] = sRect;

                DrawFocusNode(g, focus, Rectangle.Round(sRect));
            }
        }

        private void DrawBlueprintGrid(Graphics g)
        {
            float step = 44f * _zoom;
            if (step < 14) return;
            using var gridPen = new Pen(Color.FromArgb(24, 34, 41), 1f);
            float startX = _panX % step;
            float startY = _panY % step;
            for (float x = startX; x < Width; x += step)
                g.DrawLine(gridPen, x, 0, x, Height);
            for (float y = startY; y < Height; y += step)
                g.DrawLine(gridPen, 0, y, Width, y);
        }

        private void DrawFocusNode(Graphics g, NationalFocus focus, Rectangle rect)
        {
            if (rect.Right < -40 || rect.Left > Width + 40 || rect.Bottom < -40 || rect.Top > Height + 40)
                return;

            var status = _engine.GetFocusStatus(focus);
            bool selected = SelectedFocusId == focus.Id;
            bool hovered = _hoveredId == focus.Id;

            int medallionSize = (int)Math.Round(42 * _zoom);
            int plateTopOffset = (int)Math.Round(18 * _zoom);
            var plateRect = new Rectangle(rect.X, rect.Y + plateTopOffset, rect.Width, rect.Height - plateTopOffset);

            Color top, bottom, border, accent;
            bool goldTrim = false;

            switch (status)
            {
                case FocusStatus.Completed:
                    top = Color.FromArgb(88, 72, 34);
                    bottom = Color.FromArgb(48, 39, 19);
                    border = Hoi4Theme.BrassBright;
                    accent = Hoi4Theme.BrassBright;
                    goldTrim = true;
                    break;
                case FocusStatus.InProgress:
                    top = Color.FromArgb(44, 72, 56);
                    bottom = Color.FromArgb(24, 42, 34);
                    border = Hoi4Theme.BrassBright;
                    accent = Hoi4Theme.TextGreen;
                    goldTrim = true;
                    break;
                case FocusStatus.Available:
                    top = hovered ? Color.FromArgb(60, 76, 86) : Color.FromArgb(44, 57, 65);
                    bottom = hovered ? Color.FromArgb(38, 49, 56) : Color.FromArgb(27, 36, 42);
                    border = selected ? Hoi4Theme.BrassBright : (hovered ? Hoi4Theme.TextCyan : Hoi4Theme.BorderSteelLight);
                    accent = Hoi4Theme.TextCyan;
                    break;
                case FocusStatus.Excluded:
                    top = Color.FromArgb(46, 28, 28);
                    bottom = Color.FromArgb(30, 18, 18);
                    border = Color.FromArgb(128, 54, 50);
                    accent = Hoi4Theme.TextRed;
                    break;
                default: // Locked
                    top = Color.FromArgb(30, 36, 40);
                    bottom = Color.FromArgb(20, 24, 28);
                    border = selected ? Hoi4Theme.BrassMid : Color.FromArgb(56, 66, 72);
                    accent = Hoi4Theme.TextMuted;
                    break;
            }

            // Selection outer glow
            if (selected)
            {
                using var glowPen = new Pen(Color.FromArgb(140, Hoi4Theme.BrassBright), 3f);
                g.DrawRectangle(glowPen, plateRect.X - 2, plateRect.Y - 2, plateRect.Width + 3, plateRect.Height + 3);
            }

            Hoi4Theme.DrawBevelPanel(g, plateRect, top, bottom, border, goldTrim: goldTrim, drawRivets: true);

            // Top overlapping Emblem Medallion (iconic HOI4 Focus visual!)
            var medRect = new Rectangle(rect.X + (rect.Width - medallionSize) / 2, rect.Y - 4, medallionSize, medallionSize);
            Hoi4Icons.DrawEmblemBadge(g, medRect, focus.Icon, accent,
                locked: status == FocusStatus.Locked || status == FocusStatus.Excluded,
                goldRim: status == FocusStatus.Completed || status == FocusStatus.InProgress);

            // Decision link badge on top-right of nameplate
            int linkedCount = _engine.GetDecisionsUnlockedByFocus(focus.Id).Count;
            if (linkedCount > 0 && _zoom >= 0.72f)
            {
                var tagRect = new Rectangle(plateRect.Right - 46, plateRect.Top + 4, 42, 16);
                using var tb = new SolidBrush(Color.FromArgb(32, 46, 56));
                using var tp = new Pen(Hoi4Theme.BrassDark, 1f);
                g.FillRectangle(tb, tagRect);
                g.DrawRectangle(tp, tagRect);
                TextRenderer.DrawText(g, $"📜+{linkedCount}", Hoi4Theme.FontSmall, tagRect, Hoi4Theme.TextGold,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            // Title text
            int textTop = medRect.Bottom + 2;
            var titleRect = new Rectangle(plateRect.X + 6, textTop, plateRect.Width - 12, 20);
            TextRenderer.DrawText(g, focus.Title, Hoi4Theme.FontBodyBold, titleRect,
                status == FocusStatus.Locked ? Hoi4Theme.TextMuted : Hoi4Theme.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // Bottom status strip / progress bar
            var footerRect = new Rectangle(plateRect.X + 8, plateRect.Bottom - 20, plateRect.Width - 16, 14);
            if (status == FocusStatus.InProgress)
            {
                double ratio = Math.Clamp(focus.ElapsedSeconds / Math.Max(1, focus.DurationSeconds), 0, 1);
                double remain = Math.Max(0, focus.DurationSeconds - focus.ElapsedSeconds);
                Hoi4Theme.DrawProgressBar(g, footerRect, ratio, Hoi4Theme.FocusBarStart, Hoi4Theme.FocusBarEnd,
                    $"{ratio:P0} · {GameEngine.FormatShortDuration(remain)}");
            }
            else
            {
                string sub = status switch
                {
                    FocusStatus.Completed => "✓ 已完成",
                    FocusStatus.Available => $"⏱ {GameEngine.FormatShortDuration(focus.DurationSeconds)}",
                    FocusStatus.Excluded => "✕ 互斥锁定",
                    _ => $"🔒 {GameEngine.FormatShortDuration(focus.DurationSeconds)}"
                };
                TextRenderer.DrawText(g, sub, Hoi4Theme.FontSmall, footerRect,
                    status == FocusStatus.Completed ? Hoi4Theme.TextGreen : (status == FocusStatus.Excluded ? Hoi4Theme.TextRed : Hoi4Theme.TextSecondary),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private string? HitTestNode(Point pt)
        {
            foreach (var kv in _nodeRects)
            {
                if (kv.Value.Contains(pt)) return kv.Key;
            }
            return null;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;

            var hit = HitTestNode(e.Location);
            if (hit is not null)
            {
                Hoi4SoundService.Play(Hoi4Sfx.UiClick);
                SelectedFocusId = hit;
                FocusSelected?.Invoke(hit);
                Invalidate();
            }
            else
            {
                _dragging = true;
                _dragStart = e.Location;
                _panStartX = _panX;
                _panStartY = _panY;
                Cursor = Cursors.SizeAll;
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            var hit = HitTestNode(e.Location);
            if (hit is not null)
            {
                FocusDoubleClicked?.Invoke(hit);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                _panX = _panStartX + (e.X - _dragStart.X);
                _panY = _panStartY + (e.Y - _dragStart.Y);
                Hoi4TooltipForm.HideTooltip(this);
                Invalidate();
                return;
            }

            var hit = HitTestNode(e.Location);
            if (hit != _hoveredId)
            {
                _hoveredId = hit;
                Cursor = hit is not null ? Cursors.Hand : Cursors.Default;
                Invalidate();

                if (hit is not null)
                {
                    Hoi4SoundService.Play(Hoi4Sfx.UiHover);
                    string capturedId = hit;
                    Hoi4TooltipForm.ShowTooltip(this, () =>
                    {
                        var f = _engine.GetFocus(capturedId);
                        return f is null ? null : Hoi4TooltipBuilder.BuildFocusTooltip(_engine, f);
                    }, PointToScreen(e.Location));
                }
                else
                {
                    Hoi4TooltipForm.HideTooltip(this);
                }
            }
            else if (hit is not null)
            {
                Hoi4TooltipForm.UpdateCursor(this, PointToScreen(e.Location));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Cursor = Cursors.Default;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoveredId = null;
            Hoi4TooltipForm.HideTooltip(this);
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            float oldZoom = _zoom;
            float factor = e.Delta > 0 ? 1.12f : 0.89f;
            _zoom = Math.Clamp(_zoom * factor, 0.55f, 1.55f);

            // Zoom towards cursor position
            float wx = (e.X - _panX) / oldZoom;
            float wy = (e.Y - _panY) / oldZoom;
            _panX = e.X - wx * _zoom;
            _panY = e.Y - wy * _zoom;
            Invalidate();
        }
    }
}
