using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace EchoShade
{
    /// <summary>
    /// Durable offline JSON storage with atomic temp-file replacement and .bak recovery.
    /// File path: Application.persistentDataPath/echoshade_meta.json
    /// </summary>
    public static class MetaStorage
    {
        public const int CurrentSchemaVersion = 1;
        public const string FileName = "echoshade_meta.json";

        static string _customPathForTests;

        public static string FilePath => !string.IsNullOrEmpty(_customPathForTests)
            ? _customPathForTests
            : Path.Combine(Application.persistentDataPath, FileName);

        public static string TempPath => FilePath + ".tmp";
        public static string BackupPath => FilePath + ".bak";

        /// <summary>Redirect storage path temporarily for automated verification tests.</summary>
        public static void SetCustomPathForTests(string path) => _customPathForTests = path;

        public static MetaSaveData Load()
        {
            MetaSaveData data = TryRead(FilePath);
            if (data != null) return Normalize(data);

            // Primary missing or corrupt: try .bak recovery
            data = TryRead(BackupPath);
            if (data != null)
            {
                GameLog.Info("[MetaStorage] Recovered save from backup (.bak).");
                data = Normalize(data);
                Save(data);
                return data;
            }

            return new MetaSaveData { schemaVersion = CurrentSchemaVersion, nextRunNumber = 1 };
        }

        public static bool Save(MetaSaveData data)
        {
            if (data == null) return false;
            Normalize(data);

            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonUtility.ToJson(data, true);
                byte[] bytes = Encoding.UTF8.GetBytes(json);

                // Write to .tmp with explicit flush to disk before replacing main file
                using (var fs = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);
                }

                // Replace primary atomically while keeping previous valid copy as .bak
                if (File.Exists(FilePath))
                {
                    try
                    {
                        File.Replace(TempPath, FilePath, BackupPath, true);
                    }
                    catch
                    {
                        File.Copy(FilePath, BackupPath, true);
                        File.Copy(TempPath, FilePath, true);
                        File.Delete(TempPath);
                    }
                }
                else
                {
                    File.Move(TempPath, FilePath);
                }

                return true;
            }
            catch (Exception ex)
            {
                GameLog.Info("[MetaStorage] Save failed: " + ex.Message);
                return false;
            }
        }

        static MetaSaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return null;
                var parsed = JsonUtility.FromJson<MetaSaveData>(json);
                return parsed != null && parsed.schemaVersion > 0 ? parsed : null;
            }
            catch (Exception ex)
            {
                GameLog.Info($"[MetaStorage] Failed reading {Path.GetFileName(path)}: {ex.Message}");
                return null;
            }
        }

        static MetaSaveData Normalize(MetaSaveData data)
        {
            if (data.schemaVersion <= 0) data.schemaVersion = CurrentSchemaVersion;
            if (data.nextRunNumber < 1) data.nextRunNumber = 1;
            if (data.achievements == null) data.achievements = new System.Collections.Generic.List<AchievementProgress>();
            if (data.overallRecords == null) data.overallRecords = new System.Collections.Generic.List<RunRecord>();
            if (data.levelRecords == null) data.levelRecords = new System.Collections.Generic.List<LevelRecord>();
            return data;
        }
    }
}
