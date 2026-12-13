using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI.Dialogs
{
    public sealed class CustomNationDialog : Form
    {
        private readonly TextBox _txtName;
        private readonly TextBox _txtLeader;
        private readonly TextBox _txtIdeology;
        private readonly ComboBox _cmbFlag;
        private readonly Panel _pnlFlagPreview;
        private readonly TextBox _txtLore;

        private sealed record FlagOption(NationFlagStyle Style, string Label)
        {
            public override string ToString() => Label;
        }

        public AppState? CreatedNation { get; private set; }

        public CustomNationDialog()
        {
            Text = "建立新国家 / 自定义战略剧本";
            Size = new Size(510, 445);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Hoi4Theme.BgWindow;
            ForeColor = Hoi4Theme.TextPrimary;
            Font = Hoi4Theme.FontBody;
            HandleCreated += (_, _) => Hoi4Theme.ApplyDarkTitleBar(this);

            int y = 18;
            AddLabel("国家 / 指挥部名称：", 18, y + 4);
            _txtName = AddText("", 152, y, 320, "例如：护资备考兵团 / 期末周攻坚战区");
            y += 36;

            AddLabel("领导机构 / 头衔：", 18, y + 4);
            _txtLeader = AddText("最高战略指挥部", 152, y, 320, "");
            y += 36;

            AddLabel("指导学派 / 标签：", 18, y + 4);
            _txtIdeology = AddText("专项攻坚学派", 152, y, 320, "");
            y += 38;

            AddLabel("军旗徽章样式：", 18, y + 10);
            _cmbFlag = new ComboBox
            {
                Location = new Point(152, y + 6),
                Width = 224,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat
            };
            Hoi4Theme.StyleInputControl(_cmbFlag);
            foreach (NationFlagStyle st in Enum.GetValues<NationFlagStyle>())
                _cmbFlag.Items.Add(new FlagOption(st, Hoi4Icons.GetFlagStyleLabel(st)));
            _cmbFlag.SelectedIndex = 2; // NavyCompass default for custom nations

            _pnlFlagPreview = new Panel
            {
                Location = new Point(390, y - 4),
                Size = new Size(82, 50)
            };
            _pnlFlagPreview.Paint += (_, e) =>
            {
                var st = (_cmbFlag.SelectedItem as FlagOption)?.Style ?? NationFlagStyle.NavyCompass;
                Hoi4Icons.DrawNationFlag(e.Graphics, new Rectangle(0, 0, _pnlFlagPreview.Width, _pnlFlagPreview.Height), st);
            };
            _cmbFlag.SelectedIndexChanged += (_, _) => _pnlFlagPreview.Invalidate();
            Controls.AddRange([_cmbFlag, _pnlFlagPreview]);
            y += 56;

            AddLabel("剧本背景简介：", 18, y);
            y += 22;
            _txtLore = new TextBox
            {
                Location = new Point(18, y),
                Size = new Size(454, 108),
                Multiline = true,
                BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = "描述该国家的战略目标与待办主题（每个自定义国家均拥有独立的国策树、决议与存档文件）..."
            };
            Hoi4Theme.StyleInputControl(_txtLore);
            Controls.Add(_txtLore);
            y += 122;

            var btnCancel = new Button { Text = "取消", Location = new Point(282, y), Size = new Size(90, 34), DialogResult = DialogResult.Cancel };
            Hoi4Theme.StyleNativeButton(btnCancel);

            var btnCreate = new Button { Text = "宣告建国", Location = new Point(380, y), Size = new Size(92, 34) };
            Hoi4Theme.StyleNativeButton(btnCreate, gold: true);
            btnCreate.Click += (_, _) =>
            {
                string name = _txtName.Text.Trim();
                if (string.IsNullOrEmpty(name))
                {
                    Hoi4SoundService.Play(Hoi4Sfx.AlertWarning);
                    MessageBox.Show("请输入新国家名称！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var style = (_cmbFlag.SelectedItem as FlagOption)?.Style ?? NationFlagStyle.NavyCompass;
                CreatedNation = DefaultDataFactory.CreateCustomNation(
                    name, _txtLeader.Text.Trim(), _txtIdeology.Text.Trim(), _txtLore.Text.Trim(), style);
                StorageService.Save(CreatedNation);
                Hoi4SoundService.Play(Hoi4Sfx.FocusComplete);
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.AddRange([btnCancel, btnCreate]);
            AcceptButton = btnCreate;
            CancelButton = btnCancel;
        }

        private void AddLabel(string text, int x, int y) =>
            Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = Hoi4Theme.TextSecondary });

        private TextBox AddText(string val, int x, int y, int w, string placeholder)
        {
            var tb = new TextBox { Text = val, Location = new Point(x, y), Width = w, BorderStyle = BorderStyle.FixedSingle, PlaceholderText = placeholder };
            Hoi4Theme.StyleInputControl(tb);
            Controls.Add(tb);
            return tb;
        }
    }
}
