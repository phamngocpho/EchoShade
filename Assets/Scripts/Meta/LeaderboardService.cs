using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EchoShade
{
    /// <summary>
    /// 2-tier persistent leaderboard (Overall + Per-Level 1..5).
    /// Sort rule: completed runs first, then runSeconds ascending (tie-break: deaths asc, rewinds asc, fragments desc).
    /// Incomplete runs receive abstract name "Run#XXXX". Submitting playerName at EndScreen syncs across both tiers for the same runId.
    /// </summary>
    public static class LeaderboardService
    {
        public static event Action OnChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OnChanged = null; }

        public static string FormatRunId(int num) => $"Run#{num:D4}";

        public static int AllocateRunNumber()
        {
            var data = AchievementService.Data;
            int num = Mathf.Max(1, data.nextRunNumber);
            data.nextRunNumber = num + 1;
            MetaStorage.Save(data);
            return num;
        }

        public static void RecordLevel(LevelRecord rec)
        {
            if (rec == null || rec.levelIndex < 1 || rec.levelIndex > 5) return;
            var data = AchievementService.Data;
            if (string.IsNullOrEmpty(rec.runId)) rec.runId = FormatRunId(rec.runNumber);
            if (string.IsNullOrEmpty(rec.dateIso)) rec.dateIso = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");

            // Update existing entry for same runNumber + levelIndex instead of duplicating
            var existing = data.levelRecords.FirstOrDefault(r => r.runNumber == rec.runNumber && r.levelIndex == rec.levelIndex);
            if (existing != null)
            {
                existing.playerName = rec.playerName;
                existing.fragments = rec.fragments;
                existing.totalRewinds = rec.totalRewinds;
                existing.totalDeaths = rec.totalDeaths;
                existing.maxTier = rec.maxTier;
                existing.runSeconds = rec.runSeconds;
                existing.dateIso = rec.dateIso;
                existing.completed = rec.completed;
            }
            else
            {
                data.levelRecords.Add(rec);
            }

            MetaStorage.Save(data);
            OnChanged?.Invoke();
        }

        public static void RecordOverall(RunRecord rec)
        {
            if (rec == null) return;
            var data = AchievementService.Data;
            if (string.IsNullOrEmpty(rec.runId)) rec.runId = FormatRunId(rec.runNumber);
            if (string.IsNullOrEmpty(rec.dateIso)) rec.dateIso = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");

            var existing = data.overallRecords.FirstOrDefault(r => r.runNumber == rec.runNumber);
            if (existing != null)
            {
                if (!string.IsNullOrWhiteSpace(rec.playerName))
                    existing.playerName = rec.playerName;
                existing.fragments = rec.fragments;
                existing.totalRewinds = rec.totalRewinds;
                existing.totalDeaths = rec.totalDeaths;
                existing.maxTier = rec.maxTier;
                existing.runSeconds = rec.runSeconds;
                existing.dateIso = rec.dateIso;
                existing.ending = rec.ending;
                existing.completed = rec.completed;
                existing.startedFromLevel1 = rec.startedFromLevel1;
            }
            else
            {
                data.overallRecords.Add(rec);
            }

            MetaStorage.Save(data);
            OnChanged?.Invoke();
        }

        /// <summary>Updates playerName for both overall and all level records belonging to runNumber.</summary>
        public static void SetPlayerNameForRun(int runNumber, string playerName)
        {
            string clean = string.IsNullOrWhiteSpace(playerName) ? "" : playerName.Trim();
            if (clean.Length > 24) clean = clean.Substring(0, 24);
            var data = AchievementService.Data;
            bool touched = false;

            foreach (var r in data.overallRecords)
            {
                if (r.runNumber == runNumber) { r.playerName = clean; touched = true; }
            }
            foreach (var lr in data.levelRecords)
            {
                if (lr.runNumber == runNumber) { lr.playerName = clean; touched = true; }
            }

            if (touched)
            {
                MetaStorage.Save(data);
                OnChanged?.Invoke();
            }
        }

        public static List<RunRecord> GetOverallSorted()
        {
            var data = AchievementService.Data;
            return data.overallRecords
                .OrderByDescending(r => r.completed)
                .ThenBy(r => r.runSeconds)
                .ThenBy(r => r.totalDeaths)
                .ThenBy(r => r.totalRewinds)
                .ThenByDescending(r => r.fragments)
                .ToList();
        }

        public static List<LevelRecord> GetLevelSorted(int levelIndex)
        {
            var data = AchievementService.Data;
            return data.levelRecords
                .Where(r => r.levelIndex == levelIndex)
                .OrderByDescending(r => r.completed)
                .ThenBy(r => r.runSeconds)
                .ThenBy(r => r.totalDeaths)
                .ThenBy(r => r.totalRewinds)
                .ThenByDescending(r => r.fragments)
                .ToList();
        }

        public static int GetOverallRank(int runNumber)
        {
            var sorted = GetOverallSorted();
            for (int i = 0; i < sorted.Count; i++)
                if (sorted[i].runNumber == runNumber) return i + 1;
            return -1;
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int mins = (int)(seconds / 60f);
            float rem = seconds - mins * 60f;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:D2}:{1:00.0}", mins, rem);
        }
    }
}
