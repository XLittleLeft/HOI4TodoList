using System.Drawing.Drawing2D;
using HOI4TodoList.Models;
using HOI4TodoList.Services;
using HOI4TodoList.UI.Dialogs;

namespace HOI4TodoList.UI.Controls
{
    /// <summary>
    /// Authentic Hearts of Iron IV "Interesting Countries / Select Country & Scenario" full-screen selector.
    /// </summary>
    public sealed class CountrySelectControl : Control
    {
        private List<AppState> _nations = [];
        private string _selectedNationId = StorageService.ShandongZsbNationId;
        private AppPreferences _prefs = new();

        private int _cardScrollX;
        private readonly Dictionary<string, Rectangle> _hitRects = new();
        private readonly Dictionary<string, Func<Hoi4TooltipData?>> _tooltipMap = new();
        private string? _hoveredKey;

        public event Action<AppState>? NationLaunched;

        public CountrySelectControl()
        {
            Dock = DockStyle.Fill;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(14, 19, 24);
            ReloadNations();
        }

        public void ReloadNations(string? preferNationId = null)
        {
            _prefs = StorageService.LoadPreferences();
            _nations = StorageService.LoadAllNations();
            string targetId = preferNationId ?? _prefs.LastSelectedNationId;
            if (_nations.Any(n => n.NationId == targetId))
            {
                _selectedNationId = targetId;
            }
            else if (_nations.Count > 0)
            {
                _selectedNationId = _nations[0].NationId;
            }
            Invalidate();
        }

        private AppState? SelectedNation =>
            _nations.FirstOrDefault(n => n.NationId == _selectedNationId) ?? _nations.FirstOrDefault();

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            _hitRects.Clear();
            _tooltipMap.Clear();

            DrawWarRoomMapBackground(g);
            DrawTopHeader(g);
            DrawNationCardsShowcase(g);
            DrawBottomConsole(g);
        }

        private void DrawWarRoomMapBackground(Graphics g)
        {
            using (var bg = new LinearGradientBrush(ClientRectangle,
                Color.FromArgb(18, 25, 31),
                Color.FromArgb(11, 15, 19),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            // Tactical latitude/longitude map grid
            using var gridPen = new Pen(Color.FromArgb(24, 34, 42), 1f);
            for (int x = 40; x < Width; x += 64)
                g.DrawLine(gridPen, x, 68, x, Height - 210);
            for (int y = 96; y < Height - 210; y += 64)
                g.DrawLine(gridPen, 0, y, Width, y);

            // Subtle radar strategic rings in center
            int cx = Width / 2;
            int cy = (68 + Height - 210) / 2;
            using var ringPen = new Pen(Color.FromArgb(20, 176, 145, 76), 1f) { DashStyle = DashStyle.Dash };
            g.DrawEllipse(ringPen, cx - 220, cy - 220, 440, 440);
            g.DrawEllipse(ringPen, cx - 360, cy - 360, 720, 720);
        }

        private void DrawTopHeader(Graphics g)
        {
            var headerRect = new Rectangle(0, 0, Width, 68);
            Hoi4Theme.DrawBevelPanel(g, headerRect,
                Color.FromArgb(36, 45, 52),
                Color.FromArgb(20, 26, 30),
                Hoi4Theme.BrassMid, goldTrim: true, drawRivets: true);

            TextRenderer.DrawText(g, "选择国家与战略剧本  ·  SELECT NATION & SCENARIO",
                Hoi4Theme.FontTitleLarge,
                new Rectangle(22, 10, Width - 360, 28),
                Hoi4Theme.TextGold,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "重点国家立绘席位  ·  每个国家均拥有完全独立的国策树、决议清单、国家精神与存档文件（双击卡片可直接进入）",
                Hoi4Theme.FontSmall,
                new Rectangle(24, 40, Width - 360, 20),
                Hoi4Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // Right header buttons: Sound toggle + New Custom Nation
            var btnNewRect = new Rectangle(Width - 154, 18, 136, 32);
            var btnSfxRect = new Rectangle(btnNewRect.Left - 100, 18, 90, 32);
            _hitRects["btn_new_nation"] = btnNewRect;
            _hitRects["btn_sfx"] = btnSfxRect;

            Hoi4Theme.DrawActionButton(g, btnSfxRect,
                _prefs.EnableSoundEffects ? "🔊 音效:开" : "🔇 音效:关",
                enabled: true, hovered: _hoveredKey == "btn_sfx");

            Hoi4Theme.DrawActionButton(g, btnNewRect, "+ 建立新国家",
                enabled: true, hovered: _hoveredKey == "btn_new_nation", highlightGold: true);
        }

        private void DrawNationCardsShowcase(Graphics g)
        {
            int areaTop = 78;
            int areaBottom = Height - 216;
            int areaH = Math.Max(250, areaBottom - areaTop);

            int cardW = 382;
            int cardH = Math.Clamp(areaH - 22, 275, 365);
            int gap = 28;
            int totalW = _nations.Count * cardW + Math.Max(0, _nations.Count - 1) * gap;

            int maxScroll = Math.Max(0, totalW - (Width - 80));
            _cardScrollX = Math.Clamp(_cardScrollX, 0, maxScroll);

            int startX = totalW <= Width - 80
                ? (Width - totalW) / 2
                : 40 - _cardScrollX;
            int cardY = areaTop + (areaH - cardH) / 2;

            // Section label above cards if space permits
            if (cardY - areaTop >= 22)
            {
                TextRenderer.DrawText(g, "★ 重点推荐国家 (INTERESTING COUNTRIES) ★",
                    Hoi4Theme.FontSection,
                    new Rectangle(0, areaTop - 2, Width, 20),
                    Hoi4Theme.BrassBright,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            for (int i = 0; i < _nations.Count; i++)
            {
                var nation = _nations[i];
                var rect = new Rectangle(startX + i * (cardW + gap), cardY, cardW, cardH);
                string key = $"card_{nation.NationId}";
                _hitRects[key] = rect;

                if (rect.Right < -20 || rect.Left > Width + 20) continue;
                DrawSingleNationCard(g, rect, nation, nation.NationId == _selectedNationId, _hoveredKey == key);
            }

            // Scroll arrows if 3+ cards exceed width
            if (maxScroll > 0)
            {
                if (_cardScrollX > 0)
                {
                    var leftArr = new Rectangle(8, cardY + cardH / 2 - 24, 26, 48);
                    _hitRects["scroll_left"] = leftArr;
                    Hoi4Theme.DrawActionButton(g, leftArr, "◄", true, _hoveredKey == "scroll_left", highlightGold: true);
                }
                if (_cardScrollX < maxScroll)
                {
                    var rightArr = new Rectangle(Width - 34, cardY + cardH / 2 - 24, 26, 48);
                    _hitRects["scroll_right"] = rightArr;
                    Hoi4Theme.DrawActionButton(g, rightArr, "►", true, _hoveredKey == "scroll_right", highlightGold: true);
                }
            }
        }

        private void DrawSingleNationCard(Graphics g, Rectangle rect, AppState nation, bool selected, bool hovered)
        {
            if (selected)
            {
                using var aura = new Pen(Color.FromArgb(130, Hoi4Theme.BrassBright), 4f);
                g.DrawRectangle(aura, rect.X - 2, rect.Y - 2, rect.Width + 3, rect.Height + 3);
            }

            Color top = selected
                ? Color.FromArgb(56, 48, 30)
                : (hovered ? Color.FromArgb(46, 58, 66) : Color.FromArgb(32, 41, 47));
            Color bot = selected
                ? Color.FromArgb(26, 28, 32)
                : (hovered ? Color.FromArgb(28, 36, 42) : Color.FromArgb(19, 25, 30));

            Hoi4Theme.DrawBevelPanel(g, rect, top, bot,
                selected ? Hoi4Theme.BrassBright : (hovered ? Hoi4Theme.BrassMid : Hoi4Theme.BorderSteel),
                goldTrim: selected, drawRivets: true);

            // 1. Top Scenario Ribbon
            var ribbonRect = new Rectangle(rect.X + 10, rect.Y + 10, rect.Width - 20, 24);
            Hoi4Theme.DrawBevelPanel(g, ribbonRect,
                nation.EnableDailyZsbRotation ? Color.FromArgb(26, 74, 82) : Color.FromArgb(68, 42, 34),
                nation.EnableDailyZsbRotation ? Color.FromArgb(16, 46, 54) : Color.FromArgb(42, 24, 22),
                Hoi4Theme.BrassDark);
            TextRenderer.DrawText(g, nation.ScenarioTag, Hoi4Theme.FontSmallBold, ribbonRect,
                Hoi4Theme.BrassBright,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // 2. Flag & Nation Header
            var flagRect = new Rectangle(rect.X + 14, rect.Y + 44, 86, 56);
            Hoi4Icons.DrawNationFlag(g, flagRect, nation.FlagStyle);

            TextRenderer.DrawText(g, nation.NationName, Hoi4Theme.FontTitleLarge,
                new Rectangle(flagRect.Right + 12, rect.Y + 42, rect.Width - 124, 26),
                selected ? Hoi4Theme.TextGold : Hoi4Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, nation.LeaderTitle, Hoi4Theme.FontSmallBold,
                new Rectangle(flagRect.Right + 12, rect.Y + 68, rect.Width - 124, 17),
                Hoi4Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, nation.IdeologyName, Hoi4Theme.FontSmall,
                new Rectangle(flagRect.Right + 12, rect.Y + 85, rect.Width - 124, 17),
                Hoi4Theme.TextCyan,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            Hoi4Theme.DrawEtchedDivider(g, rect.X + 14, rect.Right - 14, rect.Y + 110, gold: selected);

            // 3. Campaign Stats Pills Row
            int doneFocus = nation.Focuses.Count(f => f.IsCompleted);
            int activeTimers = nation.Decisions.Count(d => d.Status == DecisionStatus.InProgress);
            string statsLine = $"⭐ 国策 {doneFocus}/{nation.Focuses.Count}    📜 决议 {nation.Decisions.Count} 项    🎖 精神 {nation.Spirits.Count} 项";
            TextRenderer.DrawText(g, statsLine, Hoi4Theme.FontSmallBold,
                new Rectangle(rect.X + 14, rect.Y + 116, rect.Width - 28, 20),
                Hoi4Theme.TextGold,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // 4. Lore Dossier Box
            int loreTop = rect.Y + 140;
            int loreH = rect.Height - 140 - 44;
            var loreRect = new Rectangle(rect.X + 14, loreTop, rect.Width - 28, Math.Max(60, loreH));
            Hoi4Theme.DrawBevelPanel(g, loreRect,
                Color.FromArgb(18, 23, 27),
                Color.FromArgb(14, 18, 22),
                Color.FromArgb(48, 60, 68));

            TextRenderer.DrawText(g, nation.CountryLore, Hoi4Theme.FontBody,
                Rectangle.Inflate(loreRect, -10, -8),
                Hoi4Theme.TextPrimary,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.EndEllipsis);

            // 5. Bottom Live Save Status Strip
            var statusRect = new Rectangle(rect.X + 14, rect.Bottom - 36, rect.Width - 28, 24);
            var runningFocus = nation.Focuses.FirstOrDefault(f => f.Id == nation.ActiveFocusId);
            string saveTag;
            Color saveColor;
            if (runningFocus is not null)
            {
                saveTag = $"⏳ 正在推进国策：「{runningFocus.Title}」 · 已完成 {nation.TotalCompletedDecisions} 决议";
                saveColor = Hoi4Theme.TextGreen;
            }
            else if (nation.TotalCompletedDecisions > 0 || doneFocus > 0)
            {
                saveTag = $"📂 已有存档进度：累计完成 {nation.TotalCompletedDecisions} 项决议 · {activeTimers} 项计时中";
                saveColor = Hoi4Theme.TextAmber;
            }
            else
            {
                saveTag = $"✦ 全新剧本就绪（{activeTimers} 项初始倒计时待命）";
                saveColor = Hoi4Theme.TextSecondary;
            }

            TextRenderer.DrawText(g, saveTag, Hoi4Theme.FontSmallBold, statusRect, saveColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void DrawBottomConsole(Graphics g)
        {
            var consoleRect = new Rectangle(0, Height - 210, Width, 210);
            Hoi4Theme.DrawBevelPanel(g, consoleRect,
                Color.FromArgb(32, 40, 46),
                Color.FromArgb(18, 23, 27),
                Hoi4Theme.BrassMid, goldTrim: true, drawRivets: true);

            var nation = SelectedNation;
            if (nation is null) return;

            // ---------- LEFT: Selected Nation Emblem & Resources ----------
            var leftFlag = new Rectangle(22, consoleRect.Y + 18, 96, 62);
            Hoi4Icons.DrawNationFlag(g, leftFlag, nation.FlagStyle);

            TextRenderer.DrawText(g, nation.NationName, Hoi4Theme.FontTitleLarge,
                new Rectangle(130, consoleRect.Y + 16, 230, 26), Hoi4Theme.TextGold,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, nation.LeaderTitle, Hoi4Theme.FontBodyBold,
                new Rectangle(130, consoleRect.Y + 43, 230, 20), Hoi4Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, nation.IdeologyName, Hoi4Theme.FontSmall,
                new Rectangle(130, consoleRect.Y + 63, 230, 18), Hoi4Theme.TextCyan,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // 3 Resource mini boxes
            DrawMiniStat(g, 22, consoleRect.Y + 94, 106, 44, IconKind.Star, $"{(int)nation.PoliticalPower}", "政治点数", Hoi4Theme.TextGold);
            DrawMiniStat(g, 134, consoleRect.Y + 94, 106, 44, IconKind.Shield, $"{nation.Stability:0}%", "自律稳定", Hoi4Theme.TextCyan);
            DrawMiniStat(g, 246, consoleRect.Y + 94, 106, 44, IconKind.Flame, $"{nation.FocusMorale:0}%", "专注斗志", Hoi4Theme.TextAmber);

            string fileHint = $"独立存档：{Path.GetFileName(StorageService.GetNationFilePath(nation.NationId))}";
            TextRenderer.DrawText(g, fileHint, Hoi4Theme.FontSmall,
                new Rectangle(22, consoleRect.Y + 148, 330, 20), Hoi4Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // ---------- RIGHT: Launch Button & Nation Management ----------
            int rightW = 256;
            int rightX = Width - rightW - 22;

            var launchRect = new Rectangle(rightX, consoleRect.Y + 20, rightW, 54);
            _hitRects["btn_launch"] = launchRect;
            DrawLaunchButton(g, launchRect, $"▶ 进入指挥部", $"执掌「{nation.NationName}」", _hoveredKey == "btn_launch");

            int halfBtnW = nation.IsBuiltInNation ? rightW : (rightW - 8) / 2;
            var resetRect = new Rectangle(rightX, consoleRect.Y + 84, halfBtnW, 32);
            _hitRects["btn_reset_nation"] = resetRect;
            Hoi4Theme.DrawActionButton(g, resetRect, "↺ 重置该国剧本进度", true, _hoveredKey == "btn_reset_nation");

            if (!nation.IsBuiltInNation)
            {
                var delRect = new Rectangle(resetRect.Right + 8, consoleRect.Y + 84, halfBtnW, 32);
                _hitRects["btn_delete_nation"] = delRect;
                Hoi4Theme.DrawActionButton(g, delRect, "删除该国", true, _hoveredKey == "btn_delete_nation", highlightDanger: true);
            }

            var autoEnterRect = new Rectangle(rightX, consoleRect.Y + 126, rightW, 28);
            _hitRects["btn_auto_enter"] = autoEnterRect;
            string chkMark = _prefs.AutoEnterLastNation ? "☑" : "☐";
            Hoi4Theme.DrawActionButton(g, autoEnterRect, $"{chkMark} 下次启动直接进入上次国家",
                true, _hoveredKey == "btn_auto_enter", highlightGold: _prefs.AutoEnterLastNation);

            // ---------- CENTER: National Spirits & Signature Focuses Preview ----------
            int centerLeft = 374;
            int centerRight = rightX - 20;
            int centerW = centerRight - centerLeft;
            if (centerW < 180) return;

            // Vertical dividers
            using (var vPen = new Pen(Hoi4Theme.BorderSteel, 1f))
            {
                g.DrawLine(vPen, centerLeft - 10, consoleRect.Y + 16, centerLeft - 10, consoleRect.Bottom - 16);
                g.DrawLine(vPen, rightX - 12, consoleRect.Y + 16, rightX - 12, consoleRect.Bottom - 16);
            }

            TextRenderer.DrawText(g, "国家精神 (NATIONAL SPIRITS) — 悬停查看效果", Hoi4Theme.FontSmallBold,
                new Rectangle(centerLeft, consoleRect.Y + 16, centerW, 18), Hoi4Theme.TextGold, TextFormatFlags.NoPrefix);

            int sx = centerLeft;
            int sy = consoleRect.Y + 38;
            foreach (var sp in nation.Spirits.Take(4))
            {
                int pillW = Math.Min(185, Math.Max(130, TextRenderer.MeasureText(sp.Name, Hoi4Theme.FontSmallBold).Width + 46));
                if (sx + pillW > centerRight) break;
                var spRect = new Rectangle(sx, sy, pillW, 38);
                string spKey = $"sp_{sp.Id}";
                _hitRects[spKey] = spRect;
                var capturedSp = sp;
                _tooltipMap[spKey] = () => new Hoi4TooltipData
                {
                    Title = $"国家精神：{capturedSp.Name}",
                    BadgeText = capturedSp.PoliticalPowerBonusPercent > 0 ? $"+{capturedSp.PoliticalPowerBonusPercent:0.#}% PP" : "初始精神",
                    BadgeColor = Hoi4Theme.BrassBright,
                    Icon = capturedSp.Icon,
                    FlavorText = capturedSp.Description
                };

                Hoi4Theme.DrawBevelPanel(g, spRect,
                    _hoveredKey == spKey ? Color.FromArgb(56, 68, 76) : Color.FromArgb(36, 45, 52),
                    Color.FromArgb(22, 28, 33), Hoi4Theme.BrassMid, goldTrim: true);
                Hoi4Icons.DrawEmblemBadge(g, new Rectangle(spRect.X + 6, spRect.Y + 5, 28, 28), sp.Icon, Hoi4Theme.BrassBright, goldRim: true);
                TextRenderer.DrawText(g, sp.Name, Hoi4Theme.FontSmallBold,
                    new Rectangle(spRect.X + 38, spRect.Y, spRect.Width - 44, spRect.Height),
                    Hoi4Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                sx += pillW + 8;
            }

            TextRenderer.DrawText(g, "特色国家焦点路线预览 (FEATURED FOCUSES) — 悬停查看详情", Hoi4Theme.FontSmallBold,
                new Rectangle(centerLeft, consoleRect.Y + 90, centerW, 18), Hoi4Theme.TextGold, TextFormatFlags.NoPrefix);

            int fx = centerLeft;
            int fy = consoleRect.Y + 112;
            var previewEngine = new GameEngine(nation);
            foreach (var foc in nation.Focuses.Take(4))
            {
                bool hasEx = foc.MutuallyExclusiveIds.Count > 0;
                string label = hasEx ? $"⚔ {foc.Title}" : foc.Title;
                int pillW = Math.Min(210, Math.Max(136, TextRenderer.MeasureText(label, Hoi4Theme.FontSmallBold).Width + 46));
                if (fx + pillW > centerRight) break;

                var fRect = new Rectangle(fx, fy, pillW, 40);
                string fKey = $"foc_{foc.Id}";
                _hitRects[fKey] = fRect;
                var capturedFoc = foc;
                _tooltipMap[fKey] = () => Hoi4TooltipBuilder.BuildFocusTooltip(previewEngine, capturedFoc);

                Hoi4Theme.DrawBevelPanel(g, fRect,
                    _hoveredKey == fKey ? Color.FromArgb(52, 66, 74) : Color.FromArgb(30, 39, 45),
                    Color.FromArgb(19, 25, 30),
                    foc.IsCompleted ? Hoi4Theme.BrassBright : (hasEx ? Hoi4Theme.TextRed : Hoi4Theme.BorderSteelLight),
                    goldTrim: foc.IsCompleted);
                Hoi4Icons.DrawEmblemBadge(g, new Rectangle(fRect.X + 6, fRect.Y + 6, 28, 28), foc.Icon,
                    hasEx ? Hoi4Theme.TextAmber : Hoi4Theme.TextCyan, goldRim: foc.IsCompleted);
                TextRenderer.DrawText(g, label, Hoi4Theme.FontSmallBold,
                    new Rectangle(fRect.X + 38, fRect.Y, fRect.Width - 44, fRect.Height),
                    foc.IsCompleted ? Hoi4Theme.TextGold : Hoi4Theme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                fx += pillW + 8;
            }

            if (nation.EnableDailyZsbRotation)
            {
                var rot = previewEngine.GetDailyRotationSchedule();
                TextRenderer.DrawText(g, $"📅 专升本自动轮换机制已就绪：{rot.BannerText}", Hoi4Theme.FontSmallBold,
                    new Rectangle(centerLeft, consoleRect.Y + 162, centerW, 20), Hoi4Theme.TextGreen,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                TextRenderer.DrawText(g, "✦ 经典通用待办机制已就绪：包含「学习一星期」焦点链、25分钟番茄钟与紧急限时任务", Hoi4Theme.FontSmall,
                    new Rectangle(centerLeft, consoleRect.Y + 162, centerW, 20), Hoi4Theme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private static void DrawMiniStat(Graphics g, int x, int y, int w, int h, IconKind icon, string val, string label, Color accent)
        {
            var r = new Rectangle(x, y, w, h);
            Hoi4Theme.DrawBevelPanel(g, r, Color.FromArgb(24, 31, 36), Color.FromArgb(16, 21, 25), Hoi4Theme.BorderSteel);
            Hoi4Icons.DrawIcon(g, new Rectangle(x + 8, y + 11, 20, 20), icon, accent);
            TextRenderer.DrawText(g, val, Hoi4Theme.FontTitle,
                new Rectangle(x + 32, y + 3, w - 36, 20), accent, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, label, Hoi4Theme.FontSmall,
                new Rectangle(x + 32, y + 23, w - 36, 16), Hoi4Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private static void DrawLaunchButton(Graphics g, Rectangle rect, string mainText, string subText, bool hovered)
        {
            Hoi4Theme.DrawBevelPanel(g, rect,
                hovered ? Color.FromArgb(62, 146, 84) : Color.FromArgb(46, 112, 66),
                hovered ? Color.FromArgb(36, 96, 54) : Color.FromArgb(26, 72, 42),
                Hoi4Theme.BrassBright, goldTrim: true, drawRivets: true);

            TextRenderer.DrawText(g, mainText, Hoi4Theme.FontTitleLarge,
                new Rectangle(rect.X + 8, rect.Y + 5, rect.Width - 16, 26),
                Color.FromArgb(255, 248, 220),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, subText, Hoi4Theme.FontSmallBold,
                new Rectangle(rect.X + 8, rect.Y + 30, rect.Width - 16, 18),
                Hoi4Theme.TextGold,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string? hit = null;
            foreach (var kv in _hitRects)
            {
                if (kv.Value.Contains(e.Location))
                {
                    hit = kv.Key;
                    break;
                }
            }

            if (hit != _hoveredKey)
            {
                _hoveredKey = hit;
                Cursor = hit is not null ? Cursors.Hand : Cursors.Default;
                if (hit is not null) Hoi4SoundService.Play(Hoi4Sfx.UiHover);
                Invalidate();

                if (hit is not null && _tooltipMap.TryGetValue(hit, out var provider))
                {
                    Hoi4TooltipForm.ShowTooltip(this, provider, PointToScreen(e.Location));
                }
                else
                {
                    Hoi4TooltipForm.HideTooltip(this);
                }
            }
            else if (hit is not null && _tooltipMap.ContainsKey(hit))
            {
                Hoi4TooltipForm.UpdateCursor(this, PointToScreen(e.Location));
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoveredKey = null;
            Hoi4TooltipForm.HideTooltip(this);
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _cardScrollX -= Math.Sign(e.Delta) * 120;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;

            foreach (var kv in _hitRects)
            {
                if (!kv.Value.Contains(e.Location)) continue;

                if (kv.Key.StartsWith("card_"))
                {
                    string id = kv.Key["card_".Length..];
                    if (_selectedNationId != id)
                    {
                        _selectedNationId = id;
                        Hoi4SoundService.Play(Hoi4Sfx.UiClick);
                        Invalidate();
                    }
                    return;
                }

                switch (kv.Key)
                {
                    case "btn_launch":
                        LaunchSelectedNation();
                        return;

                    case "btn_sfx":
                        _prefs.EnableSoundEffects = !_prefs.EnableSoundEffects;
                        Hoi4SoundService.Enabled = _prefs.EnableSoundEffects;
                        if (_prefs.EnableSoundEffects) Hoi4SoundService.Play(Hoi4Sfx.DecisionComplete);
                        StorageService.SavePreferences(_prefs);
                        Invalidate();
                        return;

                    case "btn_auto_enter":
                        _prefs.AutoEnterLastNation = !_prefs.AutoEnterLastNation;
                        Hoi4SoundService.Play(Hoi4Sfx.UiClick);
                        StorageService.SavePreferences(_prefs);
                        Invalidate();
                        return;

                    case "btn_new_nation":
                        Hoi4TooltipForm.HideTooltip(this);
                        Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
                        using (var dlg = new CustomNationDialog())
                        {
                            if (dlg.ShowDialog(FindForm()) == DialogResult.OK && dlg.CreatedNation is not null)
                            {
                                ReloadNations(dlg.CreatedNation.NationId);
                            }
                        }
                        return;

                    case "btn_reset_nation":
                        var cur = SelectedNation;
                        if (cur is not null)
                        {
                            Hoi4TooltipForm.HideTooltip(this);
                            if (MessageBox.Show($"确定要将国家「{cur.NationName}」重置为初始剧本开局状态吗？（其他国家存档不受影响）",
                                "重置国家存档", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                            {
                                var fresh = cur.IsBuiltInNation
                                    ? DefaultDataFactory.CreateBuiltInNation(cur.NationId)
                                    : DefaultDataFactory.CreateCustomNation(cur.NationName, cur.LeaderTitle, cur.IdeologyName, cur.CountryLore, cur.FlagStyle);
                                fresh.NationId = cur.NationId;
                                fresh.IsBuiltInNation = cur.IsBuiltInNation;
                                StorageService.Save(fresh);
                                Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
                                ReloadNations(cur.NationId);
                            }
                        }
                        return;

                    case "btn_delete_nation":
                        var toDel = SelectedNation;
                        if (toDel is not null && !toDel.IsBuiltInNation)
                        {
                            Hoi4TooltipForm.HideTooltip(this);
                            if (MessageBox.Show($"确定要永久删除自定义国家「{toDel.NationName}」及其存档吗？",
                                "删除自定义国家", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                            {
                                StorageService.DeleteCustomNation(toDel.NationId);
                                Hoi4SoundService.Play(Hoi4Sfx.AlertWarning);
                                ReloadNations(StorageService.GeneralNationId);
                            }
                        }
                        return;

                    case "scroll_left":
                        _cardScrollX -= 220;
                        Hoi4SoundService.Play(Hoi4Sfx.UiClick);
                        Invalidate();
                        return;

                    case "scroll_right":
                        _cardScrollX += 220;
                        Hoi4SoundService.Play(Hoi4Sfx.UiClick);
                        Invalidate();
                        return;
                }
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left) return;
            foreach (var kv in _hitRects)
            {
                if (kv.Key.StartsWith("card_") && kv.Value.Contains(e.Location))
                {
                    _selectedNationId = kv.Key["card_".Length..];
                    LaunchSelectedNation();
                    return;
                }
            }
        }

        private void LaunchSelectedNation()
        {
            var target = SelectedNation;
            if (target is null) return;
            Hoi4TooltipForm.HideTooltip(this);
            _prefs.LastSelectedNationId = target.NationId;
            StorageService.SavePreferences(_prefs);
            // Reload fresh from disk so offline time is applied cleanly
            var freshLoaded = StorageService.LoadOrCreateNation(target.NationId);
            freshLoaded.EnableSoundEffects = _prefs.EnableSoundEffects;
            NationLaunched?.Invoke(freshLoaded);
        }
    }
}
