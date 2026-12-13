using HOI4TodoList.Models;

namespace HOI4TodoList.Services
{
    public static class DefaultDataFactory
    {
        public static AppState CreateBuiltInNation(string nationId) =>
            nationId == StorageService.ShandongZsbNationId
                ? CreateShandongZsbNation()
                : CreateGeneralNation();

        public static AppState CreateShandongZsbNation()
        {
            var now = DateTime.Now;
            var state = new AppState
            {
                PresetVersion = 4,
                NationId = StorageService.ShandongZsbNationId,
                IsBuiltInNation = true,
                FlagStyle = NationFlagStyle.MedicalGold,
                NationName = "齐鲁护理升本兵团",
                LeaderTitle = "2026级护理大一总指挥部",
                IdeologyName = "补短扬长主义 · 医学类(101101)",
                ScenarioTag = "2026–2029 · 山东统招专升本战役",
                CountryLore = "2026级大一新生已提前吹响山东统招专升本号角！坐拥英语与计算机双优基本盘（200分底盘稳固），但《高等数学Ⅱ》仍是亟待攻克的战略短板。自12月14日起执行「每日1小时：必学40m高数Ⅱ + 20m语/英/计轮换」铁律，并在保校荐与冲公办的互斥路线间做出抉择！",
                EnableDailyZsbRotation = true,
                StudyStartDate = new DateTime(2026, 12, 14),
                PoliticalPower = 65,
                Stability = 74.0,
                FocusMorale = 70.0,
                ShowLockedFocusDecisions = true,
                EnableEventPopups = true,
                EnableSoundEffects = true,
                TimeScale = 1.0,
                LastSavedUtc = DateTime.UtcNow
            };

            // ==================== 1. NATIONAL FOCUSES (山东护理专升本专属国策树 + 互斥路线) ====================
            state.Focuses.AddRange(
            [
                new NationalFocus
                {
                    Id = "focus_zsb_init",
                    Title = "2026级护理升本立项",
                    Description = "确立山东统招专升本医学类（101101 护理学）总战略：统考四门公共课（高等数学Ⅱ、大学语文、英语、计算机，各100分共400分）。发挥英语与计算机双优长板，重点集中火力攻克短板《高等数学Ⅱ》！（耗时仅15秒，可立即启动体验国策号角音效与解锁机制）",
                    Icon = IconKind.Flag,
                    GridColumn = 0,
                    GridRow = 0,
                    DurationSeconds = 15,
                    RewardPoliticalPower = 30,
                    RewardStability = 4.0,
                    RewardFocusMorale = 5.0,
                    GrantSpiritName = "白衣升本志",
                    GrantSpiritDescription = "2026级大一提早觉醒布局专升本，时间复利优势巨大，所有决议政治点数 +5%。",
                    GrantSpiritPpBonusPercent = 5,
                    CustomEffectNote = "开启限时任务：「建立高数Ⅱ错题本与公式卡」"
                },
                new NationalFocus
                {
                    Id = "focus_study_week",
                    Title = "学习一星期：专升本启航",
                    Description = "从明天（12月14日）起正式执行「每日1小时专升本铁律」：每天必学 40 分钟《高等数学Ⅱ》，其余 20 分钟按「大学语文 → 英语 → 计算机」三科轮流推进！启动后立即开启首周行动方案。（支持真实7天计时，也可每天学完后点击右侧「每日打卡推进 +1天」）",
                    Icon = IconKind.Book,
                    GridColumn = 2,
                    GridRow = 0,
                    DurationSeconds = 7 * 86400,
                    RewardPoliticalPower = 100,
                    RewardStability = 8.0,
                    RewardFocusMorale = 10.0,
                    GrantSpiritName = "每日一小时铁律",
                    GrantSpiritDescription = "首周 7 小时专升本习惯养成，高数二不再畏难，政治点数获取 +15%。",
                    GrantSpiritPpBonusPercent = 15,
                    CustomEffectNote = "开始即开启「首周破冰 · 学习一星期行动方案」分类；完成后解锁首周复盘决议"
                },
                new NationalFocus
                {
                    Id = "focus_route_steady",
                    Title = "稳扎稳打 · 保校荐筑基流",
                    Description = "【大一战略互斥路线 A】兼顾护理专科核心课（解剖学、生理学、护理学基础），确保综合素质测评稳居专业前 60% 拿稳山东专升本「校荐生」资格，同时零基础慢啃高数Ⅱ基本概念。（与右侧「公办高分强攻流」互斥！）",
                    Icon = IconKind.Shield,
                    GridColumn = 1,
                    GridRow = 1,
                    DurationSeconds = 7 * 86400,
                    PrerequisiteIds = ["focus_study_week"],
                    MutuallyExclusiveIds = ["focus_route_rush"],
                    RewardPoliticalPower = 80,
                    RewardStability = 12.0,
                    RewardFocusMorale = 6.0,
                    GrantSpiritName = "校荐稳拿",
                    GrantSpiritDescription = "护理专业课绩点与专升本公共课双线稳健推进，政治点数获取 +10%。",
                    GrantSpiritPpBonusPercent = 10,
                    CustomEffectNote = "开启护理大一决议：「护理专业课保综测前60%（稳拿校荐资格）」"
                },
                new NationalFocus
                {
                    Id = "focus_route_rush",
                    Title = "破釜沉舟 · 公办高分强攻",
                    Description = "【大一战略互斥路线 B】直接瞄准山东护理学公办本科高分线（如济宁医学院、德州学院等目标），除每日1小时外周末主动加练高数Ⅱ计算题，以高强度题海快速补齐数学短板！（与左侧「保校荐筑基流」互斥！）",
                    Icon = IconKind.Sword,
                    GridColumn = 3,
                    GridRow = 1,
                    DurationSeconds = 7 * 86400,
                    PrerequisiteIds = ["focus_study_week"],
                    MutuallyExclusiveIds = ["focus_route_steady"],
                    RewardPoliticalPower = 90,
                    RewardStability = 4.0,
                    RewardFocusMorale = 15.0,
                    GrantSpiritName = "公办冲锋号",
                    GrantSpiritDescription = "高强度攻坚高数二计算大题，冲刺公办护理院校，政治点数获取 +18%。",
                    GrantSpiritPpBonusPercent = 18,
                    CustomEffectNote = "开启强化决议：「周末高数Ⅱ计算题加练 45 分钟」"
                },
                new NationalFocus
                {
                    Id = "focus_math2_part1",
                    Title = "高数Ⅱ上篇：极限与一元微积分",
                    Description = "集中攻克山东《高等数学Ⅱ》最新考纲前三大核心模块：函数极限与连续（两个重要极限、等价无穷小）、一元函数微分学（求导法则、洛必达、单调性与极值拐点）、一元函数积分学（换元法、分部积分、定积分求面积体积）。",
                    Icon = IconKind.Compass,
                    GridColumn = 1,
                    GridRow = 2,
                    DurationSeconds = 14 * 86400,
                    PrerequisiteIds = ["focus_route_steady", "focus_route_rush"],
                    RequireAnyPrerequisite = true,
                    RewardPoliticalPower = 120,
                    RewardStability = 8.0,
                    RewardFocusMorale = 10.0,
                    GrantSpiritName = "一元微积分破壁",
                    GrantSpiritDescription = "高数Ⅱ占比最高的一元微积分计算已融会贯通，政治点数获取 +12%。",
                    GrantSpiritPpBonusPercent = 12,
                    CustomEffectNote = "开始即开启高数Ⅱ考纲「模块二：一元微分学」与「模块三：一元积分学」通关决议"
                },
                new NationalFocus
                {
                    Id = "focus_math2_part2",
                    Title = "高数Ⅱ下篇：多元与常微分方程",
                    Description = "精准拿下山东《高等数学Ⅱ》考纲后两大模块：多元函数微积分（偏导数、全微分、直角坐标系下二重积分）与常微分方程（可分离变量、齐次、一阶线性、二阶常系数齐次）。严守数二考纲，不浪费精力在空间解析几何与无穷级数超纲题！",
                    Icon = IconKind.Gear,
                    GridColumn = 3,
                    GridRow = 2,
                    DurationSeconds = 14 * 86400,
                    PrerequisiteIds = ["focus_route_steady", "focus_route_rush"],
                    RequireAnyPrerequisite = true,
                    RewardPoliticalPower = 120,
                    RewardStability = 8.0,
                    RewardFocusMorale = 10.0,
                    GrantSpiritName = "数二考纲全通",
                    GrantSpiritDescription = "完整刷通山东高数Ⅱ五大模块考纲，数学从短板变为提分利器，政治点数 +12%。",
                    GrantSpiritPpBonusPercent = 12,
                    CustomEffectNote = "开始即开启高数Ⅱ考纲「模块四：多元微积分」与「模块五：常微分方程」通关决议"
                },
                new NationalFocus
                {
                    Id = "focus_zsb_master",
                    Title = "高数逆袭 · 四科剑指330+",
                    Description = "高数Ⅱ考纲五大模块全部吃透，配合英语+计算机双强项冲击 175+、大学语文稳拿 75+，在大二/大三总复习前便建立压倒性先发优势，剑指山东护理本科上岸！",
                    Icon = IconKind.Medal,
                    GridColumn = 2,
                    GridRow = 3,
                    DurationSeconds = 7 * 86400,
                    PrerequisiteIds = ["focus_math2_part1", "focus_math2_part2"],
                    RequireAnyPrerequisite = false,
                    RewardPoliticalPower = 200,
                    RewardStability = 15.0,
                    RewardFocusMorale = 15.0,
                    GrantSpiritName = "齐鲁升本先锋",
                    GrantSpiritDescription = "四科均衡无短板，具备冲击山东公办护理本科院校的绝对实力，政治点数 +25%。",
                    GrantSpiritPpBonusPercent = 25,
                    CustomEffectNote = "开启终极决议：「山东专升本四科全真模拟联考」"
                }
            ]);

            // ==================== 2. DECISION CATEGORIES ====================
            state.Categories.AddRange(
            [
                new DecisionCategory
                {
                    Id = "cat_daily_zsb",
                    Name = "每日1小时 · 山东专升本双科铁律",
                    Description = "每天总计学习 1 小时：40分钟必学短板《高等数学Ⅱ》 + 20分钟按日轮换「大学语文 / 英语 / 计算机」。完成下方单科计时会自动勾选每日总令条件！",
                    Icon = IconKind.Clock,
                    Tone = AccentTone.Gold,
                    SortOrder = 0,
                    IsExpanded = true,
                    IsPinned = true
                },
                new DecisionCategory
                {
                    Id = "cat_math2_syllabus",
                    Name = "山东《高等数学Ⅱ》最新考纲 · 五大模块突破",
                    Description = "严格对照山东省教育招生考试院《高等数学Ⅱ》最新考纲拆解（医学/护理适用，剔除数一超纲的空间解析几何与无穷级数）。",
                    Icon = IconKind.Target,
                    Tone = AccentTone.Crimson,
                    SortOrder = 1,
                    IsExpanded = true
                },
                new DecisionCategory
                {
                    Id = "cat_study_week",
                    Name = "首周破冰 · 学习一星期行动方案",
                    Description = "由国策「学习一星期：专升本启航」开启的首周配套任务，助你从明天起稳稳跑通第一周节奏。",
                    Icon = IconKind.Book,
                    Tone = AccentTone.RoyalBlue,
                    SortOrder = 2,
                    IsExpanded = true,
                    RequiredFocusId = "focus_study_week",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted
                },
                new DecisionCategory
                {
                    Id = "cat_nursing_base",
                    Name = "2026级护理大一 · 校荐资格与备考基建",
                    Description = "兼顾护理专科专业课综测排名（保前60%校荐资格）与各阶段国策解锁的专项行动决议。",
                    Icon = IconKind.Shield,
                    Tone = AccentTone.Emerald,
                    SortOrder = 3,
                    IsExpanded = true
                }
            ]);

            // ==================== 3. DECISIONS ====================
            state.Decisions.AddRange(
            [
                // ---------- 分类1：每日1小时双科铁律 ----------
                new DecisionItem
                {
                    Id = "dec_daily_1h_total",
                    CategoryId = "cat_daily_zsb",
                    Title = "【每日总令】完成今日1小时「高数Ⅱ + 轮换副科」打卡",
                    Description = "【自然日同步决议】进度条实时对应今天距离 24:00 午夜还剩多少时间！完成下方 40 分钟《高等数学Ⅱ》与 20 分钟今日轮换副科后，两项条件会自动打勾；当日完成后保持已达成状态，次日 00:00 自动刷新！（注：12月14日正式启航前跨天不扣分）",
                    Icon = IconKind.Hourglass,
                    Type = DecisionType.TimedMission,
                    Status = DecisionStatus.InProgress,
                    DurationSeconds = 24 * 3600,
                    RemainingSeconds = Math.Max(60, (now.Date.AddDays(1) - now).TotalSeconds),
                    IsRepeatable = true,
                    SyncWithNaturalDay = true,
                    CalendarDayStamp = now.ToString("yyyy-MM-dd"),
                    CooldownSeconds = 0,
                    RewardPoliticalPower = 35,
                    RewardStability = 3.5,
                    RewardFocusMorale = 4.0,
                    PenaltyStability = 5.0,
                    PenaltyFocusMorale = 4.0,
                    SubjectRoleTag = "DAILY_1H_MISSION",
                    SubConditions =
                    [
                        new SubCondition { Text = "完成今日必学：《高等数学Ⅱ》基础与计算攻坚 (40分钟)", IsMet = false },
                        new SubCondition { Text = "完成今日轮换副科：大学语文 / 英语 / 计算机 三选一 (20分钟)", IsMet = false }
                    ],
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_daily_math2",
                    CategoryId = "cat_daily_zsb",
                    Title = "【每日必学·40分钟】高等数学Ⅱ · 考纲基础与计算攻坚",
                    Description = "数学基础薄弱更要日拱一卒！每天雷打不动专注 40 分钟：精看 1 个《高等数学Ⅱ》考纲知识点 + 亲手动笔算透 5~8 道基础计算题（极限/求导/积分/微分方程），完成后自动点亮每日总令第一项条件！",
                    Icon = IconKind.Target,
                    Type = DecisionType.ActiveTimed,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 40 * 60,
                    RemainingSeconds = 40 * 60,
                    IsRepeatable = true,
                    CooldownSeconds = 0,
                    RewardPoliticalPower = 25,
                    RewardStability = 2.0,
                    RewardFocusMorale = 3.0,
                    SubjectRoleTag = "MATH2_DAILY",
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_rot_chinese",
                    CategoryId = "cat_daily_zsb",
                    Title = "【轮换①·20分钟】大学语文 · 考纲文言文与文学常识/写作",
                    Description = "山东专升本《大学语文》重在平时积累：用 20 分钟精读考纲指定文言文参考篇目（《劝学》《谏逐客书》《师说》《陈情表》《前赤壁赋》《扁鹊见蔡桓公》《送东阳马生序》等）实词虚词翻译，或背记文学常识与应用文（通知/请示/函）格式。",
                    Icon = IconKind.Scroll,
                    Type = DecisionType.ActiveTimed,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 20 * 60,
                    RemainingSeconds = 20 * 60,
                    IsRepeatable = true,
                    CooldownSeconds = 0,
                    RewardPoliticalPower = 15,
                    RewardStability = 2.0,
                    RewardFocusMorale = 2.0,
                    SubjectRoleTag = "ROT_CHINESE",
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_rot_english",
                    CategoryId = "cat_daily_zsb",
                    Title = "【轮换②·20分钟】专升本英语 · 核心词汇语法与阅读保优",
                    Description = "你的优势拉分科目！山东统考英语不考听力：用 20 分钟高效复盘 30 个考纲词、刷 1 篇阅读理解或七选五，保持三大从句、非谓语动词、虚拟语气与英汉互译的高分手感。",
                    Icon = IconKind.Book,
                    Type = DecisionType.ActiveTimed,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 20 * 60,
                    RemainingSeconds = 20 * 60,
                    IsRepeatable = true,
                    CooldownSeconds = 0,
                    RewardPoliticalPower = 15,
                    RewardStability = 1.5,
                    RewardFocusMorale = 2.5,
                    SubjectRoleTag = "ROT_ENGLISH",
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_rot_computer",
                    CategoryId = "cat_daily_zsb",
                    Title = "【轮换③·20分钟】计算机 · Win10/Office2016 高频考点冲90+",
                    Description = "你的优势冲高分科目！紧扣山东专升本计算机考纲：用 20 分钟速刷 Windows 10、Word 2016 排版细节、Excel 常用函数（IF/SUMIF/VLOOKUP等）与数据筛选、PPT 母版、进制转换或网络信息安全真题考点。",
                    Icon = IconKind.Gear,
                    Type = DecisionType.ActiveTimed,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 20 * 60,
                    RemainingSeconds = 20 * 60,
                    IsRepeatable = true,
                    CooldownSeconds = 0,
                    RewardPoliticalPower = 15,
                    RewardStability = 1.5,
                    RewardFocusMorale = 2.5,
                    SubjectRoleTag = "ROT_COMP",
                    CreatedAt = now
                },

                // ---------- 分类2：山东《高等数学Ⅱ》最新考纲五大模块突破 ----------
                new DecisionItem
                {
                    Id = "dec_m2_mod1",
                    CategoryId = "cat_math2_syllabus",
                    Title = "高数Ⅱ模块一：函数、极限与连续（打牢地基第一站！）",
                    Description = "大一入门高数Ⅱ首战！重点掌握定义域求解、两个重要极限、等价无穷小替换求极限（必考高频计算题！）以及连续性与间断点类型判别。每学完一小节就在右侧打勾！",
                    Icon = IconKind.Bulb,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    RewardPoliticalPower = 60,
                    RewardStability = 5.0,
                    RewardFocusMorale = 6.0,
                    SubConditions =
                    [
                        new SubCondition { Text = "掌握函数定义域、复合函数、分段函数与基本初等函数图像" },
                        new SubCondition { Text = "熟练默写并运用【两个重要极限】与极限四则运算法则" },
                        new SubCondition { Text = "背熟常用【等价无穷小替换公式】并独立算对 15 道求极限题" },
                        new SubCondition { Text = "掌握函数连续性、第一/第二类间断点判别及零点定理应用" }
                    ],
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_m2_mod2",
                    CategoryId = "cat_math2_syllabus",
                    Title = "高数Ⅱ模块二：一元函数微分学（求导、洛必达与极值拐点）",
                    Description = "山东高数Ⅱ分值大户！由国策「高数Ⅱ上篇」开启：攻克各类函数求导法则、洛必达法则求未定式极限，以及利用导数求单调区间、极值最值与凹凸性拐点。",
                    Icon = IconKind.Lightning,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    RequiredFocusId = "focus_math2_part1",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 75,
                    RewardStability = 6.0,
                    RewardFocusMorale = 7.0,
                    SubConditions =
                    [
                        new SubCondition { Text = "熟记基本求导公式、切线法线方程及复合函数链式求导" },
                        new SubCondition { Text = "掌握隐函数求导、对数求导法、参数方程求导与高阶导数" },
                        new SubCondition { Text = "掌握罗尔定理、拉格朗日中值定理与【洛必达法则】求极限" },
                        new SubCondition { Text = "掌握单调性、极值/最值应用题及曲线凹凸性、拐点与渐近线" }
                    ],
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_m2_mod3",
                    CategoryId = "cat_math2_syllabus",
                    Title = "高数Ⅱ模块三：一元函数积分学（换元/分部积分与面积体积）",
                    Description = "微积分核心桥梁！由国策「高数Ⅱ上篇」开启：吃透不定积分第一/第二类换元法与分部积分法，熟练运用牛顿-莱布尼茨公式及定积分求平面图形面积、旋转体体积。",
                    Icon = IconKind.Compass,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    RequiredFocusId = "focus_math2_part1",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 80,
                    RewardStability = 6.0,
                    RewardFocusMorale = 8.0,
                    SubConditions =
                    [
                        new SubCondition { Text = "背熟基本积分公式表，掌握第一类凑微分与第二类换元积分法" },
                        new SubCondition { Text = "熟练运用【分部积分法】（反对幂指三口诀）与简单有理函数积分" },
                        new SubCondition { Text = "掌握定积分性质、变上限积分求导、牛顿-莱布尼茨公式与反常积分" },
                        new SubCondition { Text = "掌握定积分几何应用：求平面围成图形面积与旋转体体积" }
                    ],
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_m2_mod4",
                    CategoryId = "cat_math2_syllabus",
                    Title = "高数Ⅱ模块四：多元函数微积分（偏导全微分与直角坐标二重积分）",
                    Description = "由国策「高数Ⅱ下篇」开启：掌握二元函数偏导数、全微分、复合与隐函数偏导及条件极值，掌握直角坐标系下二重积分化累次积分计算（注：高数Ⅱ不要求复杂极坐标二重积分）。",
                    Icon = IconKind.Star,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    RequiredFocusId = "focus_math2_part2",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 75,
                    RewardStability = 6.0,
                    RewardFocusMorale = 7.0,
                    SubConditions =
                    [
                        new SubCondition { Text = "掌握一阶、二阶偏导数与全微分的计算方法" },
                        new SubCondition { Text = "掌握多元复合函数求导与隐函数求偏导公式" },
                        new SubCondition { Text = "掌握二元函数无条件极值与拉格朗日乘数法求条件极值" },
                        new SubCondition { Text = "掌握二重积分性质及【直角坐标系（X型/Y型区域）】累次积分计算" }
                    ],
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_m2_mod5",
                    CategoryId = "cat_math2_syllabus",
                    Title = "高数Ⅱ模块五：常微分方程（一阶线性与二阶常系数齐次）",
                    Description = "高数Ⅱ套路性最强、最容易拿满分的模块！记牢各类微分方程标准形式与通解公式即可稳稳拿分。",
                    Icon = IconKind.Flame,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    RequiredFocusId = "focus_math2_part2",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 70,
                    RewardStability = 6.0,
                    RewardFocusMorale = 7.0,
                    SubConditions =
                    [
                        new SubCondition { Text = "掌握可分离变量的微分方程与齐次微分方程换元解法" },
                        new SubCondition { Text = "背熟并练透【一阶线性微分方程】通解公式" },
                        new SubCondition { Text = "掌握【二阶常系数齐次线性微分方程】特征方程三种根的通解写法" }
                    ],
                    CreatedAt = now
                },

                // ---------- 分类3：首周破冰 · 学习一星期行动方案 ----------
                new DecisionItem
                {
                    Id = "dec_week1_schedule",
                    CategoryId = "cat_study_week",
                    Title = "明日启航：确认首周「高数Ⅱ + 语英计轮换」固定学习时段",
                    Description = "把每天 1 小时专升本时间固定在课表空档（例如晚自习前 19:00-20:00），准备好高数二网课/讲义与笔记本。",
                    Icon = IconKind.Calendar,
                    Type = DecisionType.TimedMission,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 24 * 3600,
                    RemainingSeconds = 24 * 3600,
                    RequiredFocusId = "focus_study_week",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 30,
                    RewardStability = 4.0,
                    RewardFocusMorale = 4.0,
                    PenaltyStability = 4.0,
                    SubConditions =
                    [
                        new SubCondition { Text = "结合大一护理课表选定每天雷打不动的 1 小时专升本专属时段" },
                        new SubCondition { Text = "备好《高等数学Ⅱ》教材/讲义与《大学语文》考纲文言文篇目表" }
                    ],
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_week1_quiz",
                    CategoryId = "cat_study_week",
                    Title = "首周高数Ⅱ验收：独立算对 15 道函数定义域与极限基础题",
                    Description = "检验首周每天 40 分钟高数Ⅱ的真实成效——不看答案独立完成 15 道基础计算题并订正错因！",
                    Icon = IconKind.CheckList,
                    Type = DecisionType.TimedMission,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 7 * 86400,
                    RemainingSeconds = 7 * 86400,
                    RequiredFocusId = "focus_study_week",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 50,
                    RewardStability = 5.0,
                    RewardFocusMorale = 6.0,
                    PenaltyStability = 5.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_week1_summary",
                    CategoryId = "cat_study_week",
                    Title = "提交首周 7 小时专升本学习复盘总结",
                    Description = "完成「学习一星期：专升本启航」国策后开启：回顾第一周高数Ⅱ吸收情况与语/英/计轮换节奏，微调下周计划！",
                    Icon = IconKind.Medal,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    RequiredFocusId = "focus_study_week",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusCompleted,
                    RewardPoliticalPower = 80,
                    RewardStability = 8.0,
                    RewardFocusMorale = 8.0,
                    CreatedAt = now
                },

                // ---------- 分类4：2026级护理大一 · 校荐资格与备考基建 ----------
                new DecisionItem
                {
                    Id = "dec_nursing_notebook",
                    CategoryId = "cat_nursing_base",
                    Title = "建立《高等数学Ⅱ》专属活页错题本与公式卡",
                    Description = "由国策「2026级护理升本立项」开启：数学基础弱最怕“听懂了但一做就错”，专门准备一本活页错题本记录典型极限/求导/积分计算错题！",
                    Icon = IconKind.Book,
                    Type = DecisionType.TimedMission,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 72 * 3600,
                    RemainingSeconds = 72 * 3600,
                    RequiredFocusId = "focus_zsb_init",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusCompleted,
                    RewardPoliticalPower = 35,
                    RewardStability = 4.0,
                    RewardFocusMorale = 4.0,
                    PenaltyStability = 3.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_nursing_gpa",
                    CategoryId = "cat_nursing_base",
                    Title = "护理专业课复习（解剖 / 生理 / 护基 · 保综测前60%拿校荐）",
                    Description = "由互斥路线「稳扎稳打 · 保校荐筑基流」开启：山东专升本获得本校「校荐生」资格需专科综合素质测评排名前 60%，大一期末认真备考护理核心课绝不挂科！",
                    Icon = IconKind.Shield,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    IsRepeatable = true,
                    CooldownSeconds = 3 * 86400,
                    RequiredFocusId = "focus_route_steady",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 30,
                    RewardStability = 6.0,
                    RewardFocusMorale = 3.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_math2_weekend_extra",
                    CategoryId = "cat_nursing_base",
                    Title = "周末高数Ⅱ计算题强化加练 45 分钟",
                    Description = "由互斥路线「破釜沉舟 · 公办高分强攻」开启：利用周末无课时间额外加练 45 分钟高数Ⅱ计算专题，加速追平数学分差！",
                    Icon = IconKind.Sword,
                    Type = DecisionType.ActiveTimed,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 45 * 60,
                    RemainingSeconds = 45 * 60,
                    IsRepeatable = true,
                    CooldownSeconds = 2 * 86400,
                    RequiredFocusId = "focus_route_rush",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 40,
                    RewardStability = 2.0,
                    RewardFocusMorale = 6.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_zsb_mock_exam",
                    CategoryId = "cat_nursing_base",
                    Title = "山东专升本四科全真限时模拟联考（高数Ⅱ/语/英/计）",
                    Description = "由终极国策「高数逆袭 · 四科剑指330+」开启：严格按照山东统考每科 120 分钟标准进行全真模考测验！",
                    Icon = IconKind.Star,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    IsRepeatable = true,
                    CooldownSeconds = 7 * 86400,
                    PoliticalPowerCost = 40,
                    RequiredFocusId = "focus_zsb_master",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusCompleted,
                    RewardPoliticalPower = 160,
                    RewardStability = 10.0,
                    RewardFocusMorale = 12.0,
                    CreatedAt = now
                }
            ]);

            // ==================== 4. INITIAL NATIONAL SPIRIT & LOG ====================
            state.Spirits.AddRange(
            [
                new NationalSpirit
                {
                    Id = "spirit_eng_comp_strong",
                    Name = "英计双优底盘",
                    Description = "英语与计算机基础较好，在山东专升本 400 分统考中自带 200 分稳固基本盘，可从容将每日主力时间倾斜给《高等数学Ⅱ》！",
                    Icon = IconKind.Lightning,
                    PoliticalPowerBonusPercent = 5,
                    AcquiredAt = now
                }
            ]);

            state.Logs.Add(new EventLogEntry
            {
                Timestamp = now,
                Title = "2026级山东护理专升本指挥部已部署",
                Detail = "明日（12月14日）正式开启每日1小时计划：每天必学40分钟《高等数学Ⅱ》，其余20分钟按「大学语文→英语→计算机」自动轮换推荐！可先前往「国家焦点树」开启「2026级护理升本立项」或「学习一星期：专升本启航」。",
                Severity = LogSeverity.Focus
            });

            return state;
        }

        /// <summary>
        /// 原版通用待办国家：自律联合阵线（默认「学习一星期」国策树 + 番茄钟 + 限时待办）
        /// </summary>
        public static AppState CreateGeneralNation()
        {
            var now = DateTime.Now;
            var state = new AppState
            {
                PresetVersion = 4,
                NationId = StorageService.GeneralNationId,
                IsBuiltInNation = true,
                FlagStyle = NationFlagStyle.CrimsonStar,
                NationName = "自律联合阵线",
                LeaderTitle = "最高规划委员会",
                IdeologyName = "均衡自律学派 · 通用效率路线",
                ScenarioTag = "标准剧本 · 日常待办与专注秩序",
                CountryLore = "面对繁杂的日常工作学习事务与拖延症威胁，自律联合阵线亟需重建秩序。通过启动核心国策「学习一星期」下发专项行动方案，结合25分钟番茄钟持续决议与紧急截止任务，稳步提升自律稳定度与执行效率。",
                EnableDailyZsbRotation = false,
                PoliticalPower = 60,
                Stability = 72.0,
                FocusMorale = 65.0,
                ShowLockedFocusDecisions = true,
                EnableEventPopups = true,
                EnableSoundEffects = true,
                TimeScale = 1.0,
                LastSavedUtc = DateTime.UtcNow
            };

            state.Focuses.AddRange(
            [
                new NationalFocus
                {
                    Id = "focus_quick_start",
                    Title = "启动今日动员",
                    Description = "迅速进入高效状态，梳理手头事务并部署短期行动方案。（此国策仅需 15 秒，方便快速体验国策完成号角音效与自动解锁决议机制！）",
                    Icon = IconKind.Flag,
                    GridColumn = 0,
                    GridRow = 0,
                    DurationSeconds = 15,
                    RewardPoliticalPower = 25,
                    RewardStability = 3.0,
                    RewardFocusMorale = 4.0,
                    GrantSpiritName = "迅速响应",
                    GrantSpiritDescription = "进入行动状态的速度显著提升，所有决议获得的政治点数 +5%。",
                    GrantSpiritPpBonusPercent = 5,
                    CustomEffectNote = "开启决议：「制定明日优先行动清单」"
                },
                new NationalFocus
                {
                    Id = "focus_study_week",
                    Title = "学习一星期",
                    Description = "制定为期七天的系统化学习攻坚计划。启动本国策后，将立即开启「学习一星期 · 行动方案」系列决议与限时倒计时任务；完成七天坚持后将获得丰厚奖励与永久国家精神。（支持实时 7 天倒计时，也可点击右侧「打卡推进 +1天」）",
                    Icon = IconKind.Book,
                    GridColumn = 2,
                    GridRow = 0,
                    DurationSeconds = 7 * 86400,
                    RewardPoliticalPower = 100,
                    RewardStability = 8.0,
                    RewardFocusMorale = 10.0,
                    GrantSpiritName = "渐入佳境",
                    GrantSpiritDescription = "连续一周的深度学习重塑了专注习惯，所有决议获得的政治点数 +15%。",
                    GrantSpiritPpBonusPercent = 15,
                    CustomEffectNote = "开始国策即开启「学习一星期 · 行动方案」决议分类；完成后解锁「一周学习成果总复盘」"
                },
                new NationalFocus
                {
                    Id = "focus_deep_practice",
                    Title = "实战项目突破",
                    Description = "纸上得来终觉浅，将一周所学转化为可运行的真实代码或作品，完成关键能力跃迁。",
                    Icon = IconKind.Factory,
                    GridColumn = 1,
                    GridRow = 1,
                    DurationSeconds = 3 * 86400,
                    PrerequisiteIds = ["focus_study_week"],
                    RewardPoliticalPower = 75,
                    RewardStability = 5.0,
                    RewardFocusMorale = 8.0,
                    GrantSpiritName = "知行合一",
                    GrantSpiritDescription = "通过项目实战巩固知识体系，政治点数获取 +10%。",
                    GrantSpiritPpBonusPercent = 10,
                    CustomEffectNote = "开启限时任务：「完成阶段性实战 Demo」"
                },
                new NationalFocus
                {
                    Id = "focus_healthy_routine",
                    Title = "钢铁作息纪律",
                    Description = "长期冲刺离不开稳定的精力供给。规范睡眠与晨间节奏，建立可持续的高效生物钟。",
                    Icon = IconKind.Shield,
                    GridColumn = 3,
                    GridRow = 1,
                    DurationSeconds = 3 * 86400,
                    PrerequisiteIds = ["focus_study_week"],
                    RewardPoliticalPower = 75,
                    RewardStability = 10.0,
                    RewardFocusMorale = 5.0,
                    GrantSpiritName = "规律作息",
                    GrantSpiritDescription = "充沛的精力使计划执行更稳定，政治点数获取 +10%。",
                    GrantSpiritPpBonusPercent = 10,
                    CustomEffectNote = "开启决议：「23:30 前完成晚间收尾与熄灯」"
                },
                new NationalFocus
                {
                    Id = "focus_master_discipline",
                    Title = "自律最高纲领",
                    Description = "学习力与执行力融会贯通，进入长期复利成长轨道。完成前置任意一条进阶路线即可开启。",
                    Icon = IconKind.Medal,
                    GridColumn = 2,
                    GridRow = 2,
                    DurationSeconds = 5 * 86400,
                    PrerequisiteIds = ["focus_deep_practice", "focus_healthy_routine"],
                    RequireAnyPrerequisite = true,
                    RewardPoliticalPower = 150,
                    RewardStability = 12.0,
                    RewardFocusMorale = 12.0,
                    GrantSpiritName = "自律司令部",
                    GrantSpiritDescription = "最高效的个人执行体系已然成型，政治点数获取 +20%。",
                    GrantSpiritPpBonusPercent = 20,
                    CustomEffectNote = "开启决议：「召开月度战略总结大会」"
                }
            ]);

            state.Categories.AddRange(
            [
                new DecisionCategory
                {
                    Id = "cat_urgent",
                    Name = "紧急限时任务",
                    Description = "必须在倒计时归零前完成的关键截止事项。超时将导致自律稳定度下降！",
                    Icon = IconKind.Hourglass,
                    Tone = AccentTone.Crimson,
                    SortOrder = 0,
                    IsExpanded = true,
                    IsPinned = true
                },
                new DecisionCategory
                {
                    Id = "cat_daily",
                    Name = "日常代办决议",
                    Description = "每日可执行的常规待办与专注计时任务，稳步积累政治点数与自律状态。",
                    Icon = IconKind.CheckList,
                    Tone = AccentTone.Steel,
                    SortOrder = 1,
                    IsExpanded = true
                },
                new DecisionCategory
                {
                    Id = "cat_study_week",
                    Name = "学习一星期 · 行动方案",
                    Description = "由国策「学习一星期」开启的专属学习任务线，助你按节奏完成七天学习挑战。",
                    Icon = IconKind.Book,
                    Tone = AccentTone.Gold,
                    SortOrder = 2,
                    IsExpanded = true,
                    RequiredFocusId = "focus_study_week",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted
                },
                new DecisionCategory
                {
                    Id = "cat_strategic",
                    Name = "国策专属战略决议",
                    Description = "随着各类国家焦点的推进与完成而逐步解锁的高价值专项决议。",
                    Icon = IconKind.Flag,
                    Tone = AccentTone.RoyalBlue,
                    SortOrder = 3,
                    IsExpanded = true
                }
            ]);

            state.Decisions.AddRange(
            [
                new DecisionItem
                {
                    Id = "dec_urgent_plan",
                    CategoryId = "cat_urgent",
                    Title = "整理今日核心待办清单",
                    Description = "梳理今天必须攻克的核心目标并排定优先级。点击左侧选中此决议可勾选完成条件，全部满足后点击右侧按钮完成任务。",
                    Icon = IconKind.Target,
                    Type = DecisionType.TimedMission,
                    Status = DecisionStatus.InProgress,
                    DurationSeconds = 24 * 3600,
                    RemainingSeconds = 23 * 3600 + 42 * 60,
                    RewardPoliticalPower = 25,
                    RewardStability = 3.0,
                    RewardFocusMorale = 3.0,
                    PenaltyStability = 5.0,
                    PenaltyFocusMorale = 3.0,
                    SubConditions =
                    [
                        new SubCondition { Text = "列出今日最重要的 3 项核心任务" },
                        new SubCondition { Text = "确认每个任务的预计耗时与截止节点" }
                    ],
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_urgent_inbox",
                    CategoryId = "cat_urgent",
                    Title = "清理积压消息与工作桌面",
                    Description = "快速回复重要留言、归档散落文件，消除环境干扰以便投入深度工作。",
                    Icon = IconKind.Hourglass,
                    Type = DecisionType.TimedMission,
                    Status = DecisionStatus.InProgress,
                    DurationSeconds = 6 * 3600,
                    RemainingSeconds = 5 * 3600 + 18 * 60,
                    RewardPoliticalPower = 15,
                    RewardStability = 2.0,
                    RewardFocusMorale = 2.0,
                    PenaltyStability = 3.0,
                    PenaltyFocusMorale = 2.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_daily_pomodoro",
                    CategoryId = "cat_daily",
                    Title = "深度专注 25 分钟 (番茄钟)",
                    Description = "屏蔽手机通知与无关网页，全力投入单一核心任务 25 分钟。倒计时结束自动结算奖励！",
                    Icon = IconKind.Clock,
                    Type = DecisionType.ActiveTimed,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 25 * 60,
                    RemainingSeconds = 25 * 60,
                    IsRepeatable = true,
                    RewardPoliticalPower = 20,
                    RewardStability = 1.5,
                    RewardFocusMorale = 3.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_daily_reading",
                    CategoryId = "cat_daily",
                    Title = "精读一篇技术/专业文章",
                    Description = "挑选一篇高质量技术文档或行业文章并提炼关键要点，保持持续输入。",
                    Icon = IconKind.Book,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    IsRepeatable = true,
                    CooldownSeconds = 12 * 3600,
                    RewardPoliticalPower = 15,
                    RewardStability = 2.0,
                    RewardFocusMorale = 2.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_daily_exercise",
                    CategoryId = "cat_daily",
                    Title = "体能恢复锻炼 30 分钟",
                    Description = "慢跑、力量训练或拉伸放松 30 分钟，维持大脑清醒与长期耐力。",
                    Icon = IconKind.Flame,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    IsRepeatable = true,
                    CooldownSeconds = 18 * 3600,
                    RewardPoliticalPower = 15,
                    RewardStability = 4.0,
                    RewardFocusMorale = 3.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_study_outline",
                    CategoryId = "cat_study_week",
                    Title = "制定本周学习大纲与资源表",
                    Description = "明确接下来 7 天每天要攻克的知识点与输出目标，避免盲目学习。",
                    Icon = IconKind.Scroll,
                    Type = DecisionType.TimedMission,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 24 * 3600,
                    RemainingSeconds = 24 * 3600,
                    RequiredFocusId = "focus_study_week",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 30,
                    RewardStability = 3.0,
                    RewardFocusMorale = 4.0,
                    PenaltyStability = 5.0,
                    PenaltyFocusMorale = 4.0,
                    SubConditions =
                    [
                        new SubCondition { Text = "确定本周核心学习主题与 7 日拆解" },
                        new SubCondition { Text = "准备好教材、文档或代码练习仓库" }
                    ],
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_study_session",
                    CategoryId = "cat_study_week",
                    Title = "每日沉浸学习 60 分钟",
                    Description = "启动 1 小时深度自习倒计时，完成当天的核心章节阅读与笔记整理。每日可重复执行。",
                    Icon = IconKind.Bulb,
                    Type = DecisionType.ActiveTimed,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 60 * 60,
                    RemainingSeconds = 60 * 60,
                    IsRepeatable = true,
                    CooldownSeconds = 4 * 3600,
                    RequiredFocusId = "focus_study_week",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 35,
                    RewardStability = 2.5,
                    RewardFocusMorale = 4.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_study_midcheck",
                    CategoryId = "cat_study_week",
                    Title = "中期自测与错题复盘",
                    Description = "在学习周中段检验掌握情况，输出知识思维导图或完成阶段练习题。",
                    Icon = IconKind.Compass,
                    Type = DecisionType.TimedMission,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 4 * 86400,
                    RemainingSeconds = 4 * 86400,
                    RequiredFocusId = "focus_study_week",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusStartedOrCompleted,
                    RewardPoliticalPower = 40,
                    RewardStability = 4.0,
                    RewardFocusMorale = 5.0,
                    PenaltyStability = 6.0,
                    PenaltyFocusMorale = 4.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_study_final_report",
                    CategoryId = "cat_study_week",
                    Title = "提交一周学习成果总复盘",
                    Description = "完成「学习一星期」国策后的收官决议：回顾七天成果，总结方法论并规划下一阶段目标。",
                    Icon = IconKind.Medal,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    RequiredFocusId = "focus_study_week",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusCompleted,
                    RewardPoliticalPower = 80,
                    RewardStability = 8.0,
                    RewardFocusMorale = 8.0,
                    SubConditions = [new SubCondition { Text = "撰写本周学习总结笔记" }],
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_strat_tomorrow",
                    CategoryId = "cat_strategic",
                    Title = "制定明日优先行动清单",
                    Description = "由国策「启动今日动员」解锁：提前排布明日前三项任务，次日清晨无缝进入状态。",
                    Icon = IconKind.Calendar,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    IsRepeatable = true,
                    CooldownSeconds = 20 * 3600,
                    RequiredFocusId = "focus_quick_start",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusCompleted,
                    RewardPoliticalPower = 20,
                    RewardStability = 2.0,
                    RewardFocusMorale = 3.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_strat_demo",
                    CategoryId = "cat_strategic",
                    Title = "完成阶段性实战 Demo",
                    Description = "由国策「实战项目突破」开启的 72 小时限时实战攻坚决议，独立产出可演示的阶段成果！",
                    Icon = IconKind.Gear,
                    Type = DecisionType.TimedMission,
                    Status = DecisionStatus.Available,
                    DurationSeconds = 72 * 3600,
                    RemainingSeconds = 72 * 3600,
                    RequiredFocusId = "focus_deep_practice",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusCompleted,
                    RewardPoliticalPower = 90,
                    RewardStability = 8.0,
                    RewardFocusMorale = 10.0,
                    PenaltyStability = 6.0,
                    PenaltyFocusMorale = 5.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_strat_sleep",
                    CategoryId = "cat_strategic",
                    Title = "23:30 前完成晚间收尾与熄灯",
                    Description = "由国策「钢铁作息纪律」开启：准点关闭屏幕、保证充足睡眠。",
                    Icon = IconKind.Shield,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    IsRepeatable = true,
                    CooldownSeconds = 20 * 3600,
                    RequiredFocusId = "focus_healthy_routine",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusCompleted,
                    RewardPoliticalPower = 25,
                    RewardStability = 5.0,
                    RewardFocusMorale = 3.0,
                    CreatedAt = now
                },
                new DecisionItem
                {
                    Id = "dec_strat_monthly",
                    CategoryId = "cat_strategic",
                    Title = "召开月度战略总结大会",
                    Description = "由终极国策「自律最高纲领」开启：复盘本月所有里程碑与核心成长指标。",
                    Icon = IconKind.Star,
                    Type = DecisionType.Standard,
                    Status = DecisionStatus.Available,
                    PoliticalPowerCost = 50,
                    RequiredFocusId = "focus_master_discipline",
                    FocusUnlockTiming = FocusUnlockTiming.OnFocusCompleted,
                    RewardPoliticalPower = 200,
                    RewardStability = 15.0,
                    RewardFocusMorale = 15.0,
                    CreatedAt = now
                }
            ]);

            state.Spirits.Add(new NationalSpirit
            {
                Id = "spirit_init",
                Name = "整装待发",
                Description = "新的待办战略周期已开启。保持规律执行决议并推进国家焦点！",
                Icon = IconKind.Flag,
                PoliticalPowerBonusPercent = 0,
                AcquiredAt = now
            });

            state.Logs.Add(new EventLogEntry
            {
                Timestamp = now,
                Title = "自律联合阵线指挥部已就绪",
                Detail = "欢迎进入原版通用国家！每个国家拥有完全独立的存档文件，随时可点击左上角军旗或「切换国家」返回国家选择界面。",
                Severity = LogSeverity.Info
            });

            return state;
        }

        public static AppState CreateCustomNation(string nationName, string leaderTitle, string ideology, string lore, NationFlagStyle flagStyle)
        {
            var now = DateTime.Now;
            string id = $"nation_custom_{Guid.NewGuid():N}"[..22];
            var state = new AppState
            {
                PresetVersion = 4,
                NationId = id,
                IsBuiltInNation = false,
                FlagStyle = flagStyle,
                NationName = nationName,
                LeaderTitle = string.IsNullOrWhiteSpace(leaderTitle) ? "中央执行委员会" : leaderTitle,
                IdeologyName = string.IsNullOrWhiteSpace(ideology) ? "自定义战略学派" : ideology,
                ScenarioTag = "自定义剧本 · 独立战役档案",
                CountryLore = string.IsNullOrWhiteSpace(lore) ? $"由指挥官亲手创建的自定义国家「{nationName}」，可自由规划专属国策树与待办决议体系。" : lore,
                EnableDailyZsbRotation = false,
                PoliticalPower = 50,
                Stability = 70.0,
                FocusMorale = 70.0,
                LastSavedUtc = DateTime.UtcNow
            };

            state.Focuses.Add(new NationalFocus
            {
                Id = "focus_custom_root",
                Title = "确立立国首周纲领",
                Description = "启动本国首个七日核心规划，开启专属待办决议并自由扩建下级国策分支！",
                Icon = IconKind.Star,
                GridColumn = 2,
                GridRow = 0,
                DurationSeconds = 7 * 86400,
                RewardPoliticalPower = 80,
                RewardStability = 6.0,
                RewardFocusMorale = 6.0,
                GrantSpiritName = "开疆拓土",
                GrantSpiritPpBonusPercent = 10
            });

            state.Categories.AddRange(
            [
                new DecisionCategory
                {
                    Id = "cat_custom_urgent",
                    Name = "核心限时任务",
                    Description = "优先处理的倒计时截止任务。",
                    Icon = IconKind.Hourglass,
                    Tone = AccentTone.Crimson,
                    SortOrder = 0
                },
                new DecisionCategory
                {
                    Id = "cat_custom_daily",
                    Name = "常规行动决议",
                    Description = "日常待办与专注计时决议。",
                    Icon = IconKind.CheckList,
                    Tone = AccentTone.Gold,
                    SortOrder = 1
                }
            ]);

            state.Decisions.Add(new DecisionItem
            {
                CategoryId = "cat_custom_daily",
                Title = "专注推进核心目标 30 分钟",
                Description = "开启 30 分钟专注倒计时，迈出自定义剧本第一步！",
                Icon = IconKind.Clock,
                Type = DecisionType.ActiveTimed,
                Status = DecisionStatus.Available,
                DurationSeconds = 30 * 60,
                RemainingSeconds = 30 * 60,
                IsRepeatable = true,
                RewardPoliticalPower = 20,
                CreatedAt = now
            });

            state.Spirits.Add(new NationalSpirit
            {
                Name = "新立政权",
                Description = "全新自定义国家已成立，等待绘制宏伟国策蓝图。",
                Icon = IconKind.Flag,
                PoliticalPowerBonusPercent = 5,
                AcquiredAt = now
            });

            state.Logs.Add(new EventLogEntry
            {
                Timestamp = now,
                Title = $"新国家「{nationName}」宣告成立",
                Detail = "可在「决议与任务」与「国家焦点树」中自由创建属于该国家的任务体系！",
                Severity = LogSeverity.Success
            });

            return state;
        }
    }
}
