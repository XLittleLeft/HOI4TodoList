using System.Drawing.Drawing2D;
using HOI4TodoList.Models;

namespace HOI4TodoList.UI
{
    /// <summary>
    /// Crisp procedural GDI+ vector emblem renderer matching HOI4 military & productivity iconography.
    /// </summary>
    public static class Hoi4Icons
    {
        public static void DrawEmblemBadge(Graphics g, Rectangle rect, IconKind icon, Color accent, bool locked = false, bool goldRim = false)
        {
            var oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var bgTop = locked ? Color.FromArgb(30, 35, 39) : Color.FromArgb(46, 57, 65);
            var bgBottom = locked ? Color.FromArgb(18, 21, 24) : Color.FromArgb(22, 29, 34);
            var rimColor = locked ? Color.FromArgb(62, 70, 76) : (goldRim ? Hoi4Theme.BrassBright : accent);

            using (var bg = new LinearGradientBrush(rect, bgTop, bgBottom, LinearGradientMode.Vertical))
                g.FillEllipse(bg, rect);

            using (var rim = new Pen(rimColor, goldRim ? 2.0f : 1.5f))
                g.DrawEllipse(rim, rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);

            var inner = Rectangle.Inflate(rect, -6, -6);
            DrawIcon(g, inner, icon, locked ? Hoi4Theme.TextMuted : accent);

            g.SmoothingMode = oldMode;
        }

        public static void DrawIcon(Graphics g, Rectangle rect, IconKind icon, Color color)
        {
            var oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float x = rect.X;
            float y = rect.Y;
            float w = Math.Max(8, rect.Width);
            float h = Math.Max(8, rect.Height);
            float cx = x + w / 2f;
            float cy = y + h / 2f;
            float stroke = Math.Max(1.4f, w / 11f);

            using var pen = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            using var brush = new SolidBrush(color);
            using var softBrush = new SolidBrush(Color.FromArgb(75, color));

            switch (icon)
            {
                case IconKind.Book:
                    // Open book
                    g.FillPolygon(softBrush,
                    [
                        new PointF(x + w * 0.1f, y + h * 0.2f),
                        new PointF(cx, y + h * 0.3f),
                        new PointF(x + w * 0.9f, y + h * 0.2f),
                        new PointF(x + w * 0.9f, y + h * 0.8f),
                        new PointF(cx, y + h * 0.88f),
                        new PointF(x + w * 0.1f, y + h * 0.8f)
                    ]);
                    g.DrawLines(pen,
                    [
                        new PointF(x + w * 0.1f, y + h * 0.22f),
                        new PointF(cx, y + h * 0.32f),
                        new PointF(x + w * 0.9f, y + h * 0.22f),
                        new PointF(x + w * 0.9f, y + h * 0.78f),
                        new PointF(cx, y + h * 0.88f),
                        new PointF(x + w * 0.1f, y + h * 0.78f),
                        new PointF(x + w * 0.1f, y + h * 0.22f)
                    ]);
                    g.DrawLine(pen, cx, y + h * 0.32f, cx, y + h * 0.88f);
                    break;

                case IconKind.Clock:
                    g.FillEllipse(softBrush, x + w * 0.12f, y + h * 0.12f, w * 0.76f, h * 0.76f);
                    g.DrawEllipse(pen, x + w * 0.12f, y + h * 0.12f, w * 0.76f, h * 0.76f);
                    g.DrawLine(pen, cx, cy, cx, y + h * 0.26f);
                    g.DrawLine(pen, cx, cy, x + w * 0.72f, cy + h * 0.1f);
                    break;

                case IconKind.Hourglass:
                    g.DrawLine(pen, x + w * 0.2f, y + h * 0.14f, x + w * 0.8f, y + h * 0.14f);
                    g.DrawLine(pen, x + w * 0.2f, y + h * 0.86f, x + w * 0.8f, y + h * 0.86f);
                    var topTri = new[] { new PointF(x + w * 0.24f, y + h * 0.16f), new PointF(x + w * 0.76f, y + h * 0.16f), new PointF(cx, cy) };
                    var botTri = new[] { new PointF(cx, cy), new PointF(x + w * 0.76f, y + h * 0.84f), new PointF(x + w * 0.24f, y + h * 0.84f) };
                    g.FillPolygon(softBrush, botTri);
                    g.DrawPolygon(pen, topTri);
                    g.DrawPolygon(pen, botTri);
                    break;

                case IconKind.Gear:
                    float rOut = w * 0.42f;
                    float rIn = w * 0.28f;
                    for (int i = 0; i < 8; i++)
                    {
                        double ang = i * Math.PI / 4.0;
                        float x1 = cx + (float)(Math.Cos(ang) * rIn);
                        float y1 = cy + (float)(Math.Sin(ang) * rIn);
                        float x2 = cx + (float)(Math.Cos(ang) * rOut);
                        float y2 = cy + (float)(Math.Sin(ang) * rOut);
                        g.DrawLine(pen, x1, y1, x2, y2);
                    }
                    g.FillEllipse(softBrush, cx - rIn, cy - rIn, rIn * 2, rIn * 2);
                    g.DrawEllipse(pen, cx - rIn, cy - rIn, rIn * 2, rIn * 2);
                    g.FillEllipse(brush, cx - w * 0.08f, cy - h * 0.08f, w * 0.16f, h * 0.16f);
                    break;

                case IconKind.Star:
                    var starPts = CreateStarPoints(cx, cy, w * 0.44f, w * 0.20f, 5);
                    g.FillPolygon(softBrush, starPts);
                    g.DrawPolygon(pen, starPts);
                    break;

                case IconKind.Shield:
                    var shield = new[]
                    {
                        new PointF(cx, y + h * 0.1f),
                        new PointF(x + w * 0.86f, y + h * 0.24f),
                        new PointF(x + w * 0.80f, y + h * 0.62f),
                        new PointF(cx, y + h * 0.9f),
                        new PointF(x + w * 0.20f, y + h * 0.62f),
                        new PointF(x + w * 0.14f, y + h * 0.24f)
                    };
                    g.FillPolygon(softBrush, shield);
                    g.DrawPolygon(pen, shield);
                    g.DrawLine(pen, cx, y + h * 0.24f, cx, y + h * 0.76f);
                    break;

                case IconKind.Sword:
                    g.DrawLine(pen, x + w * 0.2f, y + h * 0.8f, x + w * 0.82f, y + h * 0.18f);
                    g.DrawLine(pen, x + w * 0.24f, y + h * 0.58f, x + w * 0.42f, y + h * 0.76f);
                    g.DrawLine(pen, x + w * 0.14f, y + h * 0.86f, x + w * 0.26f, y + h * 0.74f);
                    break;

                case IconKind.Flag:
                    g.DrawLine(pen, x + w * 0.24f, y + h * 0.12f, x + w * 0.24f, y + h * 0.88f);
                    var flag = new[]
                    {
                        new PointF(x + w * 0.24f, y + h * 0.16f),
                        new PointF(x + w * 0.86f, y + h * 0.28f),
                        new PointF(x + w * 0.74f, y + h * 0.42f),
                        new PointF(x + w * 0.86f, y + h * 0.56f),
                        new PointF(x + w * 0.24f, y + h * 0.56f)
                    };
                    g.FillPolygon(softBrush, flag);
                    g.DrawPolygon(pen, flag);
                    break;

                case IconKind.Scroll:
                    g.FillRectangle(softBrush, x + w * 0.22f, y + h * 0.16f, w * 0.56f, h * 0.68f);
                    g.DrawRectangle(pen, x + w * 0.22f, y + h * 0.16f, w * 0.56f, h * 0.68f);
                    g.DrawLine(pen, x + w * 0.34f, y + h * 0.36f, x + w * 0.66f, y + h * 0.36f);
                    g.DrawLine(pen, x + w * 0.34f, y + h * 0.52f, x + w * 0.66f, y + h * 0.52f);
                    g.DrawLine(pen, x + w * 0.34f, y + h * 0.68f, x + w * 0.56f, y + h * 0.68f);
                    break;

                case IconKind.Flame:
                    var flame = new[]
                    {
                        new PointF(cx, y + h * 0.1f),
                        new PointF(x + w * 0.78f, y + h * 0.52f),
                        new PointF(x + w * 0.68f, y + h * 0.84f),
                        new PointF(cx, y + h * 0.9f),
                        new PointF(x + w * 0.32f, y + h * 0.84f),
                        new PointF(x + w * 0.22f, y + h * 0.52f)
                    };
                    g.FillPolygon(softBrush, flame);
                    g.DrawPolygon(pen, flame);
                    break;

                case IconKind.Factory:
                    var fac = new[]
                    {
                        new PointF(x + w * 0.14f, y + h * 0.84f),
                        new PointF(x + w * 0.14f, y + h * 0.44f),
                        new PointF(x + w * 0.40f, y + h * 0.58f),
                        new PointF(x + w * 0.40f, y + h * 0.42f),
                        new PointF(x + w * 0.68f, y + h * 0.56f),
                        new PointF(x + w * 0.68f, y + h * 0.18f),
                        new PointF(x + w * 0.84f, y + h * 0.18f),
                        new PointF(x + w * 0.84f, y + h * 0.84f)
                    };
                    g.FillPolygon(softBrush, fac);
                    g.DrawPolygon(pen, fac);
                    break;

                case IconKind.Calendar:
                    g.FillRectangle(softBrush, x + w * 0.14f, y + h * 0.24f, w * 0.72f, h * 0.62f);
                    g.DrawRectangle(pen, x + w * 0.14f, y + h * 0.24f, w * 0.72f, h * 0.62f);
                    g.DrawLine(pen, x + w * 0.14f, y + h * 0.42f, x + w * 0.86f, y + h * 0.42f);
                    g.DrawLine(pen, x + w * 0.34f, y + h * 0.14f, x + w * 0.34f, y + h * 0.30f);
                    g.DrawLine(pen, x + w * 0.66f, y + h * 0.14f, x + w * 0.66f, y + h * 0.30f);
                    break;

                case IconKind.Target:
                    g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                    g.DrawEllipse(pen, x + w * 0.30f, y + h * 0.30f, w * 0.40f, h * 0.40f);
                    g.FillEllipse(brush, cx - w * 0.09f, cy - h * 0.09f, w * 0.18f, h * 0.18f);
                    break;

                case IconKind.Lightning:
                    var bolt = new[]
                    {
                        new PointF(x + w * 0.58f, y + h * 0.1f),
                        new PointF(x + w * 0.22f, y + h * 0.54f),
                        new PointF(x + w * 0.50f, y + h * 0.54f),
                        new PointF(x + w * 0.40f, y + h * 0.90f),
                        new PointF(x + w * 0.78f, y + h * 0.44f),
                        new PointF(x + w * 0.50f, y + h * 0.44f)
                    };
                    g.FillPolygon(softBrush, bolt);
                    g.DrawPolygon(pen, bolt);
                    break;

                case IconKind.Medal:
                    g.DrawLine(pen, x + w * 0.30f, y + h * 0.14f, cx, y + h * 0.44f);
                    g.DrawLine(pen, x + w * 0.70f, y + h * 0.14f, cx, y + h * 0.44f);
                    g.FillEllipse(softBrush, cx - w * 0.25f, y + h * 0.40f, w * 0.50f, h * 0.50f);
                    g.DrawEllipse(pen, cx - w * 0.25f, y + h * 0.40f, w * 0.50f, h * 0.50f);
                    break;

                case IconKind.Bulb:
                    g.FillEllipse(softBrush, cx - w * 0.26f, y + h * 0.14f, w * 0.52f, h * 0.52f);
                    g.DrawEllipse(pen, cx - w * 0.26f, y + h * 0.14f, w * 0.52f, h * 0.52f);
                    g.DrawLine(pen, cx - w * 0.14f, y + h * 0.74f, cx + w * 0.14f, y + h * 0.74f);
                    g.DrawLine(pen, cx - w * 0.10f, y + h * 0.86f, cx + w * 0.10f, y + h * 0.86f);
                    break;

                case IconKind.Compass:
                    g.DrawEllipse(pen, x + w * 0.12f, y + h * 0.12f, w * 0.76f, h * 0.76f);
                    var needle = new[]
                    {
                        new PointF(x + w * 0.66f, y + h * 0.34f),
                        new PointF(cx + w * 0.08f, cy + h * 0.08f),
                        new PointF(x + w * 0.34f, y + h * 0.66f),
                        new PointF(cx - w * 0.08f, cy - h * 0.08f)
                    };
                    g.FillPolygon(softBrush, needle);
                    g.DrawPolygon(pen, needle);
                    break;

                default: // CheckList
                    g.DrawLine(pen, x + w * 0.16f, y + h * 0.30f, x + w * 0.28f, y + h * 0.42f);
                    g.DrawLine(pen, x + w * 0.28f, y + h * 0.42f, x + w * 0.44f, y + h * 0.22f);
                    g.DrawLine(pen, x + w * 0.52f, y + h * 0.32f, x + w * 0.86f, y + h * 0.32f);
                    g.DrawLine(pen, x + w * 0.18f, y + h * 0.68f, x + w * 0.86f, y + h * 0.68f);
                    break;
            }

            g.SmoothingMode = oldMode;
        }

        public static void DrawCheckOrCross(Graphics g, Rectangle rect, bool isMet)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(isMet ? Hoi4Theme.TextGreen : Hoi4Theme.TextRed, 2.0f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            if (isMet)
            {
                g.DrawLine(pen, rect.Left + 2, rect.Top + rect.Height * 0.55f, rect.Left + rect.Width * 0.42f, rect.Bottom - 2);
                g.DrawLine(pen, rect.Left + rect.Width * 0.42f, rect.Bottom - 2, rect.Right - 2, rect.Top + 2);
            }
            else
            {
                g.DrawLine(pen, rect.Left + 2, rect.Top + 2, rect.Right - 2, rect.Bottom - 2);
                g.DrawLine(pen, rect.Right - 2, rect.Top + 2, rect.Left + 2, rect.Bottom - 2);
            }
            g.SmoothingMode = old;
        }

        private static PointF[] CreateStarPoints(float cx, float cy, float outerR, float innerR, int points)
        {
            var pts = new PointF[points * 2];
            double angle = -Math.PI / 2.0;
            double step = Math.PI / points;
            for (int i = 0; i < pts.Length; i++)
            {
                float r = (i % 2 == 0) ? outerR : innerR;
                pts[i] = new PointF(cx + (float)(Math.Cos(angle) * r), cy + (float)(Math.Sin(angle) * r));
                angle += step;
            }
            return pts;
        }

        public static void DrawNationFlag(Graphics g, Rectangle rect, NationFlagStyle style)
        {
            if (rect.Width < 12 || rect.Height < 10) return;
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            switch (style)
            {
                case NationFlagStyle.MedicalGold:
                    // Deep medical teal-navy field + brass frame + white/emerald medical cross & gold star
                    Hoi4Theme.DrawBevelPanel(g, rect,
                        Color.FromArgb(20, 68, 82),
                        Color.FromArgb(13, 42, 54),
                        Hoi4Theme.BrassBright, goldTrim: true);

                    // Horizontal gold-trimmed emerald ribbon
                    int bandH = Math.Max(6, rect.Height / 3);
                    int bandY = rect.Y + (rect.Height - bandH) / 2;
                    using (var band = new SolidBrush(Color.FromArgb(28, 98, 84)))
                        g.FillRectangle(band, rect.X + 2, bandY, rect.Width - 4, bandH);
                    using (var gp = new Pen(Color.FromArgb(140, Hoi4Theme.BrassBright), 1f))
                    {
                        g.DrawLine(gp, rect.X + 2, bandY, rect.Right - 3, bandY);
                        g.DrawLine(gp, rect.X + 2, bandY + bandH, rect.Right - 3, bandY + bandH);
                    }

                    // Center White & Gold Medical Cross emblem
                    float cx = rect.X + rect.Width / 2f;
                    float cy = rect.Y + rect.Height / 2f;
                    float r = Math.Min(rect.Width, rect.Height) * 0.36f;
                    using (var medBg = new SolidBrush(Color.FromArgb(22, 34, 42)))
                        g.FillEllipse(medBg, cx - r, cy - r, r * 2, r * 2);
                    using (var medRim = new Pen(Hoi4Theme.BrassBright, 1.6f))
                        g.DrawEllipse(medRim, cx - r, cy - r, r * 2, r * 2);

                    float armLong = r * 1.18f;
                    float armShort = Math.Max(3f, r * 0.44f);
                    using (var crossBrush = new SolidBrush(Color.FromArgb(236, 246, 242)))
                    {
                        g.FillRectangle(crossBrush, cx - armLong / 2f, cy - armShort / 2f, armLong, armShort);
                        g.FillRectangle(crossBrush, cx - armShort / 2f, cy - armLong / 2f, armShort, armLong);
                    }
                    break;

                case NationFlagStyle.NavyCompass:
                    Hoi4Theme.DrawBevelPanel(g, rect,
                        Color.FromArgb(26, 48, 82),
                        Color.FromArgb(16, 30, 54),
                        Hoi4Theme.BrassMid, goldTrim: true);
                    using (var crossP = new Pen(Color.FromArgb(90, Hoi4Theme.TextCyan), 2f))
                    {
                        g.DrawLine(crossP, rect.Left + 3, rect.Y + rect.Height / 2, rect.Right - 4, rect.Y + rect.Height / 2);
                        g.DrawLine(crossP, rect.X + rect.Width / 2, rect.Top + 3, rect.X + rect.Width / 2, rect.Bottom - 4);
                    }
                    int cs = Math.Min(rect.Width, rect.Height) - 14;
                    DrawIcon(g, new Rectangle(rect.X + (rect.Width - cs) / 2, rect.Y + (rect.Height - cs) / 2, cs, cs),
                        IconKind.Compass, Hoi4Theme.BrassBright);
                    break;

                case NationFlagStyle.EmeraldShield:
                    Hoi4Theme.DrawBevelPanel(g, rect,
                        Color.FromArgb(30, 78, 52),
                        Color.FromArgb(18, 46, 32),
                        Hoi4Theme.BrassMid, goldTrim: true);
                    int ss = Math.Min(rect.Width, rect.Height) - 14;
                    DrawIcon(g, new Rectangle(rect.X + (rect.Width - ss) / 2, rect.Y + (rect.Height - ss) / 2, ss, ss),
                        IconKind.Shield, Hoi4Theme.BrassBright);
                    break;

                case NationFlagStyle.ImperialGold:
                    Hoi4Theme.DrawBevelPanel(g, rect,
                        Color.FromArgb(82, 64, 26),
                        Color.FromArgb(36, 29, 14),
                        Hoi4Theme.BrassBright, goldTrim: true);
                    int ms = Math.Min(rect.Width, rect.Height) - 14;
                    DrawIcon(g, new Rectangle(rect.X + (rect.Width - ms) / 2, rect.Y + (rect.Height - ms) / 2, ms, ms),
                        IconKind.Medal, Hoi4Theme.BrassBright);
                    break;

                default: // CrimsonStar (原版：自律联合阵线)
                    Hoi4Theme.DrawBevelPanel(g, rect,
                        Color.FromArgb(132, 34, 34),
                        Color.FromArgb(88, 20, 22),
                        Hoi4Theme.BrassMid, goldTrim: true);

                    using (var bandBrush = new SolidBrush(Color.FromArgb(30, 40, 48)))
                    {
                        g.FillPolygon(bandBrush,
                        [
                            new Point(rect.Left + 2, rect.Bottom - rect.Height / 3),
                            new Point(rect.Right - 2, rect.Top + rect.Height / 6),
                            new Point(rect.Right - 2, rect.Bottom - 2),
                            new Point(rect.Left + 2, rect.Bottom - 2)
                        ]);
                    }
                    using (var goldStripe = new Pen(Hoi4Theme.BrassBright, 1.8f))
                        g.DrawLine(goldStripe, rect.Left + 2, rect.Bottom - rect.Height / 3, rect.Right - 2, rect.Top + rect.Height / 6);

                    int starSz = Math.Max(16, Math.Min(rect.Width, rect.Height) - 16);
                    DrawIcon(g, new Rectangle(rect.X + (rect.Width - starSz) / 2, rect.Y + (rect.Height - starSz) / 2, starSz, starSz),
                        IconKind.Star, Hoi4Theme.BrassBright);
                    break;
            }

            g.SmoothingMode = old;
        }

        public static string GetFlagStyleLabel(NationFlagStyle style) => style switch
        {
            NationFlagStyle.CrimsonStar => "赤红斜钢金星旗",
            NationFlagStyle.MedicalGold => "碧海白衣医疗十字旗",
            NationFlagStyle.NavyCompass => "深蓝战略罗盘旗",
            NationFlagStyle.EmeraldShield => "翠绿铁卫盾徽旗",
            NationFlagStyle.ImperialGold => "黑金荣耀勋章旗",
            _ => style.ToString()
        };

        public static string GetIconLabel(IconKind icon) => icon switch
        {
            IconKind.Book => "书籍/学习",
            IconKind.Clock => "时钟/专注",
            IconKind.Hourglass => "沙漏/限时",
            IconKind.Gear => "齿轮/工程",
            IconKind.Star => "星章/核心",
            IconKind.Shield => "盾牌/纪律",
            IconKind.Sword => "利剑/攻坚",
            IconKind.Flag => "旗帜/动员",
            IconKind.Scroll => "卷轴/决议",
            IconKind.Flame => "火炬/活力",
            IconKind.Factory => "工厂/实战",
            IconKind.Calendar => "日历/计划",
            IconKind.Target => "靶心/目标",
            IconKind.Lightning => "闪电/冲刺",
            IconKind.Medal => "勋章/成就",
            IconKind.CheckList => "清单/待办",
            IconKind.Bulb => "灵感/思考",
            IconKind.Compass => "指南针/规划",
            _ => icon.ToString()
        };
    }
}
