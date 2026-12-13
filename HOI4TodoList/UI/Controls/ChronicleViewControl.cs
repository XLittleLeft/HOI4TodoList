using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI.Controls
{
    public sealed class ChronicleViewControl : UserControl
    {
        private readonly GameEngine _engine;
        private readonly FlowLayoutPanel _spiritsFlow;
        private readonly Panel _logsPanel;
        private readonly TextBox _txtNationName;
        private readonly CheckBox _chkPopups;
        private readonly CheckBox _chkSounds;
        private readonly Button _btnSwitchCountry;
        private readonly Button _btnReset;
        private readonly Label _lblSummary;
        public event Action? CountrySelectRequested;

        public ChronicleViewControl(GameEngine engine)
        {
            _engine = engine;
            Dock = DockStyle.Fill;
            BackColor = Hoi4Theme.BgWindow;
            DoubleBuffered = true;

            var split = new SplitContainer
            {
                Size = new Size(1100, 650),
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 4,
                BackColor = Hoi4Theme.BorderDark
            };
            split.Panel1MinSize = 320;
            split.Panel2MinSize = 300;

            // LEFT: National Spirits, Nation Profile & Backup Settings
            var left = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Hoi4Theme.BgPanelAlt,
                AutoScroll = true,
                Padding = new Padding(16)
            };

            int y = 14;
            left.Controls.Add(MakeTitle("国家精神与永久修正 (National Spirits)", 16, y));
            y += 28;

            _spiritsFlow = new FlowLayoutPanel
            {
                Location = new Point(16, y),
                Size = new Size(440, 210),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoScroll = true,
                BackColor = Hoi4Theme.BgDeep,
                Padding = new Padding(8)
            };
            left.Controls.Add(_spiritsFlow);
            y += 224;

            left.Controls.Add(MakeTitle("综合战绩统计", 16, y));
            y += 26;

            _lblSummary = new Label
            {
                Location = new Point(16, y),
                Size = new Size(440, 86),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = Hoi4Theme.FontBody,
                ForeColor = Hoi4Theme.TextPrimary,
                BackColor = Hoi4Theme.BgDeep,
                Padding = new Padding(10)
            };
            left.Controls.Add(_lblSummary);
            y += 100;

            left.Controls.Add(MakeTitle("指挥部设置与数据存档", 16, y));
            y += 28;

            left.Controls.Add(new Label
            {
                Text = "剧本与国家切换：",
                Location = new Point(16, y + 6),
                AutoSize = true,
                Font = Hoi4Theme.FontBody,
                ForeColor = Hoi4Theme.TextSecondary
            });

            _btnSwitchCountry = new Button
            {
                Text = "⚑ 返回国家选择界面（切换原版 / 专升本 / 自定义国家）",
                Location = new Point(145, y),
                Size = new Size(315, 30)
            };
            Hoi4Theme.StyleNativeButton(_btnSwitchCountry, gold: true);
            _btnSwitchCountry.Click += (_, _) =>
            {
                Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
                CountrySelectRequested?.Invoke();
            };
            left.Controls.Add(_btnSwitchCountry);
            y += 38;

            left.Controls.Add(new Label
            {
                Text = "阵营 / 个人档案名称：",
                Location = new Point(16, y + 4),
                AutoSize = true,
                Font = Hoi4Theme.FontBody,
                ForeColor = Hoi4Theme.TextSecondary
            });

            _txtNationName = new TextBox
            {
                Text = _engine.State.NationName,
                Location = new Point(165, y),
                Width = 175,
                BorderStyle = BorderStyle.FixedSingle
            };
            Hoi4Theme.StyleInputControl(_txtNationName);

            var btnSaveName = new Button { Text = "应用", Location = new Point(348, y - 1), Size = new Size(66, 26) };
            Hoi4Theme.StyleNativeButton(btnSaveName, gold: true);
            btnSaveName.Click += (_, _) =>
            {
                string val = _txtNationName.Text.Trim();
                if (!string.IsNullOrEmpty(val))
                {
                    _engine.State.NationName = val;
                    StorageService.Save(_engine.State);
                    _engine.AddLog("修改指挥部名称", $"已更名为「{val}」", LogSeverity.Info);
                    RefreshView();
                }
            };
            left.Controls.AddRange([_txtNationName, btnSaveName]);
            y += 38;

            _chkPopups = new CheckBox
            {
                Text = "启用钢铁雄心风格事件弹窗（国策完成 / 决议解锁 / 限时超时时弹出）",
                Checked = _engine.State.EnableEventPopups,
                Location = new Point(16, y),
                Size = new Size(440, 24),
                ForeColor = Hoi4Theme.TextPrimary,
                Font = Hoi4Theme.FontSmall,
                Cursor = Cursors.Hand
            };
            _chkPopups.CheckedChanged += (_, _) =>
            {
                _engine.State.EnableEventPopups = _chkPopups.Checked;
                StorageService.Save(_engine.State);
            };
            left.Controls.Add(_chkPopups);
            y += 28;

            _chkSounds = new CheckBox
            {
                Text = "启用钢四风格音效（机械按键 / 卷宗翻页 / 钢印颁布 / 铜管号角）",
                Checked = _engine.State.EnableSoundEffects,
                Location = new Point(16, y),
                Size = new Size(348, 24),
                ForeColor = Hoi4Theme.TextPrimary,
                Font = Hoi4Theme.FontSmall,
                Cursor = Cursors.Hand
            };
            _chkSounds.CheckedChanged += (_, _) =>
            {
                _engine.State.EnableSoundEffects = _chkSounds.Checked;
                Hoi4SoundService.Enabled = _chkSounds.Checked;
                if (_chkSounds.Checked) Hoi4SoundService.Play(Hoi4Sfx.DecisionComplete);
                StorageService.Save(_engine.State);
            };

            var btnTestHorn = new Button { Text = "🔊 试听号角", Location = new Point(368, y - 2), Size = new Size(92, 26) };
            Hoi4Theme.StyleNativeButton(btnTestHorn, gold: true);
            btnTestHorn.Click += (_, _) =>
            {
                bool prev = Hoi4SoundService.Enabled;
                Hoi4SoundService.Enabled = true;
                Hoi4SoundService.Play(Hoi4Sfx.FocusComplete);
                Hoi4SoundService.Enabled = prev;
            };
            left.Controls.AddRange([_chkSounds, btnTestHorn]);
            y += 36;

            var btnExport = new Button { Text = "导出 JSON", Location = new Point(16, y), Size = new Size(92, 30) };
            Hoi4Theme.StyleNativeButton(btnExport);
            btnExport.Click += (_, _) => ExportBackup();

            var btnImport = new Button { Text = "导入 JSON", Location = new Point(114, y), Size = new Size(92, 30) };
            Hoi4Theme.StyleNativeButton(btnImport);
            btnImport.Click += (_, _) => ImportBackup();

            var btnOpenDir = new Button { Text = "📂 打开存档目录", Location = new Point(212, y), Size = new Size(116, 30) };
            Hoi4Theme.StyleNativeButton(btnOpenDir, gold: true);
            btnOpenDir.Click += (_, _) =>
            {
                try
                {
                    System.Diagnostics.Process.Start("explorer.exe", StorageService.GetAppFolder());
                }
                catch { }
            };

            _btnReset = new Button { Text = "重置当前国家", Location = new Point(334, y), Size = new Size(126, 30) };
            Hoi4Theme.StyleNativeButton(_btnReset, danger: true);
            _btnReset.Click += (_, _) =>
            {
                if (MessageBox.Show($"将重置当前国家「{_engine.State.NationName}」为初始开局数据（其他国家的独立存档不受影响），确定吗？", "重置确认",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    _engine.ResetToDefault();
                }
            };
            left.Controls.AddRange([btnExport, btnImport, btnOpenDir, _btnReset]);

            split.Panel1.Controls.Add(left);

            // RIGHT: Event Chronicle Log
            var right = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Hoi4Theme.BgWindow,
                Padding = new Padding(16)
            };
            right.Controls.Add(MakeTitle("战略编年史 · 执行日志 (Chronicle)", 16, 14));

            _logsPanel = new Panel
            {
                Location = new Point(16, 44),
                Size = new Size(right.Width - 32, right.Height - 60),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Hoi4Theme.BgDeep,
                AutoScroll = true,
                Padding = new Padding(10)
            };
            right.Controls.Add(_logsPanel);
            split.Panel2.Controls.Add(right);

            Controls.Add(split);

            HandleCreated += (_, _) =>
            {
                BeginInvoke(() =>
                {
                    if (split.Width > 740) split.SplitterDistance = (int)(split.Width * 0.48);
                });
            };

            RefreshView();
        }

        private static Label MakeTitle(string text, int x, int y) => new()
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            Font = Hoi4Theme.FontTitle,
            ForeColor = Hoi4Theme.TextGold
        };

        public void RefreshView()
        {
            _txtNationName.Text = _engine.State.NationName;
            _chkPopups.Checked = _engine.State.EnableEventPopups;
            _chkSounds.Checked = _engine.State.EnableSoundEffects;
            _btnReset.Text = "重置该国进度";

            // Rebuild Spirits cards
            _spiritsFlow.SuspendLayout();
            _spiritsFlow.Controls.Clear();
            foreach (var spirit in _engine.State.Spirits)
            {
                var card = new Panel
                {
                    Size = new Size(196, 78),
                    Margin = new Padding(5),
                    Cursor = Cursors.Hand,
                    BackColor = Color.Transparent
                };
                card.Paint += (_, e) =>
                {
                    Hoi4Theme.DrawBevelPanel(e.Graphics, new Rectangle(0, 0, card.Width, card.Height),
                        Color.FromArgb(46, 56, 64), Color.FromArgb(26, 33, 39), Hoi4Theme.BrassMid, goldTrim: true);
                    Hoi4Icons.DrawEmblemBadge(e.Graphics, new Rectangle(10, 18, 40, 40), spirit.Icon, Hoi4Theme.BrassBright, goldRim: true);
                    TextRenderer.DrawText(e.Graphics, spirit.Name, Hoi4Theme.FontBodyBold,
                        new Rectangle(58, 12, card.Width - 66, 22), Hoi4Theme.TextGold,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    string eff = spirit.PoliticalPowerBonusPercent > 0
                        ? $"政治点数获取 +{spirit.PoliticalPowerBonusPercent:0.#}%"
                        : "初始战略状态";
                    TextRenderer.DrawText(e.Graphics, eff, Hoi4Theme.FontSmall,
                        new Rectangle(58, 36, card.Width - 66, 30),
                        spirit.PoliticalPowerBonusPercent > 0 ? Hoi4Theme.TextGreen : Hoi4Theme.TextSecondary,
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                };
                var captured = spirit;
                card.MouseEnter += (_, _) => Hoi4TooltipForm.ShowTooltip(card, () => new Hoi4TooltipData
                {
                    Title = $"国家精神：{captured.Name}",
                    BadgeText = captured.PoliticalPowerBonusPercent > 0 ? $"+{captured.PoliticalPowerBonusPercent:0.#}% PP" : "修正",
                    BadgeColor = Hoi4Theme.BrassBright,
                    Icon = captured.Icon,
                    FlavorText = captured.Description,
                    FooterHint = $"获得时间：{captured.AcquiredAt:yyyy-MM-dd HH:mm}"
                }, Cursor.Position);
                card.MouseMove += (_, _) => Hoi4TooltipForm.UpdateCursor(card, Cursor.Position);
                card.MouseLeave += (_, _) => Hoi4TooltipForm.HideTooltip(card);

                _spiritsFlow.Controls.Add(card);
            }
            _spiritsFlow.ResumeLayout();

            // Summary KPIs
            int doneFocus = _engine.State.Focuses.Count(f => f.IsCompleted);
            int totalFocus = _engine.State.Focuses.Count;
            int activeTimed = _engine.State.Decisions.Count(d => d.Status == DecisionStatus.InProgress);
            string nationFile = Path.GetFileName(StorageService.GetNationFilePath(_engine.State.NationId));
            _lblSummary.Text =
                $"• 已完成待办决议：{_engine.State.TotalCompletedDecisions} 次    |    进行中倒计时：{activeTimed} 项\n" +
                $"• 已完成国家焦点：{doneFocus} / {totalFocus} 项    |    限时逾期次数：{_engine.State.TotalFailedMissions} 次\n" +
                $"• 精神点数加成：+{_engine.TotalPoliticalPowerBonusPercent:0.#}%    |    独立存档：nations\\{nationFile}";

            // Rebuild Logs
            _logsPanel.SuspendLayout();
            _logsPanel.Controls.Clear();
            int ly = 8;
            int lw = Math.Max(260, _logsPanel.ClientSize.Width - 26);

            foreach (var entry in _engine.State.Logs.Take(60))
            {
                Color accent = entry.Severity switch
                {
                    LogSeverity.Success => Hoi4Theme.TextGreen,
                    LogSeverity.Warning => Hoi4Theme.TextRed,
                    LogSeverity.Focus => Hoi4Theme.BrassBright,
                    _ => Hoi4Theme.TextCyan
                };

                var row = new Panel
                {
                    Location = new Point(8, ly),
                    Size = new Size(lw, 50),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    BackColor = Color.FromArgb(24, 31, 36)
                };
                var capturedEntry = entry;
                row.Paint += (_, e) =>
                {
                    using var bar = new SolidBrush(accent);
                    e.Graphics.FillRectangle(bar, 0, 0, 4, row.Height);
                    using var pen = new Pen(Color.FromArgb(42, 52, 60), 1f);
                    e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);

                    string stamp = capturedEntry.Timestamp.ToString("MM-dd HH:mm:ss");
                    TextRenderer.DrawText(e.Graphics, $"[{stamp}]  {capturedEntry.Title}", Hoi4Theme.FontSmallBold,
                        new Rectangle(12, 5, row.Width - 20, 19), accent,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(e.Graphics, capturedEntry.Detail, Hoi4Theme.FontSmall,
                        new Rectangle(12, 25, row.Width - 20, 20), Hoi4Theme.TextSecondary,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                };
                _logsPanel.Controls.Add(row);
                ly += 56;
            }
            _logsPanel.ResumeLayout();
        }

        private void ExportBackup()
        {
            using var sfd = new SaveFileDialog
            {
                Filter = "HOI4 Todo 存档 (*.json)|*.json",
                FileName = $"HOI4TodoList_Backup_{DateTime.Now:yyyyMMdd}.json"
            };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                StorageService.Save(_engine.State, sfd.FileName);
                MessageBox.Show("导出备份成功！", "导出完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ImportBackup()
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "HOI4 Todo 存档 (*.json)|*.json"
            };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    var imported = StorageService.ImportFromFile(ofd.FileName);
                    if (imported is not null)
                    {
                        _engine.ReplaceState(imported);
                        MessageBox.Show("导入存档成功！", "导入完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"导入失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
