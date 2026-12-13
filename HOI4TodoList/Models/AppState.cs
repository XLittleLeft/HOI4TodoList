namespace HOI4TodoList.Models
{
    public enum NationFlagStyle
    {
        /// <summary>
        /// 赤红斜钢金星旗（原版：自律联合阵线）
        /// </summary>
        CrimsonStar = 0,

        /// <summary>
        /// 碧海白衣金十字旗（专升本：齐鲁护理升本兵团）
        /// </summary>
        MedicalGold = 1,

        /// <summary>
        /// 深蓝罗盘战旗（自定义国家可选）
        /// </summary>
        NavyCompass = 2,

        /// <summary>
        /// 翠绿盾剑战旗（自定义国家可选）
        /// </summary>
        EmeraldShield = 3,

        /// <summary>
        /// 黑金荣耀双翼旗（自定义国家可选）
        /// </summary>
        ImperialGold = 4
    }

    public sealed class AppPreferences
    {
        public string LastSelectedNationId { get; set; } = "nation_sd_zsb";
        public bool AutoEnterLastNation { get; set; }
        public bool EnableSoundEffects { get; set; } = true;
    }

    public sealed class AppState
    {
        public int PresetVersion { get; set; } = 4;
        public string NationId { get; set; } = "nation_general";
        public bool IsBuiltInNation { get; set; } = true;
        public NationFlagStyle FlagStyle { get; set; } = NationFlagStyle.CrimsonStar;

        public string NationName { get; set; } = "自律联合阵线";
        public string LeaderTitle { get; set; } = "最高规划委员会";
        public string IdeologyName { get; set; } = "均衡自律学派";
        public string ScenarioTag { get; set; } = "1936 · 标准自律剧本";
        public string CountryLore { get; set; } = string.Empty;

        /// <summary>
        /// 是否启用山东专升本「每日1h高数Ⅱ + 语英计自动轮换」排班机制
        /// </summary>
        public bool EnableDailyZsbRotation { get; set; }

        /// <summary>
        /// 专升本每日1小时计划正式启航日期（默认2026-12-14明天开始）
        /// </summary>
        public DateTime StudyStartDate { get; set; } = new(2026, 12, 14);

        /// <summary>
        /// 核心资源（仿钢四顶栏数值）
        /// </summary>
        public double PoliticalPower { get; set; } = 60.0;
        public double Stability { get; set; } = 72.0;
        public double FocusMorale { get; set; } = 68.0;

        /// <summary>
        /// 当前正在推进的国策 ID（同时只能推进 1 个国策，仿 HOI4 逻辑）
        /// </summary>
        public string? ActiveFocusId { get; set; }

        public int TotalCompletedDecisions { get; set; }
        public int TotalFailedMissions { get; set; }

        public bool ShowLockedFocusDecisions { get; set; } = true;
        public bool EnableEventPopups { get; set; } = true;
        public bool EnableSoundEffects { get; set; } = true;

        /// <summary>
        /// 时间流速倍率：1 = 真实时间（默认），可选 60 / 3600 / 86400 仅作演示测试
        /// </summary>
        public double TimeScale { get; set; } = 1.0;

        /// <summary>
        /// 用于重启应用或切换国家时按真实流逝时间更新倒计时与国策进度
        /// </summary>
        public DateTime LastSavedUtc { get; set; } = DateTime.UtcNow;

        public List<DecisionCategory> Categories { get; set; } = [];
        public List<DecisionItem> Decisions { get; set; } = [];
        public List<NationalFocus> Focuses { get; set; } = [];
        public List<NationalSpirit> Spirits { get; set; } = [];
        public List<EventLogEntry> Logs { get; set; } = [];
    }
}
