namespace HOI4TodoList.Models
{
    public enum IconKind
    {
        Book,
        Clock,
        Hourglass,
        Gear,
        Star,
        Shield,
        Sword,
        Flag,
        Scroll,
        Flame,
        Factory,
        Calendar,
        Target,
        Lightning,
        Medal,
        CheckList,
        Bulb,
        Compass
    }

    public enum DecisionType
    {
        /// <summary>
        /// 常规决议：满足条件点击即可完成
        /// </summary>
        Standard = 0,

        /// <summary>
        /// 持续倒计时决议：点击执行后开始倒计时（绿/青色进度条），倒计时结束自动完成（如番茄钟/专注任务）
        /// </summary>
        ActiveTimed = 1,

        /// <summary>
        /// 限时倒计时任务（HOI4 Timed Mission）：解锁后立即开始倒计时（红/橙色进度条），必须在截止前完成，否则触发超时惩罚
        /// </summary>
        TimedMission = 2
    }

    public enum DecisionStatus
    {
        Available,
        InProgress,
        Completed,
        Failed,
        Cooldown
    }

    public enum FocusUnlockTiming
    {
        /// <summary>
        /// 必须完成该国策后解锁
        /// </summary>
        OnFocusCompleted = 0,

        /// <summary>
        /// 开始该国策（或已完成）即可解锁
        /// </summary>
        OnFocusStartedOrCompleted = 1
    }

    public enum AccentTone
    {
        Steel,
        Gold,
        Crimson,
        Emerald,
        RoyalBlue
    }

    public sealed class SubCondition
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Text { get; set; } = string.Empty;
        public bool IsMet { get; set; }
    }

    public sealed class DecisionCategory
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Name { get; set; } = "新决议分类";
        public string Description { get; set; } = string.Empty;
        public IconKind Icon { get; set; } = IconKind.Scroll;
        public AccentTone Tone { get; set; } = AccentTone.Steel;
        public int SortOrder { get; set; }
        public bool IsExpanded { get; set; } = true;
        public bool IsPinned { get; set; }

        /// <summary>
        /// 若非空，则该分类由指定国策开启
        /// </summary>
        public string? RequiredFocusId { get; set; }
        public FocusUnlockTiming FocusUnlockTiming { get; set; } = FocusUnlockTiming.OnFocusCompleted;
    }

    public sealed class DecisionItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string CategoryId { get; set; } = string.Empty;
        public string Title { get; set; } = "新决议";
        public string Description { get; set; } = string.Empty;
        public IconKind Icon { get; set; } = IconKind.CheckList;
        public DecisionType Type { get; set; } = DecisionType.Standard;
        public DecisionStatus Status { get; set; } = DecisionStatus.Available;

        /// <summary>
        /// 政治点数消耗（默认 0，方便日常 Todo 使用）
        /// </summary>
        public int PoliticalPowerCost { get; set; }

        /// <summary>
        /// 完成奖励
        /// </summary>
        public int RewardPoliticalPower { get; set; } = 15;
        public double RewardStability { get; set; } = 2.0;
        public double RewardFocusMorale { get; set; } = 2.0;

        /// <summary>
        /// 超时惩罚（仅 TimedMission 使用）
        /// </summary>
        public int PenaltyPoliticalPower { get; set; }
        public double PenaltyStability { get; set; } = 5.0;
        public double PenaltyFocusMorale { get; set; } = 3.0;

        /// <summary>
        /// 持续时间 / 倒计时总时长（秒）
        /// </summary>
        public double DurationSeconds { get; set; } = 3600;

        /// <summary>
        /// 剩余倒计时（秒），由计时器精确递减，也支持持久化恢复离线时间
        /// </summary>
        public double RemainingSeconds { get; set; }

        /// <summary>
        /// 可重复执行设置
        /// </summary>
        public bool IsRepeatable { get; set; }
        public double CooldownSeconds { get; set; }
        public double CooldownRemainingSeconds { get; set; }
        public int CompletionCount { get; set; }

        /// <summary>
        /// 前置解锁条件：国策 & 前置决议 & 子目标条件
        /// </summary>
        public string? RequiredFocusId { get; set; }
        public FocusUnlockTiming FocusUnlockTiming { get; set; } = FocusUnlockTiming.OnFocusCompleted;
        public string? RequiredDecisionId { get; set; }
        public List<SubCondition> SubConditions { get; set; } = [];

        /// <summary>
        /// 执行或完成后可顺带激活的其他决议（链式决议）
        /// </summary>
        public List<string> UnlocksDecisionIds { get; set; } = [];

        /// <summary>
        /// 学科联动标签（如 MATH2_DAILY / ROT_CHINESE / ROT_ENGLISH / ROT_COMP / DAILY_1H_MISSION）
        /// 用于每日1小时学习计划的自动轮换高亮与子条件自动勾选联动
        /// </summary>
        public string? SubjectRoleTag { get; set; }

        /// <summary>
        /// 若为 true，则倒计时严格绑定现实自然日（00:00 ~ 24:00），进度条直接反映当天还剩多少时间；
        /// 当天完成后保持「今日已完成」，次日 00:00 自动刷新新一轮（无需依赖何时打开软件）
        /// </summary>
        public bool SyncWithNaturalDay { get; set; }

        /// <summary>
        /// 自然日追踪戳（格式 yyyy-MM-dd），用于检测跨天自动刷新与漏打卡结算
        /// </summary>
        public string? CalendarDayStamp { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? LastCompletedAt { get; set; }
    }
}
