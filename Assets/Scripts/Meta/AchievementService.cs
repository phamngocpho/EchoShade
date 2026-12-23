using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoShade
{
    /// <summary>
    /// Flat 1D achievement service (10 achievements mapped 1:1 to Resources/Achievements/).
    /// Persisted independently via MetaStorage; never cleared by ResetRun().
    /// </summary>
    public static class AchievementService
    {
        public static readonly AchievementDef[] All =
        {
            new AchievementDef("first_delivery", "Giao thư đầu tiên", "Hoàn thành Màn 1.", AchievementTier.Bronze, "ach_first_delivery"),
            new AchievementDef("ending_lang", "Kết Lặng", "Chạm tới Kết Lặng.", AchievementTier.Silver, "ach_ending_lang"),
            new AchievementDef("ending_vong", "Kết Vọng", "Chạm tới Kết Vọng.", AchievementTier.Silver, "ach_ending_vong"),
            new AchievementDef("both_endings", "Hai ngả thời gian", "Đã mở khóa cả hai kết thúc.", AchievementTier.Gold, "ach_both_endings"),
            new AchievementDef("first_memory", "Nhớ lại một phần", "Nhặt mảnh nhớ đầu tiên.", AchievementTier.Bronze, "ach_first_memory"),
            new AchievementDef("all_memories", "Mười mảnh nguyên vẹn", "Thu thập đủ 10/10 mảnh nhớ trong một lượt.", AchievementTier.Gold, "ach_all_memories"),
            new AchievementDef("steady_hands", "Bàn tay vững", "Hoàn thành một màn với 0 lần chết.", AchievementTier.Bronze, "ach_steady_hands"),
            new AchievementDef("silent_shadow", "Bóng mờ tĩnh lặng", "Hoàn thành cả lượt với 0 lần chết.", AchievementTier.Gold, "ach_silent_shadow"),
            new AchievementDef("under_nhip", "Dưới mắt NHỊP", "Hoàn thành cả lượt với bậc NHỊP ≤ 1.", AchievementTier.Silver, "ach_under_nhip"),
            new AchievementDef("no_turn_back", "Không quay đầu", "Hoàn thành một màn với ≤ 2 lần tua.", AchievementTier.Bronze, "ach_no_turn_back"),
        };

        public static event Action<AchievementDef> OnUnlocked;

        static MetaSaveData _data;
        static readonly Dictionary<string, AchievementProgress> _map = new Dictionary<string, AchievementProgress>();
        static bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _data = null;
            _map.Clear();
            _initialized = false;
            OnUnlocked = null;
        }

        public static MetaSaveData Data
        {
            get { EnsureInitialized(); return _data; }
        }

        public static void EnsureInitialized()
        {
            if (_initialized && _data != null) return;
            _data = MetaStorage.Load();
            RebuildMap();
            _initialized = true;

            // Subscribe once to live MemoryStore changes
            MemoryStore.OnChanged -= HandleMemoryChanged;
            MemoryStore.OnChanged += HandleMemoryChanged;

            // One-time sync from existing PlayerPrefs ending flags
            bool seenLang = PlayerPrefs.GetInt("ES_SeenLang", 0) == 1;
            bool seenVong = PlayerPrefs.GetInt("ES_SeenVong", 0) == 1;
            if (seenLang) Unlock("ending_lang");
            if (seenVong) Unlock("ending_vong");
            if (seenLang && seenVong) Unlock("both_endings");
        }

        public static void ReloadFromDisk()
        {
            _initialized = false;
            _data = null;
            _map.Clear();
            EnsureInitialized();
        }

        static void RebuildMap()
        {
            _map.Clear();
            foreach (var p in _data.achievements)
                if (p != null && !string.IsNullOrEmpty(p.id))
                    _map[p.id] = p;
        }

        public static int UnlockedCount
        {
            get
            {
                EnsureInitialized();
                int n = 0;
                foreach (var d in All) if (IsUnlocked(d.id)) n++;
                return n;
            }
        }

        public static bool IsUnlocked(string id)
        {
            EnsureInitialized();
            return _map.TryGetValue(id, out var p) && p.unlocked;
        }

        public static string GetUnlockedDate(string id)
        {
            EnsureInitialized();
            return _map.TryGetValue(id, out var p) && p.unlocked ? p.unlockedDateIso : "";
        }

        public static AchievementDef GetDef(string id)
        {
            foreach (var d in All) if (d.id == id) return d;
            return null;
        }

        public static Sprite LoadIcon(AchievementDef def) =>
            def != null ? Resources.Load<Sprite>("Achievements/" + def.iconResource) : null;

        public static Sprite LoadFrame(AchievementTier tier)
        {
            string name = tier == AchievementTier.Gold ? "frame_gold"
                        : tier == AchievementTier.Silver ? "frame_silver"
                        : "frame_bronze";
            return Resources.Load<Sprite>("Achievements/" + name);
        }

        public static bool Unlock(string id)
        {
            EnsureInitialized();
            var def = GetDef(id);
            if (def == null) return false;
            if (_map.TryGetValue(id, out var existing) && existing.unlocked) return false;

            string nowIso = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            if (existing == null)
            {
                existing = new AchievementProgress { id = id, unlocked = true, unlockedDateIso = nowIso };
                _data.achievements.Add(existing);
                _map[id] = existing;
            }
            else
            {
                existing.unlocked = true;
                existing.unlockedDateIso = nowIso;
            }

            MetaStorage.Save(_data);
            GameLog.Info($"[Achievement] Unlocked: {def.title} ({def.id})");
            OnUnlocked?.Invoke(def);
            return true;
        }

        static void HandleMemoryChanged(string fragmentId)
        {
            if (string.IsNullOrEmpty(fragmentId)) return;
            if (MemoryStore.Count >= 1) Unlock("first_memory");
            if (MemoryStore.AllCollected) Unlock("all_memories");
        }

        public static void EvaluateLevelComplete(int levelIndex, int rewinds, int deaths)
        {
            EnsureInitialized();
            if (levelIndex == 1) Unlock("first_delivery");
            if (deaths == 0) Unlock("steady_hands");
            if (rewinds <= 2) Unlock("no_turn_back");
            if (MemoryStore.Count >= 1) Unlock("first_memory");
            if (MemoryStore.AllCollected) Unlock("all_memories");
        }

        public static void EvaluateEnding(bool endingVong, bool fullRun, int totalDeaths, int maxTier)
        {
            EnsureInitialized();
            Unlock(endingVong ? "ending_vong" : "ending_lang");

            bool seenLang = IsUnlocked("ending_lang") || PlayerPrefs.GetInt("ES_SeenLang", 0) == 1;
            bool seenVong = IsUnlocked("ending_vong") || PlayerPrefs.GetInt("ES_SeenVong", 0) == 1;
            if (seenLang && seenVong) Unlock("both_endings");

            if (fullRun)
            {
                if (totalDeaths == 0) Unlock("silent_shadow");
                if (maxTier <= 1) Unlock("under_nhip");
            }
            if (MemoryStore.AllCollected) Unlock("all_memories");
        }
    }
}
