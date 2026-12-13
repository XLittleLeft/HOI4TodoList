using System.ComponentModel;
using System.Drawing.Drawing2D;
using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI.Controls
{
    public enum MainTab
    {
        Decisions = 0,
        FocusTree = 1,
        Chronicle = 2
    }

    public sealed class TopBarControl : Control
    {
        private readonly GameEngine _engine;
        private MainTab _activeTab = MainTab.Decisions;

        private readonly Dictionary<string, Rectangle> _hitRects = new();
        private string? _hoveredKey;

        public event Action<MainTab>? TabSelected;
        public event Action? FocusBannerClicked;
        public event Action? CountrySelectRequested;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public MainTab ActiveTab
        {
            get => _activeTab;
            set
            {
                if (_activeTab != value)
                {
                    _activeTab = value;
                    Invalidate();
                }
            }
        }

        public TopBarControl(GameEngine engine)
        {
            _engine = engine;
            DoubleBuffered = true;
            Height = 94;
            Dock = DockStyle.Top;
            BackColor = Hoi4Theme.BgDeep;
            Cursor = Cursors.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            _hitRects.Clear();

            // Main top metallic header bar
            Hoi4Theme.DrawBevelPanel(g, new Rectangle(0, 0, Width, Height),
                Color.FromArgb(34, 43, 49),
                Color.FromArgb(19, 25, 29),
                Hoi4Theme.BrassDark,
                goldTrim: false);

            // Bottom gold trim line
            using (var p = new Pen(Hoi4Theme.BrassMid, 1.5f))
                g.DrawLine(p, 0, Height - 2, Width, Height - 2);

            // 1. Left Flag Crest + Nation Identity (x: 10..236)
            var flagRect = new Rectangle(12, 10, 62, 42);
            DrawFlagCrest(g, flagRect);
            _hitRects["nation"] = new Rectangle(10, 8, 226, 46);

            TextRenderer.DrawText(g, _engine.State.NationName, Hoi4Theme.FontTitle,
                new Rectangle(82, 11, 158, 22), Hoi4Theme.TextGold,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, _engine.State.LeaderTitle, Hoi4Theme.FontSmall,
                new Rectangle(82, 33, 158, 18), Hoi4Theme.TextSecondary,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // 2. Resource Pills (PP, Stability, Focus Morale, Completed)
            int rx = 248;
            int ry = 10;
            int pillH = 38;

            rx = DrawResourcePill(g, "pp", rx, ry, 92, pillH, IconKind.Star,
                $"{(int)_engine.State.PoliticalPower}", "政治点数", Hoi4Theme.TextGold);
            rx = DrawResourcePill(g, "stab", rx + 6, ry, 92, pillH, IconKind.Shield,
                $"{_engine.State.Stability:0}%", "自律稳定", Hoi4Theme.TextCyan);
            rx = DrawResourcePill(g, "morale", rx + 6, ry, 92, pillH, IconKind.Flame,
                $"{_engine.State.FocusMorale:0}%", "专注斗志", Hoi4Theme.TextAmber);
            rx = DrawResourcePill(g, "done", rx + 6, ry, 84, pillH, IconKind.CheckList,
                $"{_engine.State.TotalCompletedDecisions}", "已完成", Hoi4Theme.TextGreen);

            // 3. Right Clock & HOI4 Time Scale Widget
            int clockW = 242;
            var clockRect = new Rectangle(Math.Max(rx + 12, Width - clockW - 12), 8, clockW, 44);
            DrawClockAndSpeed(g, clockRect);

            // 4. Active National Focus Mini-Banner (fits between stats and clock if space allows)
            int focusLeft = rx + 14;
            int focusRight = clockRect.Left - 12;
            if (focusRight - focusLeft >= 165)
            {
                var focusRect = new Rectangle(focusLeft, 8, focusRight - focusLeft, 44);
                DrawActiveFocusBanner(g, focusRect);
            }

            // 5. Bottom Navigation Tabs Row (y: 56..90)
            int tabY = 56;
            int tabH = 32;
            int tabX = 12;

            int urgentActive = _engine.State.Decisions.Count(d => d.Status == DecisionStatus.InProgress);
            string decLabel = urgentActive > 0 ? $"决议与任务 ({urgentActive} 进行中)" : "决议与任务";

            tabX = DrawNavTab(g, "tab_decisions", MainTab.Decisions, tabX, tabY, 174, tabH, IconKind.Scroll, decLabel);
            tabX = DrawNavTab(g, "tab_focus", MainTab.FocusTree, tabX + 6, tabY, 142, tabH, IconKind.Star, "国家焦点树");
            tabX = DrawNavTab(g, "tab_chronicle", MainTab.Chronicle, tabX + 6, tabY, 148, tabH, IconKind.Medal, "国家精神与档案");

            // Sound toggle button
            var sfxRect = new Rectangle(tabX + 10, tabY + 2, 82, tabH - 4);
            _hitRects["btn_sfx"] = sfxRect;
            bool sfxOn = _engine.State.EnableSoundEffects;
            Hoi4Theme.DrawActionButton(g, sfxRect, sfxOn ? "🔊 音效:开" : "🔇 音效:关",
                enabled: true, hovered: _hoveredKey == "btn_sfx", highlightGold: false);

            // Return to HOI4 Country Selection Screen button
            var countryBtnRect = new Rectangle(sfxRect.Right + 8, tabY + 2, 98, tabH - 4);
            _hitRects["btn_country_select"] = countryBtnRect;
            Hoi4Theme.DrawActionButton(g, countryBtnRect, "⚑ 切换国家",
                enabled: true, hovered: _hoveredKey == "btn_country_select", highlightGold: true);

            // Right-side status / Shandong ZhuanShengBen daily 1-hour rotation schedule
            bool isZsb = _engine.State.EnableDailyZsbRotation;
            string rightInfo;
            Color infoColor;
            if (isZsb)
            {
                var rot = _engine.GetDailyRotationSchedule();
                rightInfo = _engine.State.TimeScale <= 1.01
                    ? $"📅 {rot.BannerText}"
                    : $"⚡ {_engine.State.TimeScale:0}x | {rot.BannerText}";
                infoColor = _engine.State.TimeScale <= 1.01 ? Hoi4Theme.TextGold : Hoi4Theme.TextAmber;
            }
            else
            {
                rightInfo = _engine.State.TimeScale <= 1.01
                    ? $"当前执掌：{_engine.State.NationName}  ·  时间流速：真实时间 (1x)"
                    : $"当前执掌：{_engine.State.NationName}  ·  演示加速：{_engine.State.TimeScale:0}x";
                infoColor = _engine.State.TimeScale <= 1.01 ? Hoi4Theme.TextSecondary : Hoi4Theme.TextAmber;
            }

            int infoLeft = countryBtnRect.Right + 10;
            if (Width - infoLeft > 120)
            {
                TextRenderer.DrawText(g, rightInfo, isZsb ? Hoi4Theme.FontSmallBold : Hoi4Theme.FontSmall,
                    new Rectangle(infoLeft, tabY + 6, Width - infoLeft - 12, 20), infoColor,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private void DrawFlagCrest(Graphics g, Rectangle rect)
        {
            Hoi4Icons.DrawNationFlag(g, rect, _engine.State.FlagStyle);
            if (_hoveredKey == "nation")
            {
                using var hl = new Pen(Hoi4Theme.BrassBright, 2f);
                g.DrawRectangle(hl, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            }
        }

        private int DrawResourcePill(Graphics g, string key, int x, int y, int w, int h, IconKind icon, string value, string label, Color accent)
        {
            var rect = new Rectangle(x, y, w, h);
            _hitRects[key] = rect;
            bool hov = _hoveredKey == key;

            Hoi4Theme.DrawBevelPanel(g, rect,
                hov ? Color.FromArgb(44, 56, 64) : Color.FromArgb(24, 31, 36),
                hov ? Color.FromArgb(30, 39, 45) : Color.FromArgb(16, 21, 25),
                hov ? Hoi4Theme.BrassMid : Hoi4Theme.BorderSteel);

            Hoi4Icons.DrawIcon(g, new Rectangle(x + 6, y + 8, 20, 20), icon, accent);

            TextRenderer.DrawText(g, value, Hoi4Theme.FontTitle,
                new Rectangle(x + 28, y + 2, w - 32, 19), accent,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, label, Hoi4Theme.FontSmall,
                new Rectangle(x + 28, y + 20, w - 32, 15), Hoi4Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            return x + w;
        }

        private void DrawActiveFocusBanner(Graphics g, Rectangle rect)
        {
            _hitRects["active_focus"] = rect;
            bool hov = _hoveredKey == "active_focus";
            var active = _engine.GetFocus(_engine.State.ActiveFocusId);

            if (active is null)
            {
                Hoi4Theme.DrawBevelPanel(g, rect,
                    hov ? Color.FromArgb(72, 58, 28) : Color.FromArgb(50, 41, 22),
                    hov ? Color.FromArgb(48, 38, 18) : Color.FromArgb(30, 26, 15),
                    Hoi4Theme.BrassMid, goldTrim: true);

                Hoi4Icons.DrawEmblemBadge(g, new Rectangle(rect.X + 7, rect.Y + 7, 30, 30), IconKind.Star, Hoi4Theme.BrassBright, goldRim: true);
                TextRenderer.DrawText(g, "尚未选择国家焦点", Hoi4Theme.FontSmallBold,
                    new Rectangle(rect.X + 43, rect.Y + 5, rect.Width - 50, 17), Hoi4Theme.TextGold,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, "点击前往开启「学习一星期」国策", Hoi4Theme.FontSmall,
                    new Rectangle(rect.X + 43, rect.Y + 22, rect.Width - 50, 16), Hoi4Theme.TextSecondary,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                double total = Math.Max(1, active.DurationSeconds);
                double ratio = Math.Clamp(active.ElapsedSeconds / total, 0, 1);
                double remain = Math.Max(0, total - active.ElapsedSeconds);

                Hoi4Theme.DrawBevelPanel(g, rect,
                    hov ? Color.FromArgb(52, 66, 74) : Color.FromArgb(32, 42, 48),
                    hov ? Color.FromArgb(34, 44, 50) : Color.FromArgb(20, 27, 32),
                    Hoi4Theme.BrassMid, goldTrim: true);

                Hoi4Icons.DrawEmblemBadge(g, new Rectangle(rect.X + 7, rect.Y + 7, 30, 30), active.Icon, Hoi4Theme.BrassBright, goldRim: true);
                TextRenderer.DrawText(g, $"国策：{active.Title}", Hoi4Theme.FontSmallBold,
                    new Rectangle(rect.X + 43, rect.Y + 4, rect.Width - 52, 16), Hoi4Theme.TextGold,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                var barRect = new Rectangle(rect.X + 43, rect.Y + 23, rect.Width - 52, 14);
                Hoi4Theme.DrawProgressBar(g, barRect, ratio, Hoi4Theme.FocusBarStart, Hoi4Theme.FocusBarEnd,
                    $"{ratio:P0} · 剩 {GameEngine.FormatShortDuration(remain)}");
            }
        }

        private void DrawClockAndSpeed(Graphics g, Rectangle rect)
        {
            Hoi4Theme.DrawBevelPanel(g, rect,
                Color.FromArgb(28, 36, 42),
                Color.FromArgb(16, 21, 25),
                Hoi4Theme.BrassDark, goldTrim: false);

            string dateStr = DateTime.Now.ToString("yyyy年MM月dd日  HH:mm:ss");
            TextRenderer.DrawText(g, dateStr, Hoi4Theme.FontMono,
                new Rectangle(rect.X + 8, rect.Y + 3, rect.Width - 16, 17), Hoi4Theme.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // 4 Speed buttons (like HOI4 5-speed bars)
            (string Key, string Label, double Scale)[] speeds =
            [
                ("spd_1", "实时", 1.0),
                ("spd_60", "60x", 60.0),
                ("spd_3600", "1时/s", 3600.0),
                ("spd_86400", "1天/s", 86400.0)
            ];

            int bx = rect.X + 8;
            int by = rect.Y + 23;
            int bw = (rect.Width - 16 - 12) / 4;
            int bh = 16;

            foreach (var sp in speeds)
            {
                var r = new Rectangle(bx, by, bw, bh);
                _hitRects[sp.Key] = r;
                bool active = Math.Abs(_engine.State.TimeScale - sp.Scale) < 0.01;
                bool hov = _hoveredKey == sp.Key;

                using var fill = new SolidBrush(active
                    ? (sp.Scale <= 1.01 ? Color.FromArgb(46, 118, 68) : Color.FromArgb(156, 108, 34))
                    : (hov ? Color.FromArgb(54, 68, 76) : Color.FromArgb(30, 38, 44)));
                using var pen = new Pen(active ? Hoi4Theme.BrassBright : Hoi4Theme.BorderSteel, 1f);
                g.FillRectangle(fill, r);
                g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);

                TextRenderer.DrawText(g, sp.Label, Hoi4Theme.FontSmall, r,
                    active ? Color.White : Hoi4Theme.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                bx += bw + 4;
            }
        }

        private int DrawNavTab(Graphics g, string key, MainTab tab, int x, int y, int w, int h, IconKind icon, string label)
        {
            var rect = new Rectangle(x, y, w, h);
            _hitRects[key] = rect;
            bool selected = _activeTab == tab;
            bool hov = _hoveredKey == key;

            Hoi4Theme.DrawBevelPanel(g, rect,
                selected ? Color.FromArgb(78, 64, 34) : (hov ? Color.FromArgb(52, 64, 72) : Color.FromArgb(34, 43, 49)),
                selected ? Color.FromArgb(46, 38, 21) : (hov ? Color.FromArgb(36, 45, 51) : Color.FromArgb(24, 31, 36)),
                selected ? Hoi4Theme.BrassBright : Hoi4Theme.BorderSteel,
                goldTrim: selected);

            Hoi4Icons.DrawIcon(g, new Rectangle(x + 9, y + 7, 17, 17), icon,
                selected ? Hoi4Theme.BrassBright : Hoi4Theme.TextSecondary);

            TextRenderer.DrawText(g, label, selected ? Hoi4Theme.FontBodyBold : Hoi4Theme.FontBody,
                new Rectangle(x + 30, y, w - 34, h),
                selected ? Hoi4Theme.TextGold : Hoi4Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            return x + w;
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
                Invalidate();

                if (hit is not null && TryGetTooltip(hit, out var provider))
                {
                    Hoi4TooltipForm.ShowTooltip(this, provider, PointToScreen(e.Location));
                }
                else
                {
                    Hoi4TooltipForm.HideTooltip(this);
                }
            }
            else if (hit is not null)
            {
                Hoi4TooltipForm.UpdateCursor(this, PointToScreen(e.Location));
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoveredKey = null;
            Cursor = Cursors.Default;
            Hoi4TooltipForm.HideTooltip(this);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            foreach (var kv in _hitRects)
            {
                if (!kv.Value.Contains(e.Location)) continue;

                switch (kv.Key)
                {
                    case "tab_decisions":
                        Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
                        ActiveTab = MainTab.Decisions;
                        TabSelected?.Invoke(MainTab.Decisions);
                        return;
                    case "tab_focus":
                        Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
                        ActiveTab = MainTab.FocusTree;
                        TabSelected?.Invoke(MainTab.FocusTree);
                        return;
                    case "tab_chronicle":
                        Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
                        ActiveTab = MainTab.Chronicle;
                        TabSelected?.Invoke(MainTab.Chronicle);
                        return;
                    case "active_focus":
                        Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
                        ActiveTab = MainTab.FocusTree;
                        FocusBannerClicked?.Invoke();
                        return;
                    case "btn_sfx":
                        _engine.State.EnableSoundEffects = !_engine.State.EnableSoundEffects;
                        Hoi4SoundService.Enabled = _engine.State.EnableSoundEffects;
                        if (Hoi4SoundService.Enabled)
                        {
                            Hoi4SoundService.Play(Hoi4Sfx.DecisionComplete);
                        }
                        var prefs = StorageService.LoadPreferences();
                        prefs.EnableSoundEffects = _engine.State.EnableSoundEffects;
                        StorageService.SavePreferences(prefs);
                        StorageService.Save(_engine.State);
                        Invalidate();
                        return;
                    case "nation":
                    case "btn_country_select":
                        Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
                        Hoi4TooltipForm.HideTooltip(this);
                        CountrySelectRequested?.Invoke();
                        return;
                    case "spd_1":
                        SetSpeed(1.0);
                        return;
                    case "spd_60":
                        SetSpeed(60.0);
                        return;
                    case "spd_3600":
                        SetSpeed(3600.0);
                        return;
                    case "spd_86400":
                        SetSpeed(86400.0);
                        return;
                }
            }
        }

        private void SetSpeed(double scale)
        {
            Hoi4SoundService.Play(Hoi4Sfx.UiClick);
            _engine.State.TimeScale = scale;
            StorageService.Save(_engine.State);
            Invalidate();
        }

        private bool TryGetTooltip(string key, out Func<Hoi4TooltipData?> provider)
        {
            switch (key)
            {
                case "pp":
                    provider = () => new Hoi4TooltipData
                    {
                        Title = "政治点数 (Political Power)",
                        BadgeText = $"{(int)_engine.State.PoliticalPower}",
                        BadgeColor = Hoi4Theme.TextGold,
                        Icon = IconKind.Star,
                        Sections =
                        [
                            new TooltipSection
                            {
                                Header = "当前修正与来源：",
                                Lines =
                                [
                                    new TooltipLine { Text = $"每日基础自然增长：+2.0 / 天", Color = Hoi4Theme.TextGreen },
                                    new TooltipLine { Text = $"国家精神效率加成：+{_engine.TotalPoliticalPowerBonusPercent:0.#}%", Color = Hoi4Theme.BrassBright },
                                    new TooltipLine { Text = "完成待办决议与国家焦点可获得大量政治点数。", Color = Hoi4Theme.TextSecondary }
                                ]
                            }
                        ],
                        FlavorText = "政治点数代表你的意志力与行动资本，可用于颁布需要消耗点数的特殊高阶决议。"
                    };
                    return true;

                case "stab":
                    provider = () => new Hoi4TooltipData
                    {
                        Title = "自律稳定度 (Stability)",
                        BadgeText = $"{_engine.State.Stability:0.#}%",
                        BadgeColor = Hoi4Theme.TextCyan,
                        Icon = IconKind.Shield,
                        FlavorText = "按时完成待办决议和限时倒计时任务将提升自律稳定度；限时任务逾期未完成则会降低稳定度。"
                    };
                    return true;

                case "morale":
                    provider = () => new Hoi4TooltipData
                    {
                        Title = "专注斗志 (Focus Morale)",
                        BadgeText = $"{_engine.State.FocusMorale:0.#}%",
                        BadgeColor = Hoi4Theme.TextAmber,
                        Icon = IconKind.Flame,
                        FlavorText = "衡量你当前投入学习与攻坚任务的热情。连续完成番茄钟专注与国家焦点会显著提振斗志！"
                    };
                    return true;

                case "done":
                    provider = () => new Hoi4TooltipData
                    {
                        Title = "已完成决议统计",
                        BadgeText = $"共 {_engine.State.TotalCompletedDecisions} 次",
                        BadgeColor = Hoi4Theme.TextGreen,
                        Icon = IconKind.CheckList,
                        Sections =
                        [
                            new TooltipSection
                            {
                                Header = "战绩概览：",
                                Lines =
                                [
                                    new TooltipLine { Text = $"累计完成决议：{_engine.State.TotalCompletedDecisions} 项", Color = Hoi4Theme.TextGreen },
                                    new TooltipLine { Text = $"已完成国策：{_engine.State.Focuses.Count(f => f.IsCompleted)} / {_engine.State.Focuses.Count}", Color = Hoi4Theme.TextGold },
                                    new TooltipLine { Text = $"逾期超时任务：{_engine.State.TotalFailedMissions} 项", Color = _engine.State.TotalFailedMissions > 0 ? Hoi4Theme.TextRed : Hoi4Theme.TextSecondary }
                                ]
                            }
                        ]
                    };
                    return true;

                case "active_focus":
                    provider = () =>
                    {
                        var f = _engine.GetFocus(_engine.State.ActiveFocusId);
                        if (f is not null) return Hoi4TooltipBuilder.BuildFocusTooltip(_engine, f);
                        return new Hoi4TooltipData
                        {
                            Title = "当前未选择国家焦点",
                            BadgeText = "空闲",
                            BadgeColor = Hoi4Theme.TextAmber,
                            Icon = IconKind.Star,
                            FlavorText = "点击此处打开国家焦点树，推荐开启默认国策「学习一星期」或快速体验「启动今日动员」！"
                        };
                    };
                    return true;

                case "spd_1":
                case "spd_60":
                case "spd_3600":
                case "spd_86400":
                    provider = () => new Hoi4TooltipData
                    {
                        Title = "时间流速控制器 (仿 HOI4 五速条)",
                        BadgeText = _engine.State.TimeScale <= 1.01 ? "真实时间" : $"{_engine.State.TimeScale:0}x",
                        BadgeColor = Hoi4Theme.BrassBright,
                        Icon = IconKind.Clock,
                        Sections =
                        [
                            new TooltipSection
                            {
                                Header = "档位说明：",
                                Lines =
                                [
                                    new TooltipLine { Text = "实时 (1x)：标准日常待办模式，按现实时间精确倒计时", Color = Hoi4Theme.TextGreen },
                                    new TooltipLine { Text = "60x / 1时/s / 1天/s：演示与测试加速模式，方便立即观察 7 天国策与限时倒计时效果", Color = Hoi4Theme.TextAmber }
                                ]
                            }
                        ]
                    };
                    return true;

                case "btn_sfx":
                    provider = () => new Hoi4TooltipData
                    {
                        Title = "钢四风格程序化音效系统",
                        BadgeText = _engine.State.EnableSoundEffects ? "已开启" : "已静音",
                        BadgeColor = _engine.State.EnableSoundEffects ? Hoi4Theme.TextGreen : Hoi4Theme.TextMuted,
                        Icon = IconKind.Flame,
                        FlavorText = "内置零外部依赖的 PCM 合成音效：涵盖机械按钮点击、卷宗切换、钢印颁布决议、任务完成勋章和弦、战鼓启动国策与铜管号角国策完成音效。点击可随时开关。"
                    };
                    return true;

                case "nation":
                case "btn_country_select":
                    provider = () => new Hoi4TooltipData
                    {
                        Title = $"当前国家：{_engine.State.NationName}",
                        BadgeText = "点击切换国家",
                        BadgeColor = Hoi4Theme.BrassBright,
                        Icon = IconKind.Flag,
                        StatusBannerText = $"{_engine.State.LeaderTitle}  ·  {_engine.State.IdeologyName}",
                        StatusBannerColor = Hoi4Theme.TextCyan,
                        FlavorText = string.IsNullOrWhiteSpace(_engine.State.CountryLore)
                            ? "点击返回仿《钢铁雄心4》国家与剧本选择界面。当前国家的国策与倒计时进度将自动保存！"
                            : _engine.State.CountryLore,
                        FooterHint = "左键点击：自动保存并返回国家选择大屏（原版国家 / 专升本国家 / 自定义国家）"
                    };
                    return true;

                default:
                    provider = () => null;
                    return false;
            }
        }
    }
}
