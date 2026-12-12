using System.Text.Json;
using System.Text.Json.Serialization;
using HOI4TodoList.Models;

namespace HOI4TodoList.Services
{
    public static class StorageService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static string GetDefaultFilePath()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HOI4TodoList");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "state.json");
        }

        public static AppState LoadOrCreate()
        {
            string path = GetDefaultFilePath();
            if (!File.Exists(path))
            {
                var created = DefaultDataFactory.CreateDefaultState();
                Save(created);
                return created;
            }

            try
            {
                string json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<AppState>(json, JsonOptions);
                if (loaded is null)
                {
                    var fallback = DefaultDataFactory.CreateDefaultState();
                    Save(fallback);
                    return fallback;
                }

                // Reconcile offline elapsed real time so timers stay accurate across restarts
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
                var fallback = DefaultDataFactory.CreateDefaultState();
                Save(fallback);
                return fallback;
            }
        }

        public static void Save(AppState state, string? customPath = null)
        {
            try
            {
                state.LastSavedUtc = DateTime.UtcNow;
                string path = customPath ?? GetDefaultFilePath();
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
                // Keep UI resilient if disk write temporarily fails
            }
        }

        public static AppState? ImportFromFile(string path)
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppState>(json, JsonOptions);
        }

        private static void ApplyOfflineElapsed(AppState state, double elapsedSeconds)
        {
            // Advance running focus (cap at duration; GameEngine will trigger completion cleanly on first tick)
            if (!string.IsNullOrEmpty(state.ActiveFocusId))
            {
                var focus = state.Focuses.FirstOrDefault(f => f.Id == state.ActiveFocusId);
                if (focus is not null && !focus.IsCompleted)
                {
                    focus.ElapsedSeconds = Math.Min(focus.DurationSeconds, focus.ElapsedSeconds + elapsedSeconds);
                }
            }

            // Advance active timers & cooldowns
            foreach (var dec in state.Decisions)
            {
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
