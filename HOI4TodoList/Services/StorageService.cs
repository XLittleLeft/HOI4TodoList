using System.Text.Json;
using System.Text.Json.Serialization;
using HOI4TodoList.Models;

namespace HOI4TodoList.Services
{
    public static class StorageService
    {
        public const string GeneralNationId = "nation_general";
        public const string ShandongZsbNationId = "nation_sd_zsb";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static string GetAppFolder()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HOI4TodoList");
            Directory.CreateDirectory(folder);
            return folder;
        }

        public static string GetNationsFolder()
        {
            string folder = Path.Combine(GetAppFolder(), "nations");
            Directory.CreateDirectory(folder);
            return folder;
        }

        public static string GetPreferencesPath() =>
            Path.Combine(GetAppFolder(), "preferences.json");

        public static string GetNationFilePath(string nationId)
        {
            string safeId = string.Concat(nationId.Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-'));
            if (string.IsNullOrEmpty(safeId)) safeId = GeneralNationId;
            return Path.Combine(GetNationsFolder(), $"{safeId}.json");
        }

        public static AppPreferences LoadPreferences()
        {
            string path = GetPreferencesPath();
            if (!File.Exists(path))
            {
                var def = new AppPreferences();
                SavePreferences(def);
                return def;
            }

            try
            {
                var prefs = JsonSerializer.Deserialize<AppPreferences>(File.ReadAllText(path), JsonOptions);
                return prefs ?? new AppPreferences();
            }
            catch
            {
                return new AppPreferences();
            }
        }

        public static void SavePreferences(AppPreferences prefs)
        {
            try
            {
                File.WriteAllText(GetPreferencesPath(), JsonSerializer.Serialize(prefs, JsonOptions));
            }
            catch
            {
                // Keep UI resilient
            }
        }

        /// <summary>
        /// 确保内置的两大主力国家（原版「自律联合阵线」与专升本「齐鲁护理升本兵团」）始终存在，并返回全部国家列表
        /// </summary>
        public static List<AppState> LoadAllNations()
        {
            MigrateLegacyFilesIfNeeded();
            var prefs = LoadPreferences();

            // Ensure both flagship nations exist
            var general = LoadOrCreateNation(GeneralNationId);
            var zsb = LoadOrCreateNation(ShandongZsbNationId);

            var result = new List<AppState> { general, zsb };

            // Load any user-created custom nations
            foreach (var file in Directory.GetFiles(GetNationsFolder(), "*.json"))
            {
                string id = Path.GetFileNameWithoutExtension(file);
                if (id is GeneralNationId or ShandongZsbNationId) continue;

                try
                {
                    var custom = LoadNationFromFile(file);
                    if (custom is not null)
                    {
                        custom.EnableSoundEffects = prefs.EnableSoundEffects;
                        result.Add(custom);
                    }
                }
                catch
                {
                    // Skip malformed custom nation file
                }
            }

            foreach (var n in result)
            {
                n.EnableSoundEffects = prefs.EnableSoundEffects;
            }

            return result;
        }

        public static AppState LoadOrCreateNation(string nationId)
        {
            string path = GetNationFilePath(nationId);
            if (!File.Exists(path))
            {
                var created = DefaultDataFactory.CreateBuiltInNation(nationId);
                Save(created);
                return created;
            }

            var loaded = LoadNationFromFile(path);
            if (loaded is null)
            {
                var fallback = DefaultDataFactory.CreateBuiltInNation(nationId);
                Save(fallback);
                return fallback;
            }

            // Backfill rich nation metadata if upgraded from older save
            if (nationId == GeneralNationId)
            {
                loaded.NationId = GeneralNationId;
                loaded.IsBuiltInNation = true;
                if (string.IsNullOrWhiteSpace(loaded.CountryLore))
                {
                    var template = DefaultDataFactory.CreateGeneralNation();
                    loaded.FlagStyle = template.FlagStyle;
                    loaded.IdeologyName = template.IdeologyName;
                    loaded.ScenarioTag = template.ScenarioTag;
                    loaded.CountryLore = template.CountryLore;
                }
            }
            else if (nationId == ShandongZsbNationId)
            {
                loaded.NationId = ShandongZsbNationId;
                loaded.IsBuiltInNation = true;
                loaded.EnableDailyZsbRotation = true;
                if (string.IsNullOrWhiteSpace(loaded.CountryLore))
                {
                    var template = DefaultDataFactory.CreateShandongZsbNation();
                    loaded.FlagStyle = template.FlagStyle;
                    loaded.IdeologyName = template.IdeologyName;
                    loaded.ScenarioTag = template.ScenarioTag;
                    loaded.CountryLore = template.CountryLore;
                }

                // Backfill natural-day wall-clock sync on existing dec_daily_1h_total saves
                var dailyTotal = loaded.Decisions.FirstOrDefault(d => d.Id == "dec_daily_1h_total" || d.SubjectRoleTag == "DAILY_1H_MISSION");
                if (dailyTotal is not null && !dailyTotal.SyncWithNaturalDay)
                {
                    dailyTotal.SyncWithNaturalDay = true;
                    dailyTotal.DurationSeconds = 86400;
                    dailyTotal.CalendarDayStamp ??= DateTime.Now.ToString("yyyy-MM-dd");
                }
            }

            return loaded;
        }

        private static AppState? LoadNationFromFile(string path)
        {
            try
            {
                string json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<AppState>(json, JsonOptions);
                if (loaded is null) return null;

                var nowUtc = DateTime.UtcNow;
                double offlineSeconds = Math.Max(0, (nowUtc - loaded.LastSavedUtc).TotalSeconds);
                if (offlineSeconds > 0 && offlineSeconds < 365 * 86400)
                {
                    loaded.LastSavedUtc = nowUtc;
                    ApplyOfflineElapsed(loaded, offlineSeconds);
                }

                return loaded;
            }
            catch
            {
                return null;
            }
        }

        public static void Save(AppState state, string? customPath = null)
        {
            try
            {
                state.LastSavedUtc = DateTime.UtcNow;
                string path = customPath ?? GetNationFilePath(state.NationId);
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonSerializer.Serialize(state, JsonOptions);
                File.WriteAllText(path, json);
            }
            catch
            {
                // Keep UI resilient
            }
        }

        public static void DeleteCustomNation(string nationId)
        {
            if (nationId is GeneralNationId or ShandongZsbNationId) return;
            try
            {
                string path = GetNationFilePath(nationId);
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }

        public static AppState? ImportFromFile(string path)
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppState>(json, JsonOptions);
        }

        private static void MigrateLegacyFilesIfNeeded()
        {
            try
            {
                string folder = GetAppFolder();
                string genTarget = GetNationFilePath(GeneralNationId);
                string zsbTarget = GetNationFilePath(ShandongZsbNationId);

                string oldGen = Path.Combine(folder, "state_general.json");
                string oldZsb = Path.Combine(folder, "state_zsb.json");
                string oldV1 = Path.Combine(folder, "state_v1_backup.json");
                string oldSingle = Path.Combine(folder, "state.json");

                if (File.Exists(oldGen) && !File.Exists(genTarget))
                    File.Copy(oldGen, genTarget, overwrite: false);
                else if (File.Exists(oldV1) && !File.Exists(genTarget))
                    File.Copy(oldV1, genTarget, overwrite: false);

                if (File.Exists(oldZsb) && !File.Exists(zsbTarget))
                    File.Copy(oldZsb, zsbTarget, overwrite: false);
                else if (File.Exists(oldSingle))
                {
                    var legacy = JsonSerializer.Deserialize<AppState>(File.ReadAllText(oldSingle), JsonOptions);
                    if (legacy is not null)
                    {
                        if (legacy.NationName.Contains("护理") || legacy.PresetVersion >= 2)
                        {
                            if (!File.Exists(zsbTarget)) File.Copy(oldSingle, zsbTarget, overwrite: false);
                        }
                        else
                        {
                            if (!File.Exists(genTarget)) File.Copy(oldSingle, genTarget, overwrite: false);
                        }
                    }
                }
            }
            catch
            {
                // Ignore migration hiccups
            }
        }

        private static void ApplyOfflineElapsed(AppState state, double elapsedSeconds)
        {
            if (!string.IsNullOrEmpty(state.ActiveFocusId))
            {
                var focus = state.Focuses.FirstOrDefault(f => f.Id == state.ActiveFocusId);
                if (focus is not null && !focus.IsCompleted)
                {
                    focus.ElapsedSeconds = Math.Min(focus.DurationSeconds, focus.ElapsedSeconds + elapsedSeconds);
                }
            }

            foreach (var dec in state.Decisions)
            {
                // Natural-day decisions sync directly with real calendar wall-clock in GameEngine
                if (dec.SyncWithNaturalDay) continue;

                if (dec.Status == DecisionStatus.InProgress)
                {
                    dec.RemainingSeconds = Math.Max(0, dec.RemainingSeconds - elapsedSeconds);
                }
                else if (dec.Status == DecisionStatus.Cooldown)
                {
                    dec.CooldownRemainingSeconds = Math.Max(0, dec.CooldownRemainingSeconds - elapsedSeconds);
                    if (dec.CooldownRemainingSeconds <= 0)
                    {
                        dec.Status = DecisionStatus.Available;
                        dec.RemainingSeconds = dec.DurationSeconds;
                    }
                }
            }
        }
    }
}
