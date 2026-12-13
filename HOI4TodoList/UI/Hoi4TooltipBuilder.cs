using HOI4TodoList.Models;
using HOI4TodoList.Services;

namespace HOI4TodoList.UI
{
    public static class Hoi4TooltipBuilder
    {
        public static Hoi4TooltipData BuildDecisionTooltip(GameEngine engine, DecisionItem dec)
        {
            bool unlocked = engine.IsDecisionUnlocked(dec);
            string typeLabel = GameEngine.GetDecisionTypeLabel(dec.Type);

            Color badgeColor = dec.Type switch
            {
                DecisionType.TimedMission => Hoi4Theme.TextRed,
                DecisionType.ActiveTimed => Hoi4Theme.TextGreen,
                _ => Hoi4Theme.BrassBright
            };

            string? statusText = null;
            Color statusColor = Hoi4Theme.TextGold;
            double? progress = null;
            Color pStart = Hoi4Theme.ActiveBarStart;
            Color pEnd = Hoi4Theme.ActiveBarEnd;

            if (!unlocked)
            {
                statusText = "🔒 尚未解锁（需先满足下方国策或前置条件）";
                statusColor = Hoi4Theme.TextRed;
            }
            else if (dec.SyncWithNaturalDay && dec.Status == DecisionStatus.InProgress)
            {
                double passedPct = (1.0 - dec.RemainingSeconds / 86400.0) * 100.0;
                statusText = $"⏱ 今日(24:00截止)剩余：{GameEngine.FormatDuration(dec.RemainingSeconds)}（今日已过 {passedPct:0.#}%）";
                statusColor = dec.RemainingSeconds < 3 * 3600 ? Hoi4Theme.TextRed : Hoi4Theme.TextAmber;
                progress = dec.RemainingSeconds / 86400.0;
                pStart = Hoi4Theme.MissionBarStart;
                pEnd = Hoi4Theme.MissionBarEnd;
            }
            else if (dec.SyncWithNaturalDay && dec.Status == DecisionStatus.Completed)
            {
                var now = DateTime.Now;
                double toMidnight = Math.Max(0, (now.Date.AddDays(1) - now).TotalSeconds);
                statusText = $"✓ 今日打卡已完成！将于今晚 24:00 自动刷新（距明日还剩 {GameEngine.FormatDuration(toMidnight)}）";
                statusColor = Hoi4Theme.TextGreen;
            }
            else if (dec.Status == DecisionStatus.InProgress)
            {
                double total = Math.Max(1, dec.DurationSeconds);
                if (dec.Type == DecisionType.TimedMission)
                {
                    statusText = $"⏱ 距离截止期限还剩：{GameEngine.FormatDuration(dec.RemainingSeconds)}";
                    statusColor = dec.RemainingSeconds < total * 0.2 ? Hoi4Theme.TextRed : Hoi4Theme.TextAmber;
                    progress = dec.RemainingSeconds / total;
                    pStart = Hoi4Theme.MissionBarStart;
                    pEnd = Hoi4Theme.MissionBarEnd;
                }
                else
                {
                    statusText = $"⏳ 正在执行中，剩余：{GameEngine.FormatDuration(dec.RemainingSeconds)}";
                    statusColor = Hoi4Theme.TextGreen;
                    progress = 1.0 - (dec.RemainingSeconds / total);
                    pStart = Hoi4Theme.ActiveBarStart;
                    pEnd = Hoi4Theme.ActiveBarEnd;
                }
            }
            else if (dec.Status == DecisionStatus.Cooldown)
            {
                statusText = $"❄ 冷却恢复中，剩余：{GameEngine.FormatDuration(dec.CooldownRemainingSeconds)}";
                statusColor = Hoi4Theme.TextCyan;
                progress = 1.0 - (dec.CooldownRemainingSeconds / Math.Max(1, dec.CooldownSeconds));
                pStart = Color.FromArgb(44, 108, 152);
                pEnd = Hoi4Theme.TextCyan;
            }
            else if (dec.Status == DecisionStatus.Completed)
            {
                statusText = $"✓ 已于 {dec.LastCompletedAt:yyyy-MM-dd HH:mm} 完成";
                statusColor = Hoi4Theme.TextGreen;
            }
            else if (dec.Status == DecisionStatus.Failed)
            {
                statusText = "✕ 倒计时已归零，任务逾期失败（选中后可点击重新挑战）";
                statusColor = Hoi4Theme.TextRed;
            }
            else if (dec.Type == DecisionType.ActiveTimed)
            {
                statusText = $"⏳ 执行耗时：{GameEngine.FormatDuration(dec.DurationSeconds)}（倒计时结束自动完成）";
                statusColor = Hoi4Theme.TextCyan;
            }
            else if (dec.Type == DecisionType.TimedMission)
            {
                statusText = $"⏱ 解锁后将开启 {GameEngine.FormatDuration(dec.DurationSeconds)} 倒计时";
                statusColor = Hoi4Theme.TextAmber;
            }

            var sections = new List<TooltipSection>();

            // Cost & Repeatable info
            var metaLines = new List<TooltipLine>();
            if (dec.PoliticalPowerCost > 0)
            {
                bool enough = engine.State.PoliticalPower >= dec.PoliticalPowerCost;
                metaLines.Add(new TooltipLine
                {
                    Text = $"政治点数消耗：{dec.PoliticalPowerCost}",
                    Color = enough ? Hoi4Theme.TextGold : Hoi4Theme.TextRed,
                    Bold = true
                });
            }
            if (dec.IsRepeatable)
            {
                string cd = dec.CooldownSeconds > 0 ? $"冷却 {GameEngine.FormatDuration(dec.CooldownSeconds)}" : "无冷却";
                metaLines.Add(new TooltipLine
                {
                    Text = $"可重复执行（{cd} · 已累计完成 {dec.CompletionCount} 次）",
                    Color = Hoi4Theme.TextCyan
                });
            }
            if (metaLines.Count > 0)
            {
                sections.Add(new TooltipSection { Header = "决议属性：", HeaderColor = Hoi4Theme.TextGold, Lines = metaLines });
            }

            // Completion effects
            var rewardLines = new List<TooltipLine>();
            int effPp = engine.CalculateEffectivePpReward(dec.RewardPoliticalPower);
            if (effPp > 0)
            {
                string bonusTag = effPp > dec.RewardPoliticalPower ? $"（含国家精神加成 +{engine.TotalPoliticalPowerBonusPercent:0.#}%）" : "";
                rewardLines.Add(new TooltipLine { Text = $"政治点数：+{effPp} {bonusTag}", Color = Hoi4Theme.TextGreen });
            }
            if (dec.RewardStability != 0)
                rewardLines.Add(new TooltipLine { Text = $"自律稳定度：{dec.RewardStability:+0.#;-0.#}%", Color = dec.RewardStability > 0 ? Hoi4Theme.TextGreen : Hoi4Theme.TextRed });
            if (dec.RewardFocusMorale != 0)
                rewardLines.Add(new TooltipLine { Text = $"专注斗志：{dec.RewardFocusMorale:+0.#;-0.#}%", Color = dec.RewardFocusMorale > 0 ? Hoi4Theme.TextGreen : Hoi4Theme.TextRed });

            if (rewardLines.Count > 0)
            {
                sections.Add(new TooltipSection { Header = "完成效果：", HeaderColor = Hoi4Theme.TextGold, Lines = rewardLines });
            }

            // Timeout penalties for timed missions
            if (dec.Type == DecisionType.TimedMission)
            {
                var penaltyLines = new List<TooltipLine>();
                if (dec.PenaltyPoliticalPower > 0)
                    penaltyLines.Add(new TooltipLine { Text = $"政治点数：-{dec.PenaltyPoliticalPower}", Color = Hoi4Theme.TextRed });
                if (dec.PenaltyStability > 0)
                    penaltyLines.Add(new TooltipLine { Text = $"自律稳定度：-{dec.PenaltyStability:0.#}%", Color = Hoi4Theme.TextRed });
                if (dec.PenaltyFocusMorale > 0)
                    penaltyLines.Add(new TooltipLine { Text = $"专注斗志：-{dec.PenaltyFocusMorale:0.#}%", Color = Hoi4Theme.TextRed });

                if (penaltyLines.Count > 0)
                {
                    sections.Add(new TooltipSection { Header = "若倒计时结束前未完成：", HeaderColor = Hoi4Theme.TextRed, Lines = penaltyLines });
                }
            }

            return new Hoi4TooltipData
            {
                Title = dec.Title,
                BadgeText = typeLabel,
                BadgeColor = badgeColor,
                Icon = dec.Icon,
                StatusBannerText = statusText,
                StatusBannerColor = statusColor,
                ProgressRatio = progress,
                ProgressStart = pStart,
                ProgressEnd = pEnd,
                ConditionsHeader = "完成与可用条件：",
                Conditions = engine.GetDecisionConditions(dec),
                Sections = sections,
                FlavorText = string.IsNullOrWhiteSpace(dec.Description) ? "暂无详细决议说明。" : dec.Description,
                FooterHint = dec.SubConditions.Count > 0
                    ? "提示：左键点击选中以在右侧勾选子条件；右键可编辑、重置或删除"
                    : "提示：点击右侧按钮立即执行/完成；左键查看详情，右键管理"
            };
        }

        public static Hoi4TooltipData BuildCategoryTooltip(GameEngine engine, DecisionCategory cat)
        {
            var conditions = new List<ConditionCheck>();
            if (!string.IsNullOrEmpty(cat.RequiredFocusId))
            {
                var focus = engine.GetFocus(cat.RequiredFocusId);
                string verb = cat.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted ? "已开始或完成" : "已完成";
                conditions.Add(new ConditionCheck
                {
                    Text = $"{verb}国策：「{focus?.Title ?? cat.RequiredFocusId}」",
                    IsMet = engine.IsCategoryUnlocked(cat)
                });
            }

            int total = engine.State.Decisions.Count(d => d.CategoryId == cat.Id);
            int active = engine.State.Decisions.Count(d => d.CategoryId == cat.Id && d.Status == DecisionStatus.InProgress);

            return new Hoi4TooltipData
            {
                Title = cat.Name,
                BadgeText = engine.IsCategoryUnlocked(cat) ? $"{total} 项决议" : "国策锁定",
                BadgeColor = engine.IsCategoryUnlocked(cat) ? Hoi4Theme.GetToneColors(cat.Tone).Accent : Hoi4Theme.TextRed,
                Icon = cat.Icon,
                StatusBannerText = active > 0 ? $"当前有 {active} 项倒计时决议正在运行" : null,
                StatusBannerColor = Hoi4Theme.TextAmber,
                ConditionsHeader = "分类开启条件：",
                Conditions = conditions,
                FlavorText = string.IsNullOrWhiteSpace(cat.Description) ? "点击分类横幅可展开或折叠下属决议。" : cat.Description,
                FooterHint = "左键点击展开/收起 · 右键编辑或删除分类"
            };
        }

        public static Hoi4TooltipData BuildFocusTooltip(GameEngine engine, NationalFocus focus)
        {
            var status = engine.GetFocusStatus(focus);
            string badge = status switch
            {
                FocusStatus.Completed => "已完成",
                FocusStatus.InProgress => "进行中",
                FocusStatus.Available => "可启动",
                FocusStatus.Excluded => "互斥锁定",
                _ => "未解锁"
            };
            Color badgeColor = status switch
            {
                FocusStatus.Completed => Hoi4Theme.TextGreen,
                FocusStatus.InProgress => Hoi4Theme.BrassBright,
                FocusStatus.Available => Hoi4Theme.TextCyan,
                FocusStatus.Excluded => Hoi4Theme.TextRed,
                _ => Hoi4Theme.TextMuted
            };

            double total = Math.Max(1, focus.DurationSeconds);
            double ratio = Math.Clamp(focus.ElapsedSeconds / total, 0, 1);
            double remaining = Math.Max(0, total - focus.ElapsedSeconds);

            string statusText = status switch
            {
                FocusStatus.Completed => $"✓ 已于 {focus.CompletedAt:yyyy-MM-dd HH:mm} 完成此国策",
                FocusStatus.InProgress => $"⏳ 正在推进中：{ratio:P0} · 剩余 {GameEngine.FormatDuration(remaining)}",
                FocusStatus.Available => $"⏱ 国策耗时：{GameEngine.FormatDuration(total)}（点击选中后可立即启动）",
                FocusStatus.Excluded => "✕ 已选择与之互斥的其他路线，无法再选此国策",
                _ => $"🔒 需完成前置国策 · 预计耗时 {GameEngine.FormatDuration(total)}"
            };

            var sections = new List<TooltipSection>();

            // Unlocked categories & decisions
            var unlockLines = new List<TooltipLine>();
            foreach (var cat in engine.GetCategoriesUnlockedByFocus(focus.Id))
            {
                string timing = cat.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted ? "[开始即开启]" : "[完成后开启]";
                unlockLines.Add(new TooltipLine { Text = $"{timing} 决议分类：「{cat.Name}」", Color = Hoi4Theme.TextGold, Bold = true });
            }
            foreach (var dec in engine.GetDecisionsUnlockedByFocus(focus.Id))
            {
                string timing = dec.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted ? "[开始即开启]" : "[完成后开启]";
                string tag = dec.Type == DecisionType.TimedMission ? "⏱ 限时任务" : "决议";
                unlockLines.Add(new TooltipLine { Text = $"{timing} {tag}：「{dec.Title}」", Color = Hoi4Theme.TextCyan });
            }
            if (unlockLines.Count > 0)
            {
                sections.Add(new TooltipSection { Header = "联动开启的决议：", HeaderColor = Hoi4Theme.TextGold, Lines = unlockLines });
            }

            // Rewards
            var rewardLines = new List<TooltipLine>();
            int effPp = engine.CalculateEffectivePpReward(focus.RewardPoliticalPower);
            if (effPp > 0) rewardLines.Add(new TooltipLine { Text = $"政治点数：+{effPp}", Color = Hoi4Theme.TextGreen });
            if (focus.RewardStability != 0) rewardLines.Add(new TooltipLine { Text = $"自律稳定度：{focus.RewardStability:+0.#;-0.#}%", Color = Hoi4Theme.TextGreen });
            if (focus.RewardFocusMorale != 0) rewardLines.Add(new TooltipLine { Text = $"专注斗志：{focus.RewardFocusMorale:+0.#;-0.#}%", Color = Hoi4Theme.TextGreen });
            if (!string.IsNullOrWhiteSpace(focus.GrantSpiritName))
            {
                string bonus = focus.GrantSpiritPpBonusPercent > 0 ? $"（政治点数获取 +{focus.GrantSpiritPpBonusPercent:0.#}%）" : "";
                rewardLines.Add(new TooltipLine { Text = $"获得国家精神：「{focus.GrantSpiritName}」{bonus}", Color = Hoi4Theme.BrassBright, Bold = true });
            }
            if (!string.IsNullOrWhiteSpace(focus.CustomEffectNote))
            {
                rewardLines.Add(new TooltipLine { Text = focus.CustomEffectNote, Color = Hoi4Theme.TextSecondary });
            }
            if (rewardLines.Count > 0)
            {
                sections.Add(new TooltipSection { Header = "完成奖励与效果：", HeaderColor = Hoi4Theme.TextGold, Lines = rewardLines });
            }

            return new Hoi4TooltipData
            {
                Title = focus.Title,
                BadgeText = badge,
                BadgeColor = badgeColor,
                Icon = focus.Icon,
                StatusBannerText = statusText,
                StatusBannerColor = badgeColor,
                ProgressRatio = status == FocusStatus.InProgress ? ratio : null,
                ProgressStart = Hoi4Theme.FocusBarStart,
                ProgressEnd = Hoi4Theme.FocusBarEnd,
                ConditionsHeader = "启动前提：",
                Conditions = engine.GetFocusConditions(focus),
                Sections = sections,
                FlavorText = focus.Description,
                FooterHint = "左键选中查看并启动/打卡推进 · 拖拽画布平移 · 滚轮缩放"
            };
        }
    }
}
