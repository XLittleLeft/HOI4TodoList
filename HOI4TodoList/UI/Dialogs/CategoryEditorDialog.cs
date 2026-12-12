using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI.Dialogs
{
    public sealed class CategoryEditorDialog : Form
    {
        private readonly DecisionCategory _editing;
        private readonly TextBox _txtName;
        private readonly ComboBox _cmbIcon;
        private readonly ComboBox _cmbTone;
        private readonly ComboBox _cmbFocus;
        private readonly ComboBox _cmbTiming;
        private readonly TextBox _txtDesc;

        private sealed record ComboItem(string Id, string Display)
        {
            public override string ToString() => Display;
        }

        public DecisionCategory ResultCategory => _editing;

        public CategoryEditorDialog(GameEngine engine, DecisionCategory? existing = null)
        {
            bool isNew = existing is null;
            _editing = existing ?? new DecisionCategory { Name = "" };

            Text = isNew ? "新建决议分类" : $"编辑分类 - {_editing.Name}";
            Size = new Size(490, 410);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Hoi4Theme.BgWindow;
            ForeColor = Hoi4Theme.TextPrimary;
            Font = Hoi4Theme.FontBody;
            HandleCreated += (_, _) => Hoi4Theme.ApplyDarkTitleBar(this);

            int y = 18;
            Controls.Add(new Label { Text = "分类名称：", Location = new Point(18, y + 4), AutoSize = true, ForeColor = Hoi4Theme.TextSecondary });
            _txtName = new TextBox { Text = _editing.Name, Location = new Point(110, y), Width = 345, BorderStyle = BorderStyle.FixedSingle, PlaceholderText = "例如：期末冲刺 / 工作专项" };
            Hoi4Theme.StyleInputControl(_txtName);
            Controls.Add(_txtName);
            y += 38;

            Controls.Add(new Label { Text = "分类图标：", Location = new Point(18, y + 4), AutoSize = true, ForeColor = Hoi4Theme.TextSecondary });
            _cmbIcon = new ComboBox { Location = new Point(110, y), Width = 148, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            Hoi4Theme.StyleInputControl(_cmbIcon);
            foreach (IconKind ik in Enum.GetValues<IconKind>())
                _cmbIcon.Items.Add(new ComboItem(ik.ToString(), Hoi4Icons.GetIconLabel(ik)));
            SelectById(_cmbIcon, _editing.Icon.ToString());
            Controls.Add(_cmbIcon);

            Controls.Add(new Label { Text = "色调：", Location = new Point(272, y + 4), AutoSize = true, ForeColor = Hoi4Theme.TextSecondary });
            _cmbTone = new ComboBox { Location = new Point(320, y), Width = 135, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            Hoi4Theme.StyleInputControl(_cmbTone);
            _cmbTone.Items.Add(new ComboItem("Steel", "钢铁灰蓝"));
            _cmbTone.Items.Add(new ComboItem("Gold", "荣誉黄铜"));
            _cmbTone.Items.Add(new ComboItem("Crimson", "紧急赤红"));
            _cmbTone.Items.Add(new ComboItem("Emerald", "行动军绿"));
            _cmbTone.Items.Add(new ComboItem("RoyalBlue", "战略深蓝"));
            SelectById(_cmbTone, _editing.Tone.ToString());
            Controls.Add(_cmbTone);
            y += 38;

            Controls.Add(new Label { Text = "国策锁定：", Location = new Point(18, y + 4), AutoSize = true, ForeColor = Hoi4Theme.TextSecondary });
            _cmbFocus = new ComboBox { Location = new Point(110, y), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            Hoi4Theme.StyleInputControl(_cmbFocus);
            _cmbFocus.Items.Add(new ComboItem("", "（默认始终解锁）"));
            foreach (var f in engine.State.Focuses)
                _cmbFocus.Items.Add(new ComboItem(f.Id, $"国策：{f.Title}"));
            SelectById(_cmbFocus, _editing.RequiredFocusId ?? "");
            Controls.Add(_cmbFocus);

            _cmbTiming = new ComboBox { Location = new Point(316, y), Width = 139, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            Hoi4Theme.StyleInputControl(_cmbTiming);
            _cmbTiming.Items.Add(new ComboItem("OnFocusStartedOrCompleted", "国策开始即开启"));
            _cmbTiming.Items.Add(new ComboItem("OnFocusCompleted", "国策完成后开启"));
            SelectById(_cmbTiming, _editing.FocusUnlockTiming.ToString());
            Controls.Add(_cmbTiming);
            y += 38;

            Controls.Add(new Label { Text = "分类说明：", Location = new Point(18, y), AutoSize = true, ForeColor = Hoi4Theme.TextSecondary });
            y += 22;
            _txtDesc = new TextBox
            {
                Text = _editing.Description,
                Location = new Point(18, y),
                Size = new Size(437, 110),
                Multiline = true,
                BorderStyle = BorderStyle.FixedSingle
            };
            Hoi4Theme.StyleInputControl(_txtDesc);
            Controls.Add(_txtDesc);
            y += 126;

            var btnCancel = new Button { Text = "取消", Location = new Point(268, y), Size = new Size(88, 32), DialogResult = DialogResult.Cancel };
            Hoi4Theme.StyleNativeButton(btnCancel);

            var btnOk = new Button { Text = isNew ? "创建分类" : "保存", Location = new Point(365, y), Size = new Size(90, 32) };
            Hoi4Theme.StyleNativeButton(btnOk, gold: true);
            btnOk.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(_txtName.Text))
                {
                    MessageBox.Show("请输入分类名称！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _editing.Name = _txtName.Text.Trim();
                if (Enum.TryParse<IconKind>((_cmbIcon.SelectedItem as ComboItem)?.Id, out var ik)) _editing.Icon = ik;
                if (Enum.TryParse<AccentTone>((_cmbTone.SelectedItem as ComboItem)?.Id, out var tn)) _editing.Tone = tn;
                string? fid = (_cmbFocus.SelectedItem as ComboItem)?.Id;
                _editing.RequiredFocusId = string.IsNullOrEmpty(fid) ? null : fid;
                if (Enum.TryParse<FocusUnlockTiming>((_cmbTiming.SelectedItem as ComboItem)?.Id, out var tm)) _editing.FocusUnlockTiming = tm;
                _editing.Description = _txtDesc.Text.Trim();
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.AddRange([btnCancel, btnOk]);
            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        private static void SelectById(ComboBox cb, string id)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                if (cb.Items[i] is ComboItem ci && ci.Id == id) { cb.SelectedIndex = i; return; }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }
    }
}
