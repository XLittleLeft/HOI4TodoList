using System.Drawing.Drawing2D;
using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI
{
    public sealed class TooltipLine
    {
        public string Text { get; init; } = string.Empty;
        public Color Color { get; init; } = Hoi4Theme.TextPrimary;
        public bool Bold { get; init; }
    }

    public sealed class TooltipSection
    {
        public string Header { get; init; } = string.Empty;
        public Color HeaderColor { get; init; } = Hoi4Theme.TextGold;
        public List<TooltipLine> Lines { get; init; } = [];
    }

    public sealed class Hoi4TooltipData
    {
        public string Title { get; init; } = string.Empty;
        public string? BadgeText { get; init; }
        public Color BadgeColor { get; init; } = Hoi4Theme.BrassBright;
        public IconKind Icon { get; init; } = IconKind.Scroll;

        public string? StatusBannerText { get; init; }
        public Color StatusBannerColor { get; init; } = Hoi4Theme.TextAmber;
        public double? ProgressRatio { get; init; }
        public Color ProgressStart { get; init; } = Hoi4Theme.MissionBarStart;
        public Color ProgressEnd { get; init; } = Hoi4Theme.MissionBarEnd;

        public string? ConditionsHeader { get; init; }
        public List<ConditionCheck> Conditions { get; init; } = [];

        public List<TooltipSection> Sections { get; init; } = [];
        public string? FlavorText { get; init; }
        public string? FooterHint { get; init; }
    }

    /// <summary>
    /// Authentic HOI4 borderless non-activating rich floating tooltip window with live countdown updates.
    /// </summary>
    public sealed class Hoi4TooltipForm : Form
    {
        private static Hoi4TooltipForm? _instance;
        private Func<Hoi4TooltipData?>? _provider;
        private Hoi4TooltipData? _currentData;
        private object? _ownerKey;
        private readonly System.Windows.Forms.Timer _refreshTimer;

        private const int MaxWidth = 400;
        private const int Pad = 12;

        private Hoi4TooltipForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Hoi4Theme.BgDeep;
            Opacity = 0.96;

            _refreshTimer = new System.Windows.Forms.Timer { Interval = 250 };
            _refreshTimer.Tick += (_, _) => RefreshLive();
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                // WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT
                cp.ExStyle |= 0x00000008 | 0x00000080 | 0x08000000 | 0x00000020;
                return cp;
            }
        }

        public static void ShowTooltip(object ownerKey, Func<Hoi4TooltipData?> provider, Point screenCursor)
        {
            _instance ??= new Hoi4TooltipForm();
            _instance._ownerKey = ownerKey;
            _instance._provider = provider;
            _instance.UpdateAndPosition(screenCursor);
            if (!_instance._refreshTimer.Enabled)
            {
                _instance._refreshTimer.Start();
            }
        }

        public static void UpdateCursor(object ownerKey, Point screenCursor)
        {
            if (_instance is null || !_instance.Visible || !Equals(_instance._ownerKey, ownerKey)) return;
            _instance.PositionNear(screenCursor);
        }

        public static void HideTooltip(object? ownerKey = null)
        {
            if (_instance is null) return;
            if (ownerKey is not null && !Equals(_instance._ownerKey, ownerKey)) return;
            _instance._refreshTimer.Stop();
            _instance._provider = null;
            _instance._currentData = null;
            _instance._ownerKey = null;
            if (_instance.Visible) _instance.Hide();
        }

        private void RefreshLive()
        {
            if (!Visible || _provider is null) return;
            UpdateAndPosition(Cursor.Position);
        }

        private void UpdateAndPosition(Point screenCursor)
        {
            _currentData = _provider?.Invoke();
            if (_currentData is null)
            {
                HideTooltip();
                return;
            }

            var size = MeasureTooltip(_currentData);
            if (Size != size)
            {
                Size = size;
            }
            PositionNear(screenCursor);
            if (!Visible)
            {
                Show();
            }
            Invalidate();
        }

        private void PositionNear(Point screenCursor)
        {
            var area = Screen.FromPoint(screenCursor).WorkingArea;
            int x = screenCursor.X + 18;
            int y = screenCursor.Y + 18;

            if (x + Width > area.Right - 8)
            {
                x = screenCursor.X - Width - 16;
            }
            if (y + Height > area.Bottom - 8)
            {
                y = area.Bottom - Height - 8;
            }
            x = Math.Max(area.Left + 8, x);
            y = Math.Max(area.Top + 8, y);

            if (Location.X != x || Location.Y != y)
            {
                Location = new Point(x, y);
            }
        }

        private Size MeasureTooltip(Hoi4TooltipData data)
        {
            int contentW = MaxWidth - Pad * 2;
            int y = Pad;

            // Header row (icon 26 + title + optional badge)
            int titleH = MeasureWrappedText(data.Title, Hoi4Theme.FontTitle, contentW - 34);
            y += Math.Max(26, titleH) + 8;

            // Status / Countdown bar
            if (!string.IsNullOrEmpty(data.StatusBannerText))
            {
                y += 22;
                if (data.ProgressRatio.HasValue) y += 12;
                y += 6;
            }

            // Conditions
            if (data.Conditions.Count > 0)
            {
                y += 20; // header
                foreach (var c in data.Conditions)
                {
                    int h = MeasureWrappedText(c.Text, Hoi4Theme.FontSmall, contentW - 22);
                    y += Math.Max(18, h) + 3;
                }
                y += 6;
            }

            // Sections
            foreach (var sec in data.Sections)
            {
                if (sec.Lines.Count == 0) continue;
                y += 20;
                foreach (var line in sec.Lines)
                {
                    var font = line.Bold ? Hoi4Theme.FontSmallBold : Hoi4Theme.FontSmall;
                    int h = MeasureWrappedText(line.Text, font, contentW - 8);
                    y += Math.Max(17, h) + 2;
                }
                y += 6;
            }

            // Flavor text
            if (!string.IsNullOrWhiteSpace(data.FlavorText))
            {
                y += 8;
                y += MeasureWrappedText(data.FlavorText, Hoi4Theme.FontFlavor, contentW) + 6;
            }

            // Footer hint
            if (!string.IsNullOrWhiteSpace(data.FooterHint))
            {
                y += 6 + MeasureWrappedText(data.FooterHint, Hoi4Theme.FontSmall, contentW);
            }

            y += Pad;
            return new Size(MaxWidth, Math.Clamp(y, 70, 760));
        }

        private static int MeasureWrappedText(string text, Font font, int maxW)
        {
            var sz = TextRenderer.MeasureText(text, font, new Size(Math.Max(60, maxW), 2000),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
            return sz.Height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_currentData is null) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = ClientRectangle;

            Hoi4Theme.DrawBevelPanel(g, rect,
                Color.FromArgb(24, 30, 35),
                Color.FromArgb(14, 18, 22),
                Hoi4Theme.BrassMid,
                goldTrim: true,
                drawRivets: true);

            int x = Pad;
            int y = Pad;
            int contentW = Width - Pad * 2;

            // Header icon + Title + Badge
            Hoi4Icons.DrawEmblemBadge(g, new Rectangle(x, y, 26, 26), _currentData.Icon, _currentData.BadgeColor, goldRim: true);

            int badgeW = 0;
            if (!string.IsNullOrEmpty(_currentData.BadgeText))
            {
                badgeW = TextRenderer.MeasureText(_currentData.BadgeText, Hoi4Theme.FontSmallBold).Width + 10;
                var badgeRect = new Rectangle(Width - Pad - badgeW, y + 3, badgeW, 19);
                using var bFill = new SolidBrush(Color.FromArgb(35, _currentData.BadgeColor));
                using var bPen = new Pen(_currentData.BadgeColor, 1f);
                g.FillRectangle(bFill, badgeRect);
                g.DrawRectangle(bPen, badgeRect);
                TextRenderer.DrawText(g, _currentData.BadgeText, Hoi4Theme.FontSmallBold, badgeRect, _currentData.BadgeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            int titleW = contentW - 34 - (badgeW > 0 ? badgeW + 6 : 0);
            int titleH = MeasureWrappedText(_currentData.Title, Hoi4Theme.FontTitle, titleW);
            TextRenderer.DrawText(g, _currentData.Title, Hoi4Theme.FontTitle,
                new Rectangle(x + 32, y + 2, titleW, Math.Max(24, titleH)),
                Hoi4Theme.TextGold,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);

            y += Math.Max(26, titleH) + 5;
            Hoi4Theme.DrawEtchedDivider(g, x, Width - Pad, y, gold: true);
            y += 6;

            // Status / Countdown
            if (!string.IsNullOrEmpty(_currentData.StatusBannerText))
            {
                TextRenderer.DrawText(g, _currentData.StatusBannerText, Hoi4Theme.FontSmallBold,
                    new Rectangle(x, y, contentW, 20),
                    _currentData.StatusBannerColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                y += 20;

                if (_currentData.ProgressRatio.HasValue)
                {
                    Hoi4Theme.DrawProgressBar(g, new Rectangle(x, y + 2, contentW, 9),
                        _currentData.ProgressRatio.Value, _currentData.ProgressStart, _currentData.ProgressEnd);
                    y += 14;
                }
                y += 4;
            }

            // Conditions block
            if (_currentData.Conditions.Count > 0)
            {
                TextRenderer.DrawText(g, _currentData.ConditionsHeader ?? "完成与解锁条件：", Hoi4Theme.FontSmallBold,
                    new Rectangle(x, y, contentW, 18), Hoi4Theme.TextGold, TextFormatFlags.NoPrefix);
                y += 19;

                foreach (var c in _currentData.Conditions)
                {
                    Hoi4Icons.DrawCheckOrCross(g, new Rectangle(x + 2, y + 2, 12, 12), c.IsMet);
                    int h = MeasureWrappedText(c.Text, Hoi4Theme.FontSmall, contentW - 22);
                    TextRenderer.DrawText(g, c.Text, Hoi4Theme.FontSmall,
                        new Rectangle(x + 20, y, contentW - 20, Math.Max(18, h)),
                        c.IsMet ? Hoi4Theme.TextGreen : Hoi4Theme.TextRed,
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                    y += Math.Max(18, h) + 3;
                }
                y += 5;
            }

            // Effect sections
            foreach (var sec in _currentData.Sections)
            {
                if (sec.Lines.Count == 0) continue;
                TextRenderer.DrawText(g, sec.Header, Hoi4Theme.FontSmallBold,
                    new Rectangle(x, y, contentW, 18), sec.HeaderColor, TextFormatFlags.NoPrefix);
                y += 19;

                foreach (var line in sec.Lines)
                {
                    var font = line.Bold ? Hoi4Theme.FontSmallBold : Hoi4Theme.FontSmall;
                    int h = MeasureWrappedText(line.Text, font, contentW - 8);
                    TextRenderer.DrawText(g, line.Text, font,
                        new Rectangle(x + 8, y, contentW - 8, Math.Max(17, h)),
                        line.Color,
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                    y += Math.Max(17, h) + 2;
                }
                y += 5;
            }

            // Flavor text
            if (!string.IsNullOrWhiteSpace(_currentData.FlavorText))
            {
                Hoi4Theme.DrawEtchedDivider(g, x, Width - Pad, y + 2, gold: false);
                y += 8;
                int fh = MeasureWrappedText(_currentData.FlavorText, Hoi4Theme.FontFlavor, contentW);
                TextRenderer.DrawText(g, _currentData.FlavorText, Hoi4Theme.FontFlavor,
                    new Rectangle(x, y, contentW, fh + 2),
                    Hoi4Theme.TextSecondary,
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                y += fh + 6;
            }

            if (!string.IsNullOrWhiteSpace(_currentData.FooterHint))
            {
                int hh = MeasureWrappedText(_currentData.FooterHint, Hoi4Theme.FontSmall, contentW);
                TextRenderer.DrawText(g, _currentData.FooterHint, Hoi4Theme.FontSmall,
                    new Rectangle(x, y + 2, contentW, hh + 2),
                    Hoi4Theme.TextMuted,
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
            }
        }
    }
}
