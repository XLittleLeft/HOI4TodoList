namespace HOI4TodoList.Models
{
    public enum FocusStatus
    {
        Locked,
        Available,
        InProgress,
        Completed,
        Excluded
    }

    public sealed class NationalFocus
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Title { get; set; } = "新国策";
        public string Description { get; set; } = string.Empty;
        public IconKind Icon { get; set; } = IconKind.Star;

        /// <summary>
        /// 国策树网格坐标（Column 横向，Row 纵向层级）
        /// </summary>
        public int GridColumn { get; set; }
        public int GridRow { get; set; }

        /// <summary>
        /// 国策总耗时（秒），如学习一星期 = 7 * 86400 秒
        /// </summary>
        public double DurationSeconds { get; set; } = 7 * 86400;

        /// <summary>
        /// 已推进时长（秒）
        /// </summary>
        public double ElapsedSeconds { get; set; }

        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }

        /// <summary>
        /// 前置国策 ID 列表
        /// </summary>
        public List<string> PrerequisiteIds { get; set; } = [];

        /// <summary>
        /// true = 只需完成任一前置国策；false = 必须完成全部前置国策
        /// </summary>
        public bool RequireAnyPrerequisite { get; set; }

        /// <summary>
        /// 互斥国策 ID 列表
        /// </summary>
        public List<string> MutuallyExclusiveIds { get; set; } = [];

        /// <summary>
        /// 奖励与国家精神
        /// </summary>
        public int RewardPoliticalPower { get; set; } = 50;
        public double RewardStability { get; set; } = 5.0;
        public double RewardFocusMorale { get; set; } = 5.0;
        public string? GrantSpiritName { get; set; }
        public string? GrantSpiritDescription { get; set; }
        public double GrantSpiritPpBonusPercent { get; set; }

        /// <summary>
        /// 自定义完成效果文案（可选附加说明）
        /// </summary>
        public string? CustomEffectNote { get; set; }
    }

    public sealed class NationalSpirit
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public IconKind Icon { get; set; } = IconKind.Medal;
        public double PoliticalPowerBonusPercent { get; set; }
        public DateTime AcquiredAt { get; set; } = DateTime.Now;
    }

    public enum LogSeverity
    {
        Info,
        Success,
        Warning,
        Focus
    }

    public sealed class EventLogEntry
    {
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Title { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public LogSeverity Severity { get; set; } = LogSeverity.Info;
    }
}
