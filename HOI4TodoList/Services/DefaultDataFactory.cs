using HOI4TodoList.Models;

namespace HOI4TodoList.Services
{
    public static class DefaultDataFactory
    {
        public static AppState CreateDefaultState()
        {
            var now = DateTime.Now;
            var state = new AppState
            {
                NationName = "自律联合阵线",
                LeaderTitle = "最高规划委员会",
                PoliticalPower = 60,
                Stability = 72.0,
                FocusMorale = 65.0,
                ShowLockedFocusDecisions = true,
                EnableEventPopups = true,
                TimeScale = 1.0,
                LastSavedUtc = DateTime.UtcNow
            };

            // 1. National Focuses (默认包含「学习一星期」完整国策树)
            state.Focuses.AddRange(
            [
                new NationalFocus
                {
                    Id = "focus_quick_start",
                    Title = "启动今日动员",
                    Description = "迅速进入高效状态，梳理手头事务并部署短期行动方案。（此国策仅需 15 秒，方便快速体验国策完成与自动解锁决议的机制！）",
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
                    CustomEffectNote = "开启决议：「制定明日优先清单」"
                },
                new NationalFocus
                {
                    Id = "focus_study_week",
                    Title = "学习一星期",
                    Description = "制定为期七天的系统化学习攻坚计划。启动本国策后，将立即开启「学习一星期 · 行动方案」系列决议与限时倒计时任务；完成七天坚持后，将获得丰厚奖励与永久国家精神。（支持实时 7 天倒计时，也可在右侧面板点击「打卡推进 +1天」）",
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
                    CustomEffectNote = "开启决议：「23:30 前完成晚间收尾」"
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
                    CustomEffectNote = "开启决议：「月度战略总结大会」"
                }
            ]);

            // 2. Decision Categories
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

            // 3. Decisions
            state.Decisions.AddRange(
            [
                // 紧急限时任务 (Active Timed Missions)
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
                        new SubCondition { Text = "列出今日最重要的 3 项核心任务", IsMet = false },
                        new SubCondition { Text = "确认每个任务的预计耗时与截止节点", IsMet = false }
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

                // 日常代办决议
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
                    CooldownSeconds = 0,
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

                // 学习一星期 · 行动方案（由国策「学习一星期」开启！）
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
                        new SubCondition { Text = "确定本周核心学习主题与 7 日拆解", IsMet = false },
                        new SubCondition { Text = "准备好教材、文档或代码练习仓库", IsMet = false }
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
                    SubConditions =
                    [
                        new SubCondition { Text = "撰写本周学习总结笔记", IsMet = false }
                    ],
                    CreatedAt = now
                },

                // 国策专属战略决议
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

            // 4. Initial National Spirit & Log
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
                Title = "战略指挥部已就绪",
                Detail = "欢迎进入钢铁雄心风格待办系统！可前往「国家焦点」启动「学习一星期」国策以解锁专属学习决议，或立即处理「紧急限时任务」。",
                Severity = LogSeverity.Info
            });

            return state;
        }
    }
}
