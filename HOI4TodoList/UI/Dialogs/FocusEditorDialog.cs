using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI.Dialogs
{
    public sealed class FocusEditorDialog : Form
    {
        private readonly GameEngine _engine;
        private readonly NationalFocus _editing;
        private readonly bool _isNew;

        private readonly TextBox _txtTitle;
        private readonly ComboBox _cmbIcon;
        private readonly NumericUpDown _numCol;
        private readonly NumericUpDown _numRow;
        private readonly NumericUpDown _numDays;
        private readonly NumericUpDown _numHours;
        private readonly NumericUpDown _numSeconds;
        private readonly CheckedListBox _lstPrereq;
        private readonly CheckBox _chkAnyPrereq;
        private readonly NumericUpDown _numRewardPp;
        private readonly NumericUpDown _numRewardStab;
        private readonly TextBox _txtSpiritName;
        private readonly NumericUpDown _numSpiritBonus;
        private readonly TextBox _txtDesc;

        // Quick inline "create decision unlocked by this focus"
        private readonly CheckBox _chkCreateLinkedDec;
        private readonly TextBox _txtLinkedDecTitle;
        private readonly ComboBox _cmbLinkedDecTiming;
        private readonly ComboBox _cmbLinkedDecType;

        private sealed record ComboItem(string Id, string Display)
        {
            public override string ToString() => Display;
        }

        public NationalFocus ResultFocus => _editing;
        public DecisionItem? NewlyCreatedLinkedDecision { get; private set; }

        public FocusEditorDialog(GameEngine engine, NationalFocus? existing = null)
        {
            _engine = engine;
            _isNew = existing is null;

            if (existing is not null)
            {
                _editing = existing;
            }
            else
            {
                var (autoCol, autoRow) = FindNextFreeSlot(engine);
                _editing = new NationalFocus
                {
                    Title = "",
                    GridColumn = autoCol,
                    GridRow = autoRow,
                    DurationSeconds = 7 * 86400,
                    RewardPoliticalPower = 60,
                    RewardStability = 5,
                    RewardFocusMorale = 5
                };
            }

            Text = _isNew ? "新建国家焦点 (National Focus)" : $"编辑国策 - {_editing.Title}";
            Size = new Size(575, 710);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Hoi4Theme.BgWindow;
            ForeColor = Hoi4Theme.TextPrimary;
            Font = Hoi4Theme.FontBody;
            HandleCreated += (_, _) => Hoi4Theme.ApplyDarkTitleBar(this);

            var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16) };
            Controls.Add(panel);

            int y = 14;
            AddLabel(panel, "国策名称：", 16, y + 4);
            _txtTitle = AddTextBox(panel, _editing.Title, 112, y, 252);
            _txtTitle.PlaceholderText = "例如：学习一星期 / 攻克算法题库";

            AddLabel(panel, "图标：", 372, y + 4);
            _cmbIcon = AddCombo(panel, 414, y, 120);
            foreach (IconKind ik in Enum.GetValues<IconKind>())
                _cmbIcon.Items.Add(new ComboItem(ik.ToString(), Hoi4Icons.GetIconLabel(ik)));
            SelectComboById(_cmbIcon, _editing.Icon.ToString());
            y += 36;

            // Grid position
            AddLabel(panel, "树形位置：", 16, y + 4);
            AddLabel(panel, "列 (横)：", 112, y + 4);
            _numCol = AddNum(panel, 174, y, 60, -5, 20, _editing.GridColumn);
            AddLabel(panel, "行 (层)：", 248, y + 4);
            _numRow = AddNum(panel, 310, y, 60, 0, 20, _editing.GridRow);
            AddLabel(panel, "（行越大越靠下）", 378, y + 4);
            y += 36;

            // Duration
            AddLabel(panel, "国策耗时：", 16, y + 4);
            var ts = TimeSpan.FromSeconds(Math.Max(5, _editing.DurationSeconds));
            _numDays = AddNum(panel, 112, y, 56, 0, 365, ts.Days);
            AddLabel(panel, "天", 171, y + 4);
            _numHours = AddNum(panel, 194, y, 54, 0, 23, ts.Hours);
            AddLabel(panel, "时", 251, y + 4);
            _numSeconds = AddNum(panel, 274, y, 62, 0, 3599, ts.Minutes * 60 + ts.Seconds);
            AddLabel(panel, "秒", 340, y + 4);

            AddDurPreset(panel, "15秒", 368, y, 0, 0, 15);
            AddDurPreset(panel, "3天", 422, y, 3, 0, 0);
            AddDurPreset(panel, "7天", 476, y, 7, 0, 0);
            y += 38;

            // Prerequisites checklist
            AddLabel(panel, "前置国策（勾选后在国策树自动连线）：", 16, y);
            _chkAnyPrereq = new CheckBox
            {
                Text = "满足任一前置即可",
                Checked = _editing.RequireAnyPrerequisite,
                Location = new Point(386, y - 2),
                AutoSize = true,
                ForeColor = Hoi4Theme.TextCyan,
                Font = Hoi4Theme.FontSmall
            };
            panel.Controls.Add(_chkAnyPrereq);
            y += 22;

            _lstPrereq = new CheckedListBox
            {
                Location = new Point(16, y),
                Size = new Size(518, 86),
                CheckOnClick = true,
                BorderStyle = BorderStyle.FixedSingle
            };
            Hoi4Theme.StyleInputControl(_lstPrereq);
            foreach (var f in engine.State.Focuses.Where(x => x.Id != _editing.Id))
            {
                int idx = _lstPrereq.Items.Add(new ComboItem(f.Id, $"{f.Title} (第{f.GridRow + 1}层, 列{f.GridColumn})"));
                if (_editing.PrerequisiteIds.Contains(f.Id))
                {
                    _lstPrereq.SetItemChecked(idx, true);
                }
            }
            panel.Controls.Add(_lstPrereq);
            y += 96;

            // Rewards & National Spirit
            AddLabel(panel, "奖励点数：", 16, y + 4);
            _numRewardPp = AddNum(panel, 112, y, 66, 0, 999, _editing.RewardPoliticalPower);
            AddLabel(panel, "稳定度+：", 192, y + 4);
            _numRewardStab = AddNum(panel, 260, y, 62, 0, 50, (decimal)_editing.RewardStability);
            y += 36;

            AddLabel(panel, "授予国家精神：", 16, y + 4);
            _txtSpiritName = AddTextBox(panel, _editing.GrantSpiritName ?? "", 112, y, 224);
            _txtSpiritName.PlaceholderText = "可选，如：学霸光环";
            AddLabel(panel, "点数加成%：", 346, y + 4);
            _numSpiritBonus = AddNum(panel, 434, y, 64, 0, 100, (decimal)_editing.GrantSpiritPpBonusPercent);
            y += 40;

            // Inline Quick Create Linked Decision!
            var linkBox = new Panel
            {
                Location = new Point(16, y),
                Size = new Size(518, 96),
                BackColor = Color.FromArgb(28, 36, 42)
            };
            linkBox.Paint += (_, e) =>
            {
                using var p = new Pen(Hoi4Theme.BrassDark, 1f);
                e.Graphics.DrawRectangle(p, 0, 0, linkBox.Width - 1, linkBox.Height - 1);
            };

            _chkCreateLinkedDec = new CheckBox
            {
                Text = "顺便创建一个由本国策开启的专属决议（一键体验国策解锁决议！）",
                Location = new Point(10, 8),
                AutoSize = true,
                ForeColor = Hoi4Theme.TextGold,
                Font = Hoi4Theme.FontSmallBold
            };
            linkBox.Controls.Add(_chkCreateLinkedDec);

            AddLabel(linkBox, "决议名：", 12, 38);
            _txtLinkedDecTitle = AddTextBox(linkBox, "", 72, 34, 214);
            _txtLinkedDecTitle.PlaceholderText = "例如：每日复习 40 分钟";

            _cmbLinkedDecTiming = AddCombo(linkBox, 294, 34, 212);
            _cmbLinkedDecTiming.Items.Add(new ComboItem("OnFocusStartedOrCompleted", "开始国策时立即开启"));
            _cmbLinkedDecTiming.Items.Add(new ComboItem("OnFocusCompleted", "完成国策后开启"));
            _cmbLinkedDecTiming.SelectedIndex = 0;

            AddLabel(linkBox, "类型：", 12, 68);
            _cmbLinkedDecType = AddCombo(linkBox, 72, 64, 434);
            _cmbLinkedDecType.Items.Add(new ComboItem("TimedMission", "限时截止任务（开启即启动 24 小时倒计时）"));
            _cmbLinkedDecType.Items.Add(new ComboItem("ActiveTimed", "持续倒计时决议（可重复执行 60 分钟倒计时）"));
            _cmbLinkedDecType.Items.Add(new ComboItem("Standard", "常规一次性决议"));
            _cmbLinkedDecType.SelectedIndex = 0;

            panel.Controls.Add(linkBox);
            y += 108;

            // Description
            AddLabel(panel, "国策背景描述：", 16, y);
            y += 22;
            _txtDesc = new TextBox
            {
                Location = new Point(16, y),
                Size = new Size(518, 76),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.FixedSingle,
                Text = _editing.Description
            };
            Hoi4Theme.StyleInputControl(_txtDesc);
            panel.Controls.Add(_txtDesc);
            y += 88;

            var btnCancel = new Button { Text = "取消", Location = new Point(344, y), Size = new Size(90, 32), DialogResult = DialogResult.Cancel };
            Hoi4Theme.StyleNativeButton(btnCancel);

            var btnSave = new Button { Text = _isNew ? "创建国策" : "保存修改", Location = new Point(442, y), Size = new Size(92, 32) };
            Hoi4Theme.StyleNativeButton(btnSave, gold: true);
            btnSave.Click += (_, _) => OnSave();

            panel.Controls.AddRange([btnCancel, btnSave]);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private void AddDurPreset(Panel p, string text, int x, int y, int d, int h, int s)
        {
            var btn = new Button { Text = text, Location = new Point(x, y - 1), Size = new Size(48, 26) };
            Hoi4Theme.StyleNativeButton(btn);
            btn.Click += (_, _) =>
            {
                _numDays.Value = d;
                _numHours.Value = h;
                _numSeconds.Value = s;
            };
            p.Controls.Add(btn);
        }

        private static (int Col, int Row) FindNextFreeSlot(GameEngine engine)
        {
            var occupied = engine.State.Focuses.Select(f => (f.GridColumn, f.GridRow)).ToHashSet();
            for (int r = 0; r <= 6; r++)
            {
                for (int c = 0; c <= 5; c++)
                {
                    if (!occupied.Contains((c, r))) return (c, r);
                }
            }
            return (0, engine.State.Focuses.Count);
        }

        private void OnSave()
        {
            string title = _txtTitle.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show("请输入国策名称！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _editing.Title = title;
            if (Enum.TryParse<IconKind>((_cmbIcon.SelectedItem as ComboItem)?.Id, out var ik)) _editing.Icon = ik;
            _editing.GridColumn = (int)_numCol.Value;
            _editing.GridRow = (int)_numRow.Value;

            double totalSec = (double)_numDays.Value * 86400 + (double)_numHours.Value * 3600 + (double)_numSeconds.Value;
            if (totalSec < 5) totalSec = 5;
            _editing.DurationSeconds = totalSec;

            _editing.RequireAnyPrerequisite = _chkAnyPrereq.Checked;
            _editing.PrerequisiteIds = _lstPrereq.CheckedItems.OfType<ComboItem>().Select(ci => ci.Id).ToList();

            _editing.RewardPoliticalPower = (int)_numRewardPp.Value;
            _editing.RewardStability = (double)_numRewardStab.Value;
            _editing.GrantSpiritName = string.IsNullOrWhiteSpace(_txtSpiritName.Text) ? null : _txtSpiritName.Text.Trim();
            _editing.GrantSpiritPpBonusPercent = (double)_numSpiritBonus.Value;
            _editing.Description = _txtDesc.Text.Trim();

            if (_chkCreateLinkedDec.Checked && !string.IsNullOrWhiteSpace(_txtLinkedDecTitle.Text))
            {
                Enum.TryParse<FocusUnlockTiming>((_cmbLinkedDecTiming.SelectedItem as ComboItem)?.Id, out var timing);
                Enum.TryParse<DecisionType>((_cmbLinkedDecType.SelectedItem as ComboItem)?.Id, out var dtype);

                double dur = dtype switch
                {
                    DecisionType.TimedMission => 24 * 3600,
                    DecisionType.ActiveTimed => 60 * 60,
                    _ => 3600
                };

                string catId = _engine.State.Categories.FirstOrDefault(c => c.Id == "cat_strategic")?.Id
                    ?? _engine.State.Categories.FirstOrDefault()?.Id
                    ?? string.Empty;

                NewlyCreatedLinkedDecision = new DecisionItem
                {
                    CategoryId = catId,
                    Title = _txtLinkedDecTitle.Text.Trim(),
                    Description = $"由国家焦点「{_editing.Title}」开启的专属行动决议。",
                    Icon = _editing.Icon,
                    Type = dtype,
                    Status = DecisionStatus.Available,
                    DurationSeconds = dur,
                    RemainingSeconds = dur,
                    IsRepeatable = dtype == DecisionType.ActiveTimed,
                    RequiredFocusId = _editing.Id,
                    FocusUnlockTiming = timing,
                    RewardPoliticalPower = 30,
                    RewardStability = 3.0,
                    RewardFocusMorale = 3.0
                };
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private static void AddLabel(Control parent, string text, int x, int y) =>
            parent.Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = Hoi4Theme.TextSecondary });

        private static TextBox AddTextBox(Control parent, string val, int x, int y, int w)
        {
            var tb = new TextBox { Text = val, Location = new Point(x, y), Width = w, BorderStyle = BorderStyle.FixedSingle };
            Hoi4Theme.StyleInputControl(tb);
            parent.Controls.Add(tb);
            return tb;
        }

        private static ComboBox AddCombo(Control parent, int x, int y, int w)
        {
            var cb = new ComboBox { Location = new Point(x, y), Width = w, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            Hoi4Theme.StyleInputControl(cb);
            parent.Controls.Add(cb);
            return cb;
        }

        private static NumericUpDown AddNum(Control parent, int x, int y, int w, decimal min, decimal max, decimal val)
        {
            var n = new NumericUpDown
            {
                Location = new Point(x, y),
                Width = w,
                Minimum = min,
                Maximum = max,
                Value = Math.Clamp(val, min, max),
                BorderStyle = BorderStyle.FixedSingle
            };
            Hoi4Theme.StyleInputControl(n);
            parent.Controls.Add(n);
            return n;
        }

        private static void SelectComboById(ComboBox cb, string id)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                if (cb.Items[i] is ComboItem ci && ci.Id == id)
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }
    }
}
