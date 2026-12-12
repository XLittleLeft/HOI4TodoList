namespace HOI4TodoList.Models
{
    public sealed class AppState
    {
        public string NationName { get; set; } = "自律联合阵线";
        public string LeaderTitle { get; set; } = "最高规划委员会";

        /// <summary>
        /// 核心资源（仿钢四顶栏数值）
        /// </summary>
        public double PoliticalPower { get; set; } = 50.0;
        public double Stability { get; set; } = 68.0;
        public double FocusMorale { get; set; } = 62.0;

        /// <summary>
        /// 当前正在推进的国策 ID（同时只能推进 1 个国策，仿 HOI4 逻辑）
        /// </summary>
        public string? ActiveFocusId { get; set; }

        public int TotalCompletedDecisions { get; set; }
        public int TotalFailedMissions { get; set; }

        public bool ShowLockedFocusDecisions { get; set; } = true;
        public bool EnableEventPopups { get; set; } = true;

        /// <summary>
        /// 时间流速倍率：1 = 真实时间（默认），可选 60 / 3600 / 86400 仅作演示测试
        /// </summary>
        public double TimeScale { get; set; } = 1.0;

        /// <summary>
        /// 用于重启应用时按真实流逝时间更新倒计时与国策进度
        /// </summary>
        public DateTime LastSavedUtc { get; set; } = DateTime.UtcNow;

        public List<DecisionCategory> Categories { get; set; } = [];
        public List<DecisionItem> Decisions { get; set; } = [];
        public List<NationalFocus> Focuses { get; set; } = [];
        public List<NationalSpirit> Spirits { get; set; } = [];
        public List<EventLogEntry> Logs { get; set; } = [];
    }
}
