using System.Drawing.Drawing2D;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI.Dialogs
{
    /// <summary>
    /// Authentic Hearts of Iron IV strategic event/newspaper popup dialog.
    /// </summary>
    public sealed class Hoi4EventPopupDialog : Form
    {
        private readonly Hoi4EventNotification _event;

        public Hoi4EventPopupDialog(Hoi4EventNotification ev)
        {
            _event = ev;
            Text = ev.BannerTag;
            Size = new Size(490, 390);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            DoubleBuffered = true;
            BackColor = Hoi4Theme.BgDeep;
            ShowInTaskbar = false;

            var btnConfirm = new Button
            {
                Text = ev.ButtonText,
                Size = new Size(390, 38),
                Location = new Point(50, Height - 58),
                DialogResult = DialogResult.OK
            };
            Hoi4Theme.StyleNativeButton(btnConfirm, gold: !ev.IsWarning, danger: ev.IsWarning);
            btnConfirm.Font = Hoi4Theme.FontTitle;
            Controls.Add(btnConfirm);

            AcceptButton = btnConfirm;
            CancelButton = btnConfirm;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Main brass-trimmed steel dialog shell
            Hoi4Theme.DrawBevelPanel(g, ClientRectangle,
                Color.FromArgb(34, 41, 47),
                Color.FromArgb(18, 23, 27),
                _event.IsWarning ? Hoi4Theme.TextRed : Hoi4Theme.BrassBright,
                goldTrim: !_event.IsWarning,
                drawRivets: true);

            // Top newspaper banner
            var bannerRect = new Rectangle(12, 12, Width - 24, 62);
            Hoi4Theme.DrawBevelPanel(g, bannerRect,
                _event.IsWarning ? Color.FromArgb(92, 34, 34) : Color.FromArgb(78, 64, 32),
                _event.IsWarning ? Color.FromArgb(52, 20, 22) : Color.FromArgb(44, 36, 18),
                _event.IsWarning ? Hoi4Theme.TextRed : Hoi4Theme.BrassBright,
                goldTrim: !_event.IsWarning);

            Hoi4Icons.DrawEmblemBadge(g, new Rectangle(24, 21, 44, 44), _event.Icon,
                _event.IsWarning ? Hoi4Theme.TextRed : Hoi4Theme.BrassBright, goldRim: !_event.IsWarning);

            TextRenderer.DrawText(g, _event.BannerTag.ToUpperInvariant(), Hoi4Theme.FontSmallBold,
                new Rectangle(78, 18, Width - 102, 18),
                _event.IsWarning ? Hoi4Theme.TextAmber : Hoi4Theme.BrassBright,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, _event.Title, Hoi4Theme.FontTitleLarge,
                new Rectangle(78, 37, Width - 102, 30),
                Hoi4Theme.TextPrimary,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // Aged dark-parchment body card
            var bodyRect = new Rectangle(18, 86, Width - 36, 114);
            Hoi4Theme.DrawBevelPanel(g, bodyRect,
                Color.FromArgb(30, 34, 36),
                Color.FromArgb(22, 25, 28),
                Hoi4Theme.BorderSteel);

            TextRenderer.DrawText(g, _event.Body, Hoi4Theme.FontBody,
                Rectangle.Inflate(bodyRect, -12, -10),
                Hoi4Theme.TextPrimary,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);

            // Effect summary box
            var effRect = new Rectangle(18, 210, Width - 36, 108);
            Hoi4Theme.DrawBevelPanel(g, effRect,
                Color.FromArgb(20, 25, 29),
                Color.FromArgb(14, 18, 22),
                Hoi4Theme.BrassDark);

            TextRenderer.DrawText(g, _event.IsWarning ? "事件后果：" : "战略效果：", Hoi4Theme.FontSmallBold,
                new Rectangle(effRect.X + 12, effRect.Y + 8, effRect.Width - 24, 18),
                _event.IsWarning ? Hoi4Theme.TextRed : Hoi4Theme.TextGold, TextFormatFlags.NoPrefix);

            int ey = effRect.Y + 30;
            foreach (var line in _event.EffectLines.Take(4))
            {
                TextRenderer.DrawText(g, "• " + line, Hoi4Theme.FontSmall,
                    new Rectangle(effRect.X + 14, ey, effRect.Width - 28, 19),
                    _event.IsWarning ? Hoi4Theme.TextRed : Hoi4Theme.TextGreen,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                ey += 19;
            }
        }
    }
}
