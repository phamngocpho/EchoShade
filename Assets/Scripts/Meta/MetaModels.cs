using System;
using System.Collections.Generic;

namespace EchoShade
{
    public enum AchievementTier
    {
        Bronze = 0,
        Silver = 1,
        Gold = 2
    }

    public sealed class AchievementDef
    {
        public string id;
        public string title;
        public string description;
        public AchievementTier tier;
        public string iconResource;   // relative to Resources/Achievements/

        public AchievementDef(string id, string title, string description, AchievementTier tier, string iconResource)
        {
            this.id = id;
            this.title = title;
            this.description = description;
            this.tier = tier;
            this.iconResource = iconResource;
        }
    }

    [Serializable]
    public class AchievementProgress
    {
        public string id;
        public bool unlocked;
        public string unlockedDateIso;
    }

    [Serializable]
    public class RunRecord
    {
        public int runNumber;
        public string runId;          // e.g. "Run#0001"
        public string playerName;     // empty or "Run#XXXX" if incomplete / unnamed
        public int fragments;         // 0..10
        public int totalRewinds;
        public int totalDeaths;
        public int maxTier;
        public float runSeconds;
        public string dateIso;
        public string ending;         // "Lang" | "Vong" | "Incomplete"
        public bool completed;
        public bool startedFromLevel1;

        public string DisplayName => string.IsNullOrWhiteSpace(playerName) ? runId : playerName;
    }

    [Serializable]
    public class LevelRecord
    {
        public int levelIndex;        // 1..5
        public int runNumber;
        public string runId;          // "Run#0001"
        public string playerName;     // synced with RunRecord on EndScreen submit
        public int fragments;         // 0..2
        public int totalRewinds;
        public int totalDeaths;
        public int maxTier;
        public float runSeconds;      // seconds spent in this level
        public string dateIso;
        public bool completed;

        public string DisplayName => string.IsNullOrWhiteSpace(playerName) ? runId : playerName;
    }

    [Serializable]
    public class MetaSaveData
    {
        public int schemaVersion = 1;
        public int nextRunNumber = 1;
        public List<AchievementProgress> achievements = new List<AchievementProgress>();
        public List<RunRecord> overallRecords = new List<RunRecord>();
        public List<LevelRecord> levelRecords = new List<LevelRecord>();
    }
}
