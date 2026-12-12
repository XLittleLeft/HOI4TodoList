using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using HOI4TodoList.Models;

namespace HOI4TodoList.UI
{
    public static class Hoi4Theme
    {
        // Core Clausewitz Dark Steel & Brass Palette
        public static readonly Color BgDeep = Color.FromArgb(18, 23, 27);
        public static readonly Color BgWindow = Color.FromArgb(24, 31, 36);
        public static readonly Color BgPanel = Color.FromArgb(30, 38, 44);
        public static readonly Color BgPanelAlt = Color.FromArgb(23, 29, 34);
        public static readonly Color BgItemTop = Color.FromArgb(42, 53, 60);
        public static readonly Color BgItemBottom = Color.FromArgb(29, 37, 43);
        public static readonly Color BgItemHoverTop = Color.FromArgb(54, 68, 77);
        public static readonly Color BgItemHoverBottom = Color.FromArgb(38, 48, 55);
        public static readonly Color BgItemLocked = Color.FromArgb(26, 31, 35);
        public static readonly Color BgInput = Color.FromArgb(17, 22, 26);

        // Metallic Borders & Brass Accents
        public static readonly Color BorderDark = Color.FromArgb(10, 13, 16);
        public static readonly Color BorderSteel = Color.FromArgb(74, 91, 102);
        public static readonly Color BorderSteelLight = Color.FromArgb(115, 138, 152);
        public static readonly Color BrassDark = Color.FromArgb(118, 95, 48);
        public static readonly Color BrassMid = Color.FromArgb(176, 145, 76);
        public static readonly Color BrassBright = Color.FromArgb(232, 198, 112);

        // Semantic HOI4 Text & Status Colors
        public static readonly Color TextPrimary = Color.FromArgb(233, 229, 214);
        public static readonly Color TextSecondary = Color.FromArgb(169, 179, 184);
        public static readonly Color TextMuted = Color.FromArgb(116, 128, 135);
        public static readonly Color TextGold = Color.FromArgb(244, 206, 106);
        public static readonly Color TextGreen = Color.FromArgb(102, 218, 108);
        public static readonly Color TextRed = Color.FromArgb(235, 88, 77);
        public static readonly Color TextAmber = Color.FromArgb(245, 173, 66);
        public static readonly Color TextCyan = Color.FromArgb(110, 196, 245);

        // Progress Bar Fills
        public static readonly Color MissionBarStart = Color.FromArgb(204, 72, 46);
        public static readonly Color MissionBarEnd = Color.FromArgb(232, 140, 48);
        public static readonly Color ActiveBarStart = Color.FromArgb(42, 148, 96);
        public static readonly Color ActiveBarEnd = Color.FromArgb(88, 202, 132);
        public static readonly Color FocusBarStart = Color.FromArgb(176, 136, 44);
        public static readonly Color FocusBarEnd = Color.FromArgb(238, 198, 96);

        // Fonts (Windows Chinese crisp rendering)
        public static readonly Font FontTitleLarge = new("Microsoft YaHei UI", 13.5f, FontStyle.Bold);
        public static readonly Font FontTitle = new("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
        public static readonly Font FontSection = new("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        public static readonly Font FontBody = new("Microsoft YaHei UI", 9.0f, FontStyle.Regular);
        public static readonly Font FontBodyBold = new("Microsoft YaHei UI", 9.0f, FontStyle.Bold);
        public static readonly Font FontSmall = new("Microsoft YaHei UI", 8.2f, FontStyle.Regular);
        public static readonly Font FontSmallBold = new("Microsoft YaHei UI", 8.2f, FontStyle.Bold);
        public static readonly Font FontFlavor = new("Microsoft YaHei UI", 8.5f, FontStyle.Italic);
        public static readonly Font FontMono = new("Consolas", 9.0f, FontStyle.Bold);

        public static (Color Top, Color Bottom, Color Accent) GetToneColors(AccentTone tone) => tone switch
        {
            AccentTone.Gold => (Color.FromArgb(72, 60, 34), Color.FromArgb(46, 39, 23), BrassBright),
            AccentTone.Crimson => (Color.FromArgb(74, 34, 34), Color.FromArgb(48, 22, 24), Color.FromArgb(228, 92, 78)),
            AccentTone.Emerald => (Color.FromArgb(34, 66, 52), Color.FromArgb(22, 44, 35), TextGreen),
            AccentTone.RoyalBlue => (Color.FromArgb(35, 56, 78), Color.FromArgb(23, 37, 52), TextCyan),
            _ => (Color.FromArgb(48, 60, 68), Color.FromArgb(32, 41, 47), BorderSteelLight)
        };

        public static void DrawBevelPanel(Graphics g, Rectangle rect, Color fillTop, Color fillBottom, Color borderOuter, bool goldTrim = false, bool drawRivets = false)
        {
            if (rect.Width <= 2 || rect.Height <= 2) return;

            using (var brush = new LinearGradientBrush(rect, fillTop, fillBottom, LinearGradientMode.Vertical))
            {
                g.FillRectangle(brush, rect);
            }

            // Outer dark frame
            using (var pDark = new Pen(BorderDark, 1f))
            {
                g.DrawRectangle(pDark, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            }

            // Inner metallic highlight
            var inner = Rectangle.Inflate(rect, -1, -1);
            if (inner.Width > 2 && inner.Height > 2)
            {
                using var pBorder = new Pen(goldTrim ? BrassMid : borderOuter, 1f);
                g.DrawRectangle(pBorder, inner.X, inner.Y, inner.Width - 1, inner.Height - 1);

                // Subtle top specular highlight
                using var pSpec = new Pen(Color.FromArgb(goldTrim ? 95 : 50, goldTrim ? BrassBright : Color.White), 1f);
                g.DrawLine(pSpec, inner.Left + 1, inner.Top + 1, inner.Right - 2, inner.Top + 1);
            }

            if (drawRivets && rect.Width > 24 && rect.Height > 20)
            {
                DrawRivet(g, rect.Left + 5, rect.Top + 5, goldTrim);
                DrawRivet(g, rect.Right - 7, rect.Top + 5, goldTrim);
                DrawRivet(g, rect.Left + 5, rect.Bottom - 7, goldTrim);
                DrawRivet(g, rect.Right - 7, rect.Bottom - 7, goldTrim);
            }
        }

        public static void DrawRivet(Graphics g, int x, int y, bool gold = false)
        {
            using var dark = new SolidBrush(BorderDark);
            using var light = new SolidBrush(gold ? BrassBright : BorderSteelLight);
            g.FillEllipse(dark, x, y, 4, 4);
            g.FillEllipse(light, x, y, 2.5f, 2.5f);
        }

        public static void DrawEtchedDivider(Graphics g, int x1, int x2, int y, bool gold = true)
        {
            if (x2 <= x1) return;
            using var brush = new LinearGradientBrush(
                new Point(x1, y),
                new Point(x2, y),
                Color.FromArgb(20, gold ? BrassMid : BorderSteel),
                Color.FromArgb(20, gold ? BrassMid : BorderSteel));
            var blend = new ColorBlend
            {
                Positions = [0f, 0.25f, 0.5f, 0.75f, 1f],
                Colors =
                [
                    Color.FromArgb(0, gold ? BrassMid : BorderSteel),
                    Color.FromArgb(140, gold ? BrassMid : BorderSteel),
                    Color.FromArgb(220, gold ? BrassBright : BorderSteelLight),
                    Color.FromArgb(140, gold ? BrassMid : BorderSteel),
                    Color.FromArgb(0, gold ? BrassMid : BorderSteel)
                ]
            };
            brush.InterpolationColors = blend;
            using var pen = new Pen(brush, 1f);
            g.DrawLine(pen, x1, y, x2, y);
        }

        public static void DrawProgressBar(Graphics g, Rectangle rect, double ratio, Color startColor, Color endColor, string? overlayText = null)
        {
            if (rect.Width <= 4 || rect.Height <= 4) return;
            ratio = Math.Clamp(ratio, 0.0, 1.0);

            using (var bg = new SolidBrush(Color.FromArgb(14, 18, 22)))
                g.FillRectangle(bg, rect);

            int fillW = (int)Math.Round((rect.Width - 2) * ratio);
            if (fillW > 0)
            {
                var fillRect = new Rectangle(rect.X + 1, rect.Y + 1, fillW, rect.Height - 2);
                using var fg = new LinearGradientBrush(fillRect, startColor, endColor, LinearGradientMode.Horizontal);
                g.FillRectangle(fg, fillRect);

                // Top gloss line
                using var gloss = new Pen(Color.FromArgb(75, Color.White), 1f);
                g.DrawLine(gloss, fillRect.Left, fillRect.Top, fillRect.Right - 1, fillRect.Top);
            }

            using (var border = new Pen(Color.FromArgb(80, 96, 108), 1f))
                g.DrawRectangle(border, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);

            if (!string.IsNullOrEmpty(overlayText))
            {
                TextRenderer.DrawText(g, overlayText, FontSmallBold, rect, TextPrimary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        public static void DrawActionButton(Graphics g, Rectangle rect, string text, bool enabled, bool hovered, bool highlightGold = false, bool highlightGreen = false, bool highlightDanger = false)
        {
            Color top, bottom, border, textColor;
            if (!enabled)
            {
                top = Color.FromArgb(32, 37, 41);
                bottom = Color.FromArgb(24, 28, 32);
                border = Color.FromArgb(52, 60, 66);
                textColor = TextMuted;
            }
            else if (highlightDanger)
            {
                top = hovered ? Color.FromArgb(148, 52, 46) : Color.FromArgb(116, 42, 38);
                bottom = hovered ? Color.FromArgb(105, 34, 30) : Color.FromArgb(78, 26, 24);
                border = hovered ? Color.FromArgb(240, 124, 114) : Color.FromArgb(182, 76, 68);
                textColor = TextPrimary;
            }
            else if (highlightGreen)
            {
                top = hovered ? Color.FromArgb(56, 134, 78) : Color.FromArgb(44, 106, 62);
                bottom = hovered ? Color.FromArgb(36, 94, 52) : Color.FromArgb(29, 72, 42);
                border = hovered ? TextGreen : Color.FromArgb(84, 166, 102);
                textColor = Color.FromArgb(236, 250, 236);
            }
            else if (highlightGold)
            {
                top = hovered ? Color.FromArgb(128, 104, 48) : Color.FromArgb(98, 80, 38);
                bottom = hovered ? Color.FromArgb(88, 70, 30) : Color.FromArgb(64, 52, 24);
                border = hovered ? BrassBright : BrassMid;
                textColor = Color.FromArgb(255, 244, 210);
            }
            else
            {
                top = hovered ? Color.FromArgb(66, 82, 92) : Color.FromArgb(50, 62, 70);
                bottom = hovered ? Color.FromArgb(46, 58, 66) : Color.FromArgb(34, 43, 49);
                border = hovered ? BrassMid : BorderSteel;
                textColor = TextPrimary;
            }

            DrawBevelPanel(g, rect, top, bottom, border, goldTrim: highlightGold && enabled);

            TextRenderer.DrawText(g, text, FontSmallBold, rect, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        public static void StyleNativeButton(Button btn, bool gold = false, bool green = false, bool danger = false)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.Cursor = Cursors.Hand;
            btn.Font = FontSmallBold;
            btn.ForeColor = TextPrimary;
            btn.FlatAppearance.BorderSize = 1;

            if (danger)
            {
                btn.BackColor = Color.FromArgb(105, 38, 34);
                btn.FlatAppearance.BorderColor = Color.FromArgb(190, 82, 74);
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(138, 48, 42);
            }
            else if (green)
            {
                btn.BackColor = Color.FromArgb(40, 96, 58);
                btn.FlatAppearance.BorderColor = Color.FromArgb(92, 184, 110);
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(52, 124, 74);
            }
            else if (gold)
            {
                btn.BackColor = Color.FromArgb(92, 74, 34);
                btn.FlatAppearance.BorderColor = BrassMid;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(124, 100, 46);
                btn.ForeColor = TextGold;
            }
            else
            {
                btn.BackColor = Color.FromArgb(44, 56, 64);
                btn.FlatAppearance.BorderColor = BorderSteel;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(58, 74, 84);
            }
        }

        public static void StyleInputControl(Control ctrl)
        {
            ctrl.BackColor = BgInput;
            ctrl.ForeColor = TextPrimary;
            ctrl.Font = FontBody;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void ApplyDarkTitleBar(Form form)
        {
            if (!form.IsHandleCreated) return;
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int));
                // Caption color (Windows 11 DWMWA_CAPTION_COLOR = 35, COLORREF = 0x00BBGGRR)
                int captionColor = (BgDeep.B << 16) | (BgDeep.G << 8) | BgDeep.R;
                DwmSetWindowAttribute(form.Handle, 35, ref captionColor, sizeof(int));
                int borderColor = (BrassDark.B << 16) | (BrassDark.G << 8) | BrassDark.R;
                DwmSetWindowAttribute(form.Handle, 34, ref borderColor, sizeof(int));
            }
            catch
            {
                // Safe fallback on older OS builds
            }
        }
    }
}
