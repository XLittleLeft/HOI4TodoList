using HOI4TodoList.Models;

namespace HOI4TodoList.Services
{
    public sealed class ConditionCheck
    {
        public string Text { get; init; } = string.Empty;
        public bool IsMet { get; init; }
        public string? SubConditionId { get; init; }
    }

    public sealed class Hoi4EventNotification
    {
        public string BannerTag { get; init; } = "战略快报";
        public string Title { get; init; } = string.Empty;
        public string Body { get; init; } = string.Empty;
        public List<string> EffectLines { get; init; } = [];
        public string ButtonText { get; init; } = "收到指示";
        public bool IsWarning { get; init; }
        public IconKind Icon { get; init; } = IconKind.Star;
    }

    public sealed class GameEngine
    {
        public AppState State { get; private set; }

        public event Action? StateChanged;
        public event Action? TimerTicked;
        public event Action<Hoi4EventNotification>? EventPopupTriggered;
        public event Action<string, LogSeverity>? ToastTriggered;

        private DateTime _lastTickUtc = DateTime.UtcNow;
        private double _autoSaveAccumulator;

        public GameEngine(AppState state)
        {
            State = state;
            Hoi4SoundService.Enabled = state.EnableSoundEffects;
            Hoi4SoundService.Initialize();
            EnsureUnlockedTimedMissionsStarted();
            SyncNaturalDayDecisions(allowPopup: false);
        }

        public void ReplaceState(AppState newState)
        {
            State = newState;
            Hoi4SoundService.Enabled = newState.EnableSoundEffects;
            EnsureUnlockedTimedMissionsStarted();
            SyncNaturalDayDecisions(allowPopup: false);
            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        public void ResetToDefault()
        {
            bool keepSfx = State.EnableSoundEffects;
            AppState fresh = State.IsBuiltInNation
                ? DefaultDataFactory.CreateBuiltInNation(State.NationId)
                : DefaultDataFactory.CreateCustomNation(State.NationName, State.LeaderTitle, State.IdeologyName, State.CountryLore, State.FlagStyle);
            fresh.NationId = State.NationId;
            fresh.IsBuiltInNation = State.IsBuiltInNation;
            fresh.EnableSoundEffects = keepSfx;

            ReplaceState(fresh);
            Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
            ToastTriggered?.Invoke($"已重置「{State.NationName}」为初始开局状态（其他国家存档不受影响）", LogSeverity.Info);
        }

        public void LoadNation(AppState targetNation)
        {
            bool keepSfx = State.EnableSoundEffects;
            StorageService.Save(State);

            targetNation.EnableSoundEffects = keepSfx;
            State = targetNation;
            Hoi4SoundService.Enabled = keepSfx;
            EnsureUnlockedTimedMissionsStarted();
            SyncNaturalDayDecisions(allowPopup: false);
            StorageService.Save(State);

            var prefs = StorageService.LoadPreferences();
            prefs.LastSelectedNationId = State.NationId;
            prefs.EnableSoundEffects = keepSfx;
            StorageService.SavePreferences(prefs);

            Hoi4SoundService.Play(Hoi4Sfx.FocusStart);
            ToastTriggered?.Invoke($"已进入「{State.NationName}」指挥部", LogSeverity.Focus);
            StateChanged?.Invoke();
        }

        /// <summary>
        /// 计算山东专升本每日 1 小时排班（每天必学高数Ⅱ 40m + 语/英/计三科按日轮换 20m）
        /// </summary>
        public (string BannerText, string RecommendedRotationTag, string SubjectName, bool IsPreviewTomorrow) GetDailyRotationSchedule(DateTime? nowOverride = null)
        {
            var today = (nowOverride ?? DateTime.Now).Date;
            var start = State.StudyStartDate.Date;

            bool isPreview = today < start;
            int dayIndex = isPreview ? 0 : (int)(today - start).TotalDays;
            int slot = ((dayIndex % 3) + 3) % 3;

            var (tag, subName) = slot switch
            {
                0 => ("ROT_CHINESE", "大学语文 (文言文/写作)"),
                1 => ("ROT_ENGLISH", "专升本英语 (优势保分)"),
                _ => ("ROT_COMP", "计算机 (Win10/Office冲90+)")
            };

            string banner = isPreview
                ? $"明日({start:MM月dd日})首日1h排班：高数Ⅱ(40m) + {subName}(20m)"
                : $"今日(第{dayIndex + 1}天)1h排班：高数Ⅱ(40m) + {subName}(20m)";

            return (banner, tag, subName, isPreview);
        }

        public double TotalPoliticalPowerBonusPercent =>
            State.Spirits.Sum(s => s.PoliticalPowerBonusPercent);

        public int CalculateEffectivePpReward(int baseReward)
        {
            if (baseReward <= 0) return 0;
            double mult = 1.0 + TotalPoliticalPowerBonusPercent / 100.0;
            return (int)Math.Round(baseReward * mult);
        }

        public void Tick()
        {
            var nowUtc = DateTime.UtcNow;
            double realDelta = (nowUtc - _lastTickUtc).TotalSeconds;
            _lastTickUtc = nowUtc;
            if (realDelta <= 0 || realDelta > 60)
            {
                realDelta = 0.25;
            }

            double delta = realDelta * Math.Max(0.1, State.TimeScale);
            bool ticked = false;
            bool structuralChange = false;

            // Passive subtle PP gain (~+2/day like HOI4 daily PP gain)
            double dailyRate = (2.0 * (1.0 + TotalPoliticalPowerBonusPercent / 100.0)) / 86400.0;
            State.PoliticalPower = Math.Min(9999, State.PoliticalPower + dailyRate * delta);

            // 1. Advance active National Focus
            if (!string.IsNullOrEmpty(State.ActiveFocusId))
            {
                var focus = GetFocus(State.ActiveFocusId);
                if (focus is null || focus.IsCompleted)
                {
                    State.ActiveFocusId = null;
                    structuralChange = true;
                }
                else
                {
                    focus.ElapsedSeconds += delta;
                    ticked = true;
                    if (focus.ElapsedSeconds >= focus.DurationSeconds)
                    {
                        CompleteFocusInternal(focus, viaManual: false);
                        structuralChange = true;
                    }
                }
            }

            // 2. Sync natural-day (00:00~24:00 wall-clock) decisions first
            if (SyncNaturalDayDecisions(allowPopup: true, out bool natTicked))
            {
                structuralChange = true;
            }
            if (natTicked)
            {
                ticked = true;
            }

            // 3. Advance standard duration decisions & cooldowns
            foreach (var dec in State.Decisions.ToList())
            {
                if (dec.SyncWithNaturalDay) continue;

                if (dec.Status == DecisionStatus.InProgress)
                {
                    dec.RemainingSeconds = Math.Max(0, dec.RemainingSeconds - delta);
                    ticked = true;
                    if (dec.RemainingSeconds <= 0)
                    {
                        if (dec.Type == DecisionType.ActiveTimed)
                        {
                            CompleteDecisionInternal(dec, autoCompleted: true);
                            structuralChange = true;
                        }
                        else if (dec.Type == DecisionType.TimedMission)
                        {
                            FailTimedMissionInternal(dec);
                            structuralChange = true;
                        }
                    }
                }
                else if (dec.Status == DecisionStatus.Cooldown)
                {
                    dec.CooldownRemainingSeconds = Math.Max(0, dec.CooldownRemainingSeconds - delta);
                    ticked = true;
                    if (dec.CooldownRemainingSeconds <= 0)
                    {
                        dec.Status = DecisionStatus.Available;
                        dec.RemainingSeconds = dec.DurationSeconds;
                        if (dec.Type == DecisionType.TimedMission && IsDecisionUnlocked(dec))
                        {
                            dec.Status = DecisionStatus.InProgress;
                        }
                        structuralChange = true;
                    }
                }
            }

            _autoSaveAccumulator += realDelta;
            if (_autoSaveAccumulator >= 15.0)
            {
                _autoSaveAccumulator = 0;
                StorageService.Save(State);
            }

            if (structuralChange)
            {
                StateChanged?.Invoke();
            }
            else if (ticked)
            {
                TimerTicked?.Invoke();
            }
        }

        // ==================== FOCUS LOGIC ====================

        public NationalFocus? GetFocus(string? focusId) =>
            string.IsNullOrEmpty(focusId) ? null : State.Focuses.FirstOrDefault(f => f.Id == focusId);

        public DecisionCategory? GetCategory(string? categoryId) =>
            string.IsNullOrEmpty(categoryId) ? null : State.Categories.FirstOrDefault(c => c.Id == categoryId);

        public DecisionItem? GetDecision(string? decisionId) =>
            string.IsNullOrEmpty(decisionId) ? null : State.Decisions.FirstOrDefault(d => d.Id == decisionId);

        public FocusStatus GetFocusStatus(NationalFocus focus)
        {
            if (focus.IsCompleted) return FocusStatus.Completed;
            if (State.ActiveFocusId == focus.Id) return FocusStatus.InProgress;

            // Check mutually exclusive
            foreach (var exId in focus.MutuallyExclusiveIds)
            {
                var ex = GetFocus(exId);
                if (ex is not null && (ex.IsCompleted || State.ActiveFocusId == ex.Id))
                {
                    return FocusStatus.Excluded;
                }
            }

            // Check prerequisites
            if (focus.PrerequisiteIds.Count > 0)
            {
                bool met = focus.RequireAnyPrerequisite
                    ? focus.PrerequisiteIds.Any(id => GetFocus(id)?.IsCompleted == true)
                    : focus.PrerequisiteIds.All(id => GetFocus(id)?.IsCompleted == true);

                if (!met) return FocusStatus.Locked;
            }

            return FocusStatus.Available;
        }

        public List<ConditionCheck> GetFocusConditions(NationalFocus focus)
        {
            var list = new List<ConditionCheck>();

            if (focus.PrerequisiteIds.Count > 0)
            {
                if (focus.RequireAnyPrerequisite)
                {
                    bool anyMet = focus.PrerequisiteIds.Any(id => GetFocus(id)?.IsCompleted == true);
                    string names = string.Join(" 或 ", focus.PrerequisiteIds.Select(id => $"「{GetFocus(id)?.Title ?? id}」"));
                    list.Add(new ConditionCheck { Text = $"已完成以下任一国策：{names}", IsMet = anyMet });
                }
                else
                {
                    foreach (var preId in focus.PrerequisiteIds)
                    {
                        var pre = GetFocus(preId);
                        list.Add(new ConditionCheck
                        {
                            Text = $"已完成国策：「{pre?.Title ?? preId}」",
                            IsMet = pre?.IsCompleted == true
                        });
                    }
                }
            }

            foreach (var exId in focus.MutuallyExclusiveIds)
            {
                var ex = GetFocus(exId);
                bool conflict = ex is not null && (ex.IsCompleted || State.ActiveFocusId == ex.Id);
                list.Add(new ConditionCheck
                {
                    Text = $"未选择互斥国策：「{ex?.Title ?? exId}」",
                    IsMet = !conflict
                });
            }

            if (list.Count == 0)
            {
                list.Add(new ConditionCheck { Text = "无前置国策限制，可立即启动", IsMet = true });
            }

            return list;
        }

        public List<DecisionItem> GetDecisionsUnlockedByFocus(string focusId, FocusUnlockTiming? timingFilter = null)
        {
            var result = new List<DecisionItem>();
            foreach (var dec in State.Decisions)
            {
                bool matchesDirect = dec.RequiredFocusId == focusId &&
                    (timingFilter is null || dec.FocusUnlockTiming == timingFilter.Value);
                var cat = GetCategory(dec.CategoryId);
                bool matchesCategory = string.IsNullOrEmpty(dec.RequiredFocusId) &&
                    cat?.RequiredFocusId == focusId &&
                    (timingFilter is null || cat.FocusUnlockTiming == timingFilter.Value);

                if (matchesDirect || matchesCategory)
                {
                    result.Add(dec);
                }
            }
            return result;
        }

        public List<DecisionCategory> GetCategoriesUnlockedByFocus(string focusId) =>
            State.Categories.Where(c => c.RequiredFocusId == focusId).ToList();

        public bool StartFocus(string focusId)
        {
            var focus = GetFocus(focusId);
            if (focus is null) return false;
            var status = GetFocusStatus(focus);
            if (status != FocusStatus.Available) return false;

            State.ActiveFocusId = focus.Id;
            Hoi4SoundService.Play(Hoi4Sfx.FocusStart);

            var newlyActivated = ActivateNewlyUnlockedTimedMissions(focus.Id, onStart: true);
            var unlockedCats = GetCategoriesUnlockedByFocus(focus.Id)
                .Where(c => c.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted)
                .ToList();
            var unlockedDecs = GetDecisionsUnlockedByFocus(focus.Id, FocusUnlockTiming.OnFocusStartedOrCompleted);

            AddLog($"开始国策：「{focus.Title}」",
                unlockedCats.Count > 0 || unlockedDecs.Count > 0
                    ? $"已同步开启 {unlockedDecs.Count} 项专属决议！"
                    : $"预计耗时 {FormatDuration(focus.DurationSeconds)}。",
                LogSeverity.Focus);

            StorageService.Save(State);
            StateChanged?.Invoke();

            if (unlockedCats.Count > 0 || newlyActivated.Count > 0)
            {
                var lines = new List<string>();
                foreach (var c in unlockedCats)
                    lines.Add($"+ 开启决议分类：「{c.Name}」");
                foreach (var d in unlockedDecs)
                    lines.Add(d.Type == DecisionType.TimedMission
                        ? $"⏱ 启动限时倒计时决议：「{d.Title}」({FormatDuration(d.DurationSeconds)})"
                        : $"+ 开启决议：「{d.Title}」");

                TriggerPopup(new Hoi4EventNotification
                {
                    BannerTag = "国家焦点已启动",
                    Title = $"战略启动：{focus.Title}",
                    Body = $"最高规划委员会已正式启动国策「{focus.Title}」。相关行动方案与限时决议已同步下发至决议面板，请按计划稳步推进！",
                    EffectLines = lines,
                    ButtonText = "立刻前往部署！",
                    Icon = focus.Icon
                });
            }
            else
            {
                ToastTriggered?.Invoke($"已启动国策：「{focus.Title}」", LogSeverity.Focus);
            }

            return true;
        }

        public void CancelActiveFocus()
        {
            if (string.IsNullOrEmpty(State.ActiveFocusId)) return;
            var focus = GetFocus(State.ActiveFocusId);
            State.ActiveFocusId = null;
            Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
            if (focus is not null)
            {
                AddLog($"中止国策：「{focus.Title}」", $"已保留当前进度 ({focus.ElapsedSeconds / Math.Max(1, focus.DurationSeconds):P0})。", LogSeverity.Warning);
                ToastTriggered?.Invoke($"已暂停/取消国策「{focus.Title}」", LogSeverity.Warning);
            }
            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        /// <summary>
        /// 实用打卡推进：例如「学习一星期」每日完成学习后点击推进 1 天
        /// </summary>
        public void AdvanceFocusProgress(string focusId, double secondsToAdd)
        {
            var focus = GetFocus(focusId);
            if (focus is null || focus.IsCompleted) return;
            if (State.ActiveFocusId != focus.Id)
            {
                if (!StartFocus(focus.Id)) return;
            }

            focus.ElapsedSeconds = Math.Min(focus.DurationSeconds, focus.ElapsedSeconds + secondsToAdd);
            if (focus.ElapsedSeconds >= focus.DurationSeconds)
            {
                CompleteFocusInternal(focus, viaManual: true);
            }
            else
            {
                Hoi4SoundService.Play(Hoi4Sfx.DecisionEnact);
                AddLog($"国策打卡推进：「{focus.Title}」", $"手动推进 {FormatDuration(secondsToAdd)}，当前进度 {focus.ElapsedSeconds / Math.Max(1, focus.DurationSeconds):P0}。", LogSeverity.Focus);
                ToastTriggered?.Invoke($"「{focus.Title}」进度 +{FormatDuration(secondsToAdd)}", LogSeverity.Success);
                StorageService.Save(State);
                StateChanged?.Invoke();
            }
        }

        public void ForceCompleteFocus(string focusId)
        {
            var focus = GetFocus(focusId);
            if (focus is null || focus.IsCompleted) return;
            var st = GetFocusStatus(focus);
            if (st == FocusStatus.Locked || st == FocusStatus.Excluded) return;

            focus.ElapsedSeconds = focus.DurationSeconds;
            CompleteFocusInternal(focus, viaManual: true);
        }

        private void CompleteFocusInternal(NationalFocus focus, bool viaManual)
        {
            focus.IsCompleted = true;
            focus.ElapsedSeconds = focus.DurationSeconds;
            focus.CompletedAt = DateTime.Now;
            if (State.ActiveFocusId == focus.Id)
            {
                State.ActiveFocusId = null;
            }
            Hoi4SoundService.Play(Hoi4Sfx.FocusComplete);

            int ppGain = CalculateEffectivePpReward(focus.RewardPoliticalPower);
            State.PoliticalPower = Math.Min(9999, State.PoliticalPower + ppGain);
            State.Stability = Math.Clamp(State.Stability + focus.RewardStability, 0, 100);
            State.FocusMorale = Math.Clamp(State.FocusMorale + focus.RewardFocusMorale, 0, 100);

            var effectLines = new List<string>();
            if (ppGain > 0) effectLines.Add($"政治点数：+{ppGain}");
            if (focus.RewardStability != 0) effectLines.Add($"自律稳定度：{focus.RewardStability:+0.#;-0.#}%");
            if (focus.RewardFocusMorale != 0) effectLines.Add($"专注斗志：{focus.RewardFocusMorale:+0.#;-0.#}%");

            if (!string.IsNullOrWhiteSpace(focus.GrantSpiritName))
            {
                if (!State.Spirits.Any(s => s.Name == focus.GrantSpiritName))
                {
                    State.Spirits.Add(new NationalSpirit
                    {
                        Name = focus.GrantSpiritName,
                        Description = string.IsNullOrWhiteSpace(focus.GrantSpiritDescription)
                            ? $"由国策「{focus.Title}」授予的国家精神。"
                            : focus.GrantSpiritDescription,
                        Icon = focus.Icon,
                        PoliticalPowerBonusPercent = focus.GrantSpiritPpBonusPercent,
                        AcquiredAt = DateTime.Now
                    });
                }
                effectLines.Add($"获得国家精神：「{focus.GrantSpiritName}」" +
                    (focus.GrantSpiritPpBonusPercent > 0 ? $" (政治点数 +{focus.GrantSpiritPpBonusPercent:0.#}%)" : ""));
            }

            // Activate focus-unlocked decisions & timed missions
            ActivateNewlyUnlockedTimedMissions(focus.Id, onStart: false);
            var unlockedCats = GetCategoriesUnlockedByFocus(focus.Id)
                .Where(c => c.FocusUnlockTiming == FocusUnlockTiming.OnFocusCompleted)
                .ToList();
            var unlockedDecs = GetDecisionsUnlockedByFocus(focus.Id, FocusUnlockTiming.OnFocusCompleted);

            foreach (var c in unlockedCats)
                effectLines.Add($"开启决议分类：「{c.Name}」");
            foreach (var d in unlockedDecs)
                effectLines.Add(d.Type == DecisionType.TimedMission
                    ? $"⏱ 开启限时倒计时决议：「{d.Title}」"
                    : $"开启决议：「{d.Title}」");

            AddLog($"完成国策：「{focus.Title}」",
                string.Join("；", effectLines.Take(4)),
                LogSeverity.Success);

            StorageService.Save(State);
            StateChanged?.Invoke();

            TriggerPopup(new Hoi4EventNotification
            {
                BannerTag = "国家焦点已完成",
                Title = focus.Title,
                Body = string.IsNullOrWhiteSpace(focus.Description)
                    ? $"我们成功完成了国家焦点「{focus.Title}」，迈向新的战略阶段！"
                    : focus.Description,
                EffectLines = effectLines,
                ButtonText = "太好了！继续前进",
                Icon = focus.Icon
            });
        }

        // ==================== DECISION LOGIC ====================

        public bool IsCategoryUnlocked(DecisionCategory category)
        {
            if (string.IsNullOrEmpty(category.RequiredFocusId)) return true;
            var focus = GetFocus(category.RequiredFocusId);
            if (focus is null) return true;

            return category.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted
                ? (focus.IsCompleted || State.ActiveFocusId == focus.Id)
                : focus.IsCompleted;
        }

        public bool IsDecisionUnlocked(DecisionItem dec)
        {
            var cat = GetCategory(dec.CategoryId);
            if (cat is not null && !IsCategoryUnlocked(cat))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(dec.RequiredFocusId))
            {
                var focus = GetFocus(dec.RequiredFocusId);
                if (focus is not null)
                {
                    bool ok = dec.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted
                        ? (focus.IsCompleted || State.ActiveFocusId == focus.Id)
                        : focus.IsCompleted;
                    if (!ok) return false;
                }
            }

            if (!string.IsNullOrEmpty(dec.RequiredDecisionId))
            {
                var pre = GetDecision(dec.RequiredDecisionId);
                if (pre is not null && pre.CompletionCount <= 0 && pre.Status != DecisionStatus.Completed)
                {
                    return false;
                }
            }

            return true;
        }

        public List<ConditionCheck> GetDecisionConditions(DecisionItem dec)
        {
            var checks = new List<ConditionCheck>();

            var cat = GetCategory(dec.CategoryId);
            if (cat is not null && !string.IsNullOrEmpty(cat.RequiredFocusId) && string.IsNullOrEmpty(dec.RequiredFocusId))
            {
                var f = GetFocus(cat.RequiredFocusId);
                bool met = IsCategoryUnlocked(cat);
                string verb = cat.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted ? "已开始或完成" : "已完成";
                checks.Add(new ConditionCheck { Text = $"{verb}国策：「{f?.Title ?? cat.RequiredFocusId}」", IsMet = met });
            }

            if (!string.IsNullOrEmpty(dec.RequiredFocusId))
            {
                var f = GetFocus(dec.RequiredFocusId);
                bool met = f is null || (dec.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted
                    ? (f.IsCompleted || State.ActiveFocusId == f.Id)
                    : f.IsCompleted);
                string verb = dec.FocusUnlockTiming == FocusUnlockTiming.OnFocusStartedOrCompleted ? "已开始或完成" : "已完成";
                checks.Add(new ConditionCheck { Text = $"{verb}国策：「{f?.Title ?? dec.RequiredFocusId}」", IsMet = met });
            }

            if (!string.IsNullOrEmpty(dec.RequiredDecisionId))
            {
                var pre = GetDecision(dec.RequiredDecisionId);
                bool met = pre is null || pre.CompletionCount > 0 || pre.Status == DecisionStatus.Completed;
                checks.Add(new ConditionCheck { Text = $"已完成前置决议：「{pre?.Title ?? dec.RequiredDecisionId}」", IsMet = met });
            }

            if (dec.PoliticalPowerCost > 0 && dec.Status == DecisionStatus.Available)
            {
                checks.Add(new ConditionCheck
                {
                    Text = $"政治点数至少为 {dec.PoliticalPowerCost}（当前 {(int)State.PoliticalPower}）",
                    IsMet = State.PoliticalPower >= dec.PoliticalPowerCost
                });
            }

            foreach (var sub in dec.SubConditions)
            {
                checks.Add(new ConditionCheck
                {
                    Text = sub.Text,
                    IsMet = sub.IsMet,
                    SubConditionId = sub.Id
                });
            }

            if (checks.Count == 0)
            {
                checks.Add(new ConditionCheck
                {
                    Text = dec.Type == DecisionType.TimedMission ? "在倒计时结束前点击完成即可达成" : "满足所有执行前提，可立即执行",
                    IsMet = true
                });
            }

            return checks;
        }

        public bool CanExecuteOrCompleteDecision(DecisionItem dec, out string reason)
        {
            reason = string.Empty;
            if (!IsDecisionUnlocked(dec))
            {
                reason = "尚未满足国策或前置解锁条件";
                return false;
            }

            if (dec.Status == DecisionStatus.Completed)
            {
                reason = "该决议已完成";
                return false;
            }

            if (dec.Status == DecisionStatus.Cooldown)
            {
                reason = $"冷却中（剩余 {FormatDuration(dec.CooldownRemainingSeconds)}）";
                return false;
            }

            if (dec.Status == DecisionStatus.Failed)
            {
                reason = "该限时任务已超时，可点击重置重新挑战";
                return false;
            }

            // ActiveTimed: clicking while Available starts countdown (doesn't require sub-conditions yet if starting? Actually let's check PP on start, and allow clicking "提前完成" while InProgress!)
            if (dec.Type == DecisionType.ActiveTimed && dec.Status == DecisionStatus.Available)
            {
                if (dec.PoliticalPowerCost > 0 && State.PoliticalPower < dec.PoliticalPowerCost)
                {
                    reason = $"政治点数不足（需要 {dec.PoliticalPowerCost}）";
                    return false;
                }
                return true;
            }

            if (dec.Type == DecisionType.ActiveTimed && dec.Status == DecisionStatus.InProgress)
            {
                // Allow early finish if all sub-conditions are met
                if (dec.SubConditions.Any(s => !s.IsMet))
                {
                    reason = "请先勾选所有完成条件";
                    return false;
                }
                return true;
            }

            // Standard or TimedMission completion
            if (dec.Status == DecisionStatus.Available && dec.PoliticalPowerCost > 0 && State.PoliticalPower < dec.PoliticalPowerCost)
            {
                reason = $"政治点数不足（需要 {dec.PoliticalPowerCost}）";
                return false;
            }

            if (dec.SubConditions.Any(s => !s.IsMet))
            {
                reason = "尚有未勾选的完成条件（选中决议可在右侧勾选）";
                return false;
            }

            return true;
        }

        public bool ExecuteOrCompleteDecision(string decisionId)
        {
            var dec = GetDecision(decisionId);
            if (dec is null) return false;

            if (!CanExecuteOrCompleteDecision(dec, out string reason))
            {
                Hoi4SoundService.Play(Hoi4Sfx.AlertWarning);
                ToastTriggered?.Invoke(reason, LogSeverity.Warning);
                return false;
            }

            if (dec.Type == DecisionType.ActiveTimed && dec.Status == DecisionStatus.Available)
            {
                // Start ongoing timer decision
                Hoi4SoundService.Play(Hoi4Sfx.DecisionEnact);
                State.PoliticalPower = Math.Max(0, State.PoliticalPower - dec.PoliticalPowerCost);
                dec.Status = DecisionStatus.InProgress;
                dec.RemainingSeconds = Math.Max(1, dec.DurationSeconds);
                AddLog($"开始执行持续决议：「{dec.Title}」", $"倒计时 {FormatDuration(dec.DurationSeconds)} 开始。", LogSeverity.Info);
                ToastTriggered?.Invoke($"开始计时：「{dec.Title}」({FormatDuration(dec.DurationSeconds)})", LogSeverity.Info);
                StorageService.Save(State);
                StateChanged?.Invoke();
                return true;
            }

            if (dec.Status == DecisionStatus.Available && dec.PoliticalPowerCost > 0)
            {
                State.PoliticalPower = Math.Max(0, State.PoliticalPower - dec.PoliticalPowerCost);
            }

            CompleteDecisionInternal(dec, autoCompleted: false);
            return true;
        }

        public void ToggleSubCondition(string decisionId, string subConditionId)
        {
            var dec = GetDecision(decisionId);
            var sub = dec?.SubConditions.FirstOrDefault(s => s.Id == subConditionId);
            if (sub is null) return;
            sub.IsMet = !sub.IsMet;
            Hoi4SoundService.Play(Hoi4Sfx.UiClick);
            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        public void RestartOrResetDecision(string decisionId)
        {
            var dec = GetDecision(decisionId);
            if (dec is null) return;

            foreach (var sub in dec.SubConditions) sub.IsMet = false;
            dec.CooldownRemainingSeconds = 0;
            if (dec.SyncWithNaturalDay)
            {
                var now = DateTime.Now;
                dec.DurationSeconds = 86400;
                dec.RemainingSeconds = Math.Max(1, (now.Date.AddDays(1) - now).TotalSeconds);
                dec.CalendarDayStamp = now.ToString("yyyy-MM-dd");
                dec.LastCompletedAt = null;
                dec.Status = IsDecisionUnlocked(dec) ? DecisionStatus.InProgress : DecisionStatus.Available;
            }
            else
            {
                dec.RemainingSeconds = dec.DurationSeconds;
                dec.Status = dec.Type == DecisionType.TimedMission && IsDecisionUnlocked(dec)
                    ? DecisionStatus.InProgress
                    : DecisionStatus.Available;
            }

            AddLog($"重置决议：「{dec.Title}」", "已重新激活此待办决议。", LogSeverity.Info);
            ToastTriggered?.Invoke($"已重置「{dec.Title}」", LogSeverity.Info);
            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        public void CancelRunningDecision(string decisionId)
        {
            var dec = GetDecision(decisionId);
            if (dec is null || dec.Type != DecisionType.ActiveTimed || dec.Status != DecisionStatus.InProgress) return;

            dec.Status = DecisionStatus.Available;
            dec.RemainingSeconds = dec.DurationSeconds;
            ToastTriggered?.Invoke($"已中止计时：「{dec.Title}」", LogSeverity.Warning);
            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        private void CompleteDecisionInternal(DecisionItem dec, bool autoCompleted)
        {
            Hoi4SoundService.Play(Hoi4Sfx.DecisionComplete);
            dec.CompletionCount++;
            dec.LastCompletedAt = DateTime.Now;
            State.TotalCompletedDecisions++;

            // Auto-link daily 1-hour ZhuanShengBen sub-tasks into the daily total mission!
            if (!string.IsNullOrEmpty(dec.SubjectRoleTag))
            {
                var dailyMission = State.Decisions.FirstOrDefault(d => d.SubjectRoleTag == "DAILY_1H_MISSION");
                if (dailyMission is not null && dailyMission.SubConditions.Count >= 2)
                {
                    if (dec.SubjectRoleTag == "MATH2_DAILY")
                    {
                        dailyMission.SubConditions[0].IsMet = true;
                    }
                    else if (dec.SubjectRoleTag is "ROT_CHINESE" or "ROT_ENGLISH" or "ROT_COMP")
                    {
                        dailyMission.SubConditions[1].IsMet = true;
                    }
                }
            }

            int ppGain = CalculateEffectivePpReward(dec.RewardPoliticalPower);
            State.PoliticalPower = Math.Min(9999, State.PoliticalPower + ppGain);
            State.Stability = Math.Clamp(State.Stability + dec.RewardStability, 0, 100);
            State.FocusMorale = Math.Clamp(State.FocusMorale + dec.RewardFocusMorale, 0, 100);

            if (dec.SyncWithNaturalDay)
            {
                // Completed for today! Stay Completed until 00:00 midnight rollover
                dec.Status = DecisionStatus.Completed;
                dec.RemainingSeconds = 0;
                dec.CalendarDayStamp = DateTime.Now.ToString("yyyy-MM-dd");
            }
            else if (dec.IsRepeatable)
            {
                foreach (var sub in dec.SubConditions) sub.IsMet = false;
                if (dec.CooldownSeconds > 0)
                {
                    dec.Status = DecisionStatus.Cooldown;
                    dec.CooldownRemainingSeconds = dec.CooldownSeconds;
                }
                else
                {
                    dec.RemainingSeconds = dec.DurationSeconds;
                    dec.Status = dec.Type == DecisionType.TimedMission ? DecisionStatus.InProgress : DecisionStatus.Available;
                }
            }
            else
            {
                dec.Status = DecisionStatus.Completed;
                dec.RemainingSeconds = 0;
            }

            // Activate any chained timed missions
            EnsureUnlockedTimedMissionsStarted();

            string rewardSummary = $"+{ppGain} 政治点数" +
                (dec.RewardStability > 0 ? $"，+{dec.RewardStability:0.#}% 稳定度" : "") +
                (dec.RewardFocusMorale > 0 ? $"，+{dec.RewardFocusMorale:0.#}% 专注斗志" : "");

            AddLog($"完成决议：「{dec.Title}」", rewardSummary, LogSeverity.Success);
            StorageService.Save(State);
            StateChanged?.Invoke();

            if (autoCompleted)
            {
                TriggerPopup(new Hoi4EventNotification
                {
                    BannerTag = "持续决议已完成",
                    Title = dec.Title,
                    Body = $"持续决议「{dec.Title}」倒计时已圆满结束！专注努力带来了可观的战略收益。",
                    EffectLines =
                    [
                        $"政治点数：+{ppGain}",
                        $"自律稳定度：+{dec.RewardStability:0.#}%",
                        $"专注斗志：+{dec.RewardFocusMorale:0.#}%"
                    ],
                    ButtonText = "干得漂亮！",
                    Icon = dec.Icon
                });
            }
            else
            {
                ToastTriggered?.Invoke($"已完成「{dec.Title}」({rewardSummary})", LogSeverity.Success);
            }
        }

        private void FailTimedMissionInternal(DecisionItem dec)
        {
            Hoi4SoundService.Play(Hoi4Sfx.AlertWarning);
            dec.Status = DecisionStatus.Failed;
            dec.RemainingSeconds = 0;
            State.TotalFailedMissions++;

            State.PoliticalPower = Math.Max(0, State.PoliticalPower - dec.PenaltyPoliticalPower);
            State.Stability = Math.Clamp(State.Stability - dec.PenaltyStability, 0, 100);
            State.FocusMorale = Math.Clamp(State.FocusMorale - dec.PenaltyFocusMorale, 0, 100);

            var lines = new List<string>();
            if (dec.PenaltyPoliticalPower > 0) lines.Add($"政治点数：-{dec.PenaltyPoliticalPower}");
            if (dec.PenaltyStability > 0) lines.Add($"自律稳定度：-{dec.PenaltyStability:0.#}%");
            if (dec.PenaltyFocusMorale > 0) lines.Add($"专注斗志：-{dec.PenaltyFocusMorale:0.#}%");

            AddLog($"限时任务超时：「{dec.Title}」", string.Join("，", lines), LogSeverity.Warning);
            StorageService.Save(State);
            StateChanged?.Invoke();

            TriggerPopup(new Hoi4EventNotification
            {
                BannerTag = "限时任务已逾期",
                Title = $"任务超时：{dec.Title}",
                Body = $"未能在规定时限内完成限时决议「{dec.Title}」。可在决议面板中选中该任务点击「重新挑战」以补救计划。",
                EffectLines = lines.Count > 0 ? lines : ["自律评价受到轻微影响"],
                ButtonText = "我们必须抓紧时间！",
                IsWarning = true,
                Icon = IconKind.Hourglass
            });
        }

        private List<DecisionItem> ActivateNewlyUnlockedTimedMissions(string focusId, bool onStart)
        {
            var activated = new List<DecisionItem>();
            foreach (var dec in State.Decisions)
            {
                if (dec.Type == DecisionType.TimedMission && dec.Status == DecisionStatus.Available && IsDecisionUnlocked(dec))
                {
                    dec.Status = DecisionStatus.InProgress;
                    dec.RemainingSeconds = Math.Max(1, dec.DurationSeconds);
                    activated.Add(dec);
                }
            }
            return activated;
        }

        public void EnsureUnlockedTimedMissionsStarted()
        {
            var now = DateTime.Now;
            foreach (var dec in State.Decisions)
            {
                if (dec.SyncWithNaturalDay)
                {
                    dec.DurationSeconds = 86400;
                    dec.CalendarDayStamp ??= now.ToString("yyyy-MM-dd");
                    if (IsDecisionUnlocked(dec) && dec.LastCompletedAt?.Date != now.Date)
                    {
                        dec.Status = DecisionStatus.InProgress;
                        dec.RemainingSeconds = Math.Max(1, (now.Date.AddDays(1) - now).TotalSeconds);
                    }
                    continue;
                }

                if (dec.Type == DecisionType.TimedMission && dec.Status == DecisionStatus.Available && IsDecisionUnlocked(dec))
                {
                    dec.Status = DecisionStatus.InProgress;
                    if (dec.RemainingSeconds <= 0) dec.RemainingSeconds = Math.Max(1, dec.DurationSeconds);
                }
            }
        }

        private bool SyncNaturalDayDecisions(bool allowPopup) =>
            SyncNaturalDayDecisions(allowPopup, out _);

        /// <summary>
        /// 同步所有绑定自然日（00:00~24:00）的决议：
        /// 1. 剩余秒数严格等于今天距离 24:00 午夜的真实秒数（一天过去多少，进度条就走掉多少）；
        /// 2. 当天已完成则保持 Completed 状态，跨过 00:00 进入新自然日时自动重置子条件并开启新一轮；
        /// 3. 若跨天时昨日（且已满 StudyStartDate 正式开练日）未打卡，则结算一次昨日未完成惩罚并自动开启今日新任务。
        /// </summary>
        private bool SyncNaturalDayDecisions(bool allowPopup, out bool timeUpdated)
        {
            timeUpdated = false;
            bool structuralChanged = false;
            var now = DateTime.Now;
            var today = now.Date;
            string todayStamp = today.ToString("yyyy-MM-dd");
            double secondsLeftToday = Math.Max(1, (today.AddDays(1) - now).TotalSeconds);

            foreach (var dec in State.Decisions)
            {
                if (!dec.SyncWithNaturalDay) continue;
                if (!IsDecisionUnlocked(dec)) continue;

                dec.DurationSeconds = 86400;
                bool completedToday = dec.LastCompletedAt.HasValue && dec.LastCompletedAt.Value.Date == today;

                // Detect calendar day rollover (e.g. yesterday -> today)
                if (!string.IsNullOrEmpty(dec.CalendarDayStamp) && dec.CalendarDayStamp != todayStamp)
                {
                    bool prevDayMissed = false;
                    if (DateTime.TryParse(dec.CalendarDayStamp, out var prevDate))
                    {
                        // Only count as missed if previous day was on/after StudyStartDate (e.g. >= 2026-12-14)
                        bool wasOfficialStudyDay = !State.EnableDailyZsbRotation || prevDate.Date >= State.StudyStartDate.Date;
                        bool completedOnPrevDay = dec.LastCompletedAt.HasValue && dec.LastCompletedAt.Value.Date >= prevDate.Date;
                        prevDayMissed = wasOfficialStudyDay && !completedOnPrevDay;
                    }

                    if (prevDayMissed)
                    {
                        State.TotalFailedMissions++;
                        State.Stability = Math.Clamp(State.Stability - dec.PenaltyStability, 0, 100);
                        State.FocusMorale = Math.Clamp(State.FocusMorale - dec.PenaltyFocusMorale, 0, 100);
                        AddLog($"昨日打卡未完成：「{dec.Title}」",
                            $"已跨入新自然日（{today:MM-dd}），自律稳定度 -{dec.PenaltyStability:0.#}%，今日新一轮已自动开启！",
                            LogSeverity.Warning);

                        if (allowPopup)
                        {
                            Hoi4SoundService.Play(Hoi4Sfx.AlertWarning);
                        }
                    }
                    else
                    {
                        AddLog($"新自然日刷新：「{dec.Title}」",
                            $"进入 {today:yyyy-MM-dd}，每日任务条件已自动重置！",
                            LogSeverity.Info);
                    }

                    // Reset for the brand-new calendar day!
                    foreach (var sub in dec.SubConditions) sub.IsMet = false;
                    dec.CalendarDayStamp = todayStamp;
                    if (!completedToday)
                    {
                        dec.Status = DecisionStatus.InProgress;
                        dec.RemainingSeconds = secondsLeftToday;
                    }
                    structuralChanged = true;
                }

                dec.CalendarDayStamp ??= todayStamp;

                if (completedToday)
                {
                    if (dec.Status != DecisionStatus.Completed)
                    {
                        dec.Status = DecisionStatus.Completed;
                        dec.RemainingSeconds = 0;
                        structuralChanged = true;
                    }
                }
                else
                {
                    if (dec.Status != DecisionStatus.InProgress)
                    {
                        dec.Status = DecisionStatus.InProgress;
                        structuralChanged = true;
                    }

                    if (Math.Abs(dec.RemainingSeconds - secondsLeftToday) >= 0.2)
                    {
                        dec.RemainingSeconds = secondsLeftToday;
                        timeUpdated = true;
                    }
                }
            }

            if (structuralChanged)
            {
                StorageService.Save(State);
            }

            return structuralChanged;
        }

        // ==================== CRUD OPERATIONS ====================

        public void AddOrUpdateDecision(DecisionItem item)
        {
            int idx = State.Decisions.FindIndex(d => d.Id == item.Id);
            if (idx >= 0)
            {
                State.Decisions[idx] = item;
            }
            else
            {
                State.Decisions.Add(item);
                AddLog($"新增决议：「{item.Title}」", $"类型：{GetDecisionTypeLabel(item.Type)}", LogSeverity.Info);
            }

            if (item.Type == DecisionType.TimedMission && item.Status == DecisionStatus.Available && IsDecisionUnlocked(item))
            {
                item.Status = DecisionStatus.InProgress;
                if (item.RemainingSeconds <= 0) item.RemainingSeconds = Math.Max(1, item.DurationSeconds);
            }

            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        public void DeleteDecision(string decisionId)
        {
            var dec = GetDecision(decisionId);
            if (dec is null) return;
            State.Decisions.Remove(dec);
            AddLog($"删除决议：「{dec.Title}」", "已从决议列表中移除。", LogSeverity.Info);
            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        public void AddOrUpdateCategory(DecisionCategory cat)
        {
            int idx = State.Categories.FindIndex(c => c.Id == cat.Id);
            if (idx >= 0)
            {
                State.Categories[idx] = cat;
            }
            else
            {
                cat.SortOrder = State.Categories.Count;
                State.Categories.Add(cat);
                AddLog($"新增决议分类：「{cat.Name}」", "已添加到决议面板。", LogSeverity.Info);
            }

            EnsureUnlockedTimedMissionsStarted();
            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        public void DeleteCategory(string categoryId)
        {
            var cat = GetCategory(categoryId);
            if (cat is null) return;
            State.Categories.Remove(cat);
            // Move orphan decisions into first remaining category or create fallback
            var fallback = State.Categories.FirstOrDefault();
            if (fallback is null)
            {
                fallback = new DecisionCategory { Id = "cat_default", Name = "常规决议" };
                State.Categories.Add(fallback);
            }
            foreach (var d in State.Decisions.Where(x => x.CategoryId == categoryId))
            {
                d.CategoryId = fallback.Id;
            }

            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        public void AddOrUpdateFocus(NationalFocus focus)
        {
            // Keep mutually exclusive symmetric (both newly added and removed links)
            focus.MutuallyExclusiveIds = focus.MutuallyExclusiveIds
                .Where(id => id != focus.Id && !focus.PrerequisiteIds.Contains(id))
                .Distinct()
                .ToList();

            int idx = State.Focuses.FindIndex(f => f.Id == focus.Id);
            if (idx >= 0)
            {
                State.Focuses[idx] = focus;
            }
            else
            {
                State.Focuses.Add(focus);
                AddLog($"新增国家焦点：「{focus.Title}」", $"持续时间：{FormatDuration(focus.DurationSeconds)}", LogSeverity.Focus);
            }

            foreach (var other in State.Focuses.Where(f => f.Id != focus.Id))
            {
                if (focus.MutuallyExclusiveIds.Contains(other.Id))
                {
                    if (!other.MutuallyExclusiveIds.Contains(focus.Id))
                    {
                        other.MutuallyExclusiveIds.Add(focus.Id);
                    }
                }
                else
                {
                    other.MutuallyExclusiveIds.Remove(focus.Id);
                }
            }

            Hoi4SoundService.Play(Hoi4Sfx.PaperTab);
            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        public void DeleteFocus(string focusId)
        {
            var focus = GetFocus(focusId);
            if (focus is null) return;
            if (State.ActiveFocusId == focusId) State.ActiveFocusId = null;

            State.Focuses.Remove(focus);
            foreach (var f in State.Focuses)
            {
                f.PrerequisiteIds.Remove(focusId);
                f.MutuallyExclusiveIds.Remove(focusId);
            }
            foreach (var c in State.Categories.Where(c => c.RequiredFocusId == focusId))
            {
                c.RequiredFocusId = null;
            }
            foreach (var d in State.Decisions.Where(d => d.RequiredFocusId == focusId))
            {
                d.RequiredFocusId = null;
            }

            AddLog($"删除国策：「{focus.Title}」", "已移除该国策及其前置引用。", LogSeverity.Warning);
            StorageService.Save(State);
            StateChanged?.Invoke();
        }

        public void AddLog(string title, string detail, LogSeverity severity)
        {
            State.Logs.Insert(0, new EventLogEntry
            {
                Timestamp = DateTime.Now,
                Title = title,
                Detail = detail,
                Severity = severity
            });
            if (State.Logs.Count > 200)
            {
                State.Logs.RemoveRange(200, State.Logs.Count - 200);
            }
        }

        private void TriggerPopup(Hoi4EventNotification notification)
        {
            if (State.EnableEventPopups)
            {
                EventPopupTriggered?.Invoke(notification);
            }
            else
            {
                ToastTriggered?.Invoke(notification.Title, notification.IsWarning ? LogSeverity.Warning : LogSeverity.Success);
            }
        }

        public static string GetDecisionTypeLabel(DecisionType type) => type switch
        {
            DecisionType.Standard => "常规决议",
            DecisionType.ActiveTimed => "持续倒计时决议",
            DecisionType.TimedMission => "限时截止任务",
            _ => "决议"
        };

        public static string FormatDuration(double totalSeconds)
        {
            if (totalSeconds <= 0) return "0秒";
            var ts = TimeSpan.FromSeconds(Math.Ceiling(totalSeconds));
            if (ts.Days > 0)
            {
                return ts.Hours > 0 || ts.Minutes > 0
                    ? $"{ts.Days}天 {ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                    : $"{ts.Days}天";
            }
            if (ts.Hours > 0)
            {
                return $"{ts.Hours}小时 {ts.Minutes:D2}分 {ts.Seconds:D2}秒";
            }
            if (ts.Minutes > 0)
            {
                return $"{ts.Minutes}分 {ts.Seconds:D2}秒";
            }
            return $"{ts.Seconds}秒";
        }

        public static string FormatShortDuration(double totalSeconds)
        {
            if (totalSeconds <= 0) return "0s";
            var ts = TimeSpan.FromSeconds(Math.Ceiling(totalSeconds));
            if (ts.Days > 0) return $"{ts.Days}天 {ts.Hours:D2}时{ts.Minutes:D2}分";
            if (ts.Hours > 0) return $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
            return $"{ts.Minutes:D2}:{ts.Seconds:D2}";
        }
    }
}
