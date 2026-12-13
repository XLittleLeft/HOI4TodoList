using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI.Dialogs
{
    public sealed class DecisionEditorDialog : Form
    {
        private readonly GameEngine _engine;
        private readonly DecisionItem _editing;
        private readonly bool _isNew;

        private readonly TextBox _txtTitle;
        private readonly ComboBox _cmbCategory;
        private readonly ComboBox _cmbType;
        private readonly ComboBox _cmbIcon;
        private readonly NumericUpDown _numDays;
        private readonly NumericUpDown _numHours;
        private readonly NumericUpDown _numMins;
        private readonly NumericUpDown _numCostPp;
        private readonly NumericUpDown _numRewardPp;
        private readonly NumericUpDown _numRewardStab;
        private readonly NumericUpDown _numPenaltyStab;
        private readonly CheckBox _chkRepeatable;
        private readonly CheckBox _chkNaturalDay;
        private readonly NumericUpDown _numCooldownHours;
        private readonly ComboBox _cmbReqFocus;
        private readonly ComboBox _cmbFocusTiming;
        private readonly TextBox _txtSubConditions;
        private readonly TextBox _txtDesc;

        private sealed record ComboItem(string Id, string Display)
        {
            public override string ToString() => Display;
        }

        public DecisionItem ResultItem => _editing;

        public DecisionEditorDialog(GameEngine engine, DecisionItem? existing = null, string? presetRequiredFocusId = null)
        {
            _engine = engine;
            _isNew = existing is null;
            _editing = existing ?? new DecisionItem
            {
                CategoryId = engine.State.Categories.FirstOrDefault()?.Id ?? string.Empty,
                RequiredFocusId = presetRequiredFocusId,
                FocusUnlockTiming = FocusUnlockTiming.OnFocusCompleted,
                Type = DecisionType.TimedMission,
                DurationSeconds = 24 * 3600,
                RemainingSeconds = 24 * 3600
            };

            Text = _isNew ? "新建决议 / 倒计时任务" : $"编辑决议 - {_editing.Title}";
            Size = new Size(560, 712);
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
            AddLabel(panel, "决议标题：", 16, y + 4);
            _txtTitle = AddTextBox(panel, _editing.Title == "新决议" && _isNew ? "" : _editing.Title, 118, y, 400);
            _txtTitle.PlaceholderText = "例如：完成高数第三章刷题 / 专注阅读 45 分钟";
            y += 36;

            AddLabel(panel, "所属分类：", 16, y + 4);
            _cmbCategory = AddCombo(panel, 118, y, 185);
            foreach (var c in engine.State.Categories)
                _cmbCategory.Items.Add(new ComboItem(c.Id, c.Name));
            SelectComboById(_cmbCategory, _editing.CategoryId);

            AddLabel(panel, "图标样式：", 315, y + 4);
            _cmbIcon = AddCombo(panel, 390, y, 128);
            foreach (IconKind ik in Enum.GetValues<IconKind>())
                _cmbIcon.Items.Add(new ComboItem(ik.ToString(), Hoi4Icons.GetIconLabel(ik)));
            SelectComboById(_cmbIcon, _editing.Icon.ToString());
            y += 36;

            AddLabel(panel, "决议类型：", 16, y + 4);
            _cmbType = AddCombo(panel, 118, y, 400);
            _cmbType.Items.Add(new ComboItem("Standard", "常规决议（点击立即完成）"));
            _cmbType.Items.Add(new ComboItem("ActiveTimed", "持续倒计时决议（点击后绿色倒计时，结束自动完成，如番茄钟）"));
            _cmbType.Items.Add(new ComboItem("TimedMission", "限时截止任务（HOI4 红色倒计时，逾期触发惩罚！）"));
            SelectComboById(_cmbType, _editing.Type.ToString());
            y += 38;

            // Countdown Duration Row
            AddLabel(panel, "倒计时时长：", 16, y + 4);
            var ts = TimeSpan.FromSeconds(Math.Max(60, _editing.DurationSeconds));
            _numDays = AddNum(panel, 118, y, 64, 0, 365, ts.Days);
            AddLabel(panel, "天", 185, y + 4);
            _numHours = AddNum(panel, 210, y, 60, 0, 23, ts.Hours);
            AddLabel(panel, "时", 274, y + 4);
            _numMins = AddNum(panel, 298, y, 60, 0, 59, ts.Minutes);
            AddLabel(panel, "分", 362, y + 4);

            // Quick duration preset buttons
            AddQuickPreset(panel, "25分", 390, y, 0, 0, 25);
            AddQuickPreset(panel, "24时", 434, y, 1, 0, 0);
            AddQuickPreset(panel, "7天", 478, y, 7, 0, 0);
            y += 32;

            _chkNaturalDay = new CheckBox
            {
                Text = "按自然日同步倒计时（对应当天 00:00~24:00 真实剩余时间，跨天 00:00 自动刷新）",
                Checked = _editing.SyncWithNaturalDay,
                Location = new Point(118, y),
                AutoSize = true,
                ForeColor = Hoi4Theme.TextGold,
                Font = Hoi4Theme.FontSmall
            };
            panel.Controls.Add(_chkNaturalDay);
            y += 30;

            // Cost & Rewards
            AddLabel(panel, "消耗点数：", 16, y + 4);
            _numCostPp = AddNum(panel, 118, y, 68, 0, 999, _editing.PoliticalPowerCost);
            AddLabel(panel, "奖励点数：", 204, y + 4);
            _numRewardPp = AddNum(panel, 280, y, 68, 0, 999, _editing.RewardPoliticalPower);
            AddLabel(panel, "稳定度+：", 362, y + 4);
            _numRewardStab = AddNum(panel, 434, y, 68, 0, 50, (decimal)_editing.RewardStability);
            y += 36;

            AddLabel(panel, "超时扣稳定：", 16, y + 4);
            _numPenaltyStab = AddNum(panel, 118, y, 68, 0, 50, (decimal)_editing.PenaltyStability);

            _chkRepeatable = new CheckBox
            {
                Text = "可重复执行",
                Checked = _editing.IsRepeatable,
                Location = new Point(204, y + 3),
                AutoSize = true,
                ForeColor = Hoi4Theme.TextPrimary
            };
            panel.Controls.Add(_chkRepeatable);

            AddLabel(panel, "冷却(时)：", 315, y + 4);
            _numCooldownHours = AddNum(panel, 390, y, 72, 0, 720, (decimal)Math.Round(_editing.CooldownSeconds / 3600.0));
            y += 38;

            // Focus Unlock linkage
            AddLabel(panel, "绑定开启国策：", 16, y + 4);
            _cmbReqFocus = AddCombo(panel, 118, y, 224);
            _cmbReqFocus.Items.Add(new ComboItem("", "（无国策限制，默认可用）"));
            foreach (var f in engine.State.Focuses)
                _cmbReqFocus.Items.Add(new ComboItem(f.Id, $"国策：{f.Title}"));
            SelectComboById(_cmbReqFocus, _editing.RequiredFocusId ?? "");

            _cmbFocusTiming = AddCombo(panel, 350, y, 168);
            _cmbFocusTiming.Items.Add(new ComboItem("OnFocusCompleted", "国策完成后开启"));
            _cmbFocusTiming.Items.Add(new ComboItem("OnFocusStartedOrCompleted", "国策开始即开启"));
            SelectComboById(_cmbFocusTiming, _editing.FocusUnlockTiming.ToString());
            y += 38;

            // Sub-conditions
            AddLabel(panel, "完成子条件（每行一条，可选）：", 16, y);
            y += 22;
            _txtSubConditions = new TextBox
            {
                Location = new Point(16, y),
                Size = new Size(502, 82),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.FixedSingle,
                Text = string.Join(Environment.NewLine, _editing.SubConditions.Select(s => s.Text)),
                PlaceholderText = "例如：\r\n完成章节精读并记录笔记\r\n整理至少 3 道错题"
            };
            Hoi4Theme.StyleInputControl(_txtSubConditions);
            panel.Controls.Add(_txtSubConditions);
            y += 92;

            // Description
            AddLabel(panel, "决议内容与背景说明：", 16, y);
            y += 22;
            _txtDesc = new TextBox
            {
                Location = new Point(16, y),
                Size = new Size(502, 84),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.FixedSingle,
                Text = _editing.Description
            };
            Hoi4Theme.StyleInputControl(_txtDesc);
            panel.Controls.Add(_txtDesc);
            y += 96;

            // Footer Buttons
            var btnCancel = new Button { Text = "取消", Location = new Point(328, y), Size = new Size(90, 32), DialogResult = DialogResult.Cancel };
            Hoi4Theme.StyleNativeButton(btnCancel);

            var btnSave = new Button { Text = _isNew ? "颁布决议" : "保存修改", Location = new Point(426, y), Size = new Size(92, 32) };
            Hoi4Theme.StyleNativeButton(btnSave, gold: true);
            btnSave.Click += (_, _) => OnSave();

            panel.Controls.AddRange([btnCancel, btnSave]);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private void AddQuickPreset(Panel p, string label, int x, int y, int d, int h, int m)
        {
            var b = new Button { Text = label, Location = new Point(x, y - 1), Size = new Size(40, 26) };
            Hoi4Theme.StyleNativeButton(b);
            b.Click += (_, _) =>
            {
                _numDays.Value = d;
                _numHours.Value = h;
                _numMins.Value = m;
            };
            p.Controls.Add(b);
        }

        private void OnSave()
        {
            string title = _txtTitle.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show("请输入决议标题！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _editing.Title = title;
            _editing.CategoryId = (_cmbCategory.SelectedItem as ComboItem)?.Id ?? _engine.State.Categories.First().Id;
            if (Enum.TryParse<IconKind>((_cmbIcon.SelectedItem as ComboItem)?.Id, out var ik)) _editing.Icon = ik;
            if (Enum.TryParse<DecisionType>((_cmbType.SelectedItem as ComboItem)?.Id, out var dt)) _editing.Type = dt;

            double totalSec = (double)_numDays.Value * 86400 + (double)_numHours.Value * 3600 + (double)_numMins.Value * 60;
            if (totalSec < 60) totalSec = 60;
            bool durationChanged = Math.Abs(_editing.DurationSeconds - totalSec) > 1;
            _editing.DurationSeconds = totalSec;
            if (_isNew || durationChanged)
            {
                _editing.RemainingSeconds = totalSec;
            }

            _editing.PoliticalPowerCost = (int)_numCostPp.Value;
            _editing.RewardPoliticalPower = (int)_numRewardPp.Value;
            _editing.RewardStability = (double)_numRewardStab.Value;
            _editing.PenaltyStability = (double)_numPenaltyStab.Value;
            _editing.IsRepeatable = _chkRepeatable.Checked || _chkNaturalDay.Checked;
            _editing.SyncWithNaturalDay = _chkNaturalDay.Checked;
            if (_editing.SyncWithNaturalDay)
            {
                _editing.Type = DecisionType.TimedMission;
                _editing.DurationSeconds = 86400;
                var now = DateTime.Now;
                _editing.RemainingSeconds = Math.Max(1, (now.Date.AddDays(1) - now).TotalSeconds);
                _editing.CalendarDayStamp ??= now.ToString("yyyy-MM-dd");
            }
            _editing.CooldownSeconds = (double)_numCooldownHours.Value * 3600;

            string? reqFocus = (_cmbReqFocus.SelectedItem as ComboItem)?.Id;
            _editing.RequiredFocusId = string.IsNullOrEmpty(reqFocus) ? null : reqFocus;
            if (Enum.TryParse<FocusUnlockTiming>((_cmbFocusTiming.SelectedItem as ComboItem)?.Id, out var timing))
                _editing.FocusUnlockTiming = timing;

            // Preserve check state for existing unchanged sub-condition text
            var oldMap = _editing.SubConditions.ToDictionary(s => s.Text, s => s.IsMet);
            var lines = _txtSubConditions.Text
                .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            _editing.SubConditions = lines.Select(line => new SubCondition
            {
                Text = line,
                IsMet = oldMap.TryGetValue(line, out bool met) && met
            }).ToList();

            _editing.Description = _txtDesc.Text.Trim();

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
            var cb = new ComboBox
            {
                Location = new Point(x, y),
                Width = w,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat
            };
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
