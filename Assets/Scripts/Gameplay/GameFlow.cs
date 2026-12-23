using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoShade
{
    /// <summary>
    /// Luong game (v2 GameManager/SceneFlow), song qua cac scene (DontDestroyOnLoad).
    ///  - MainMenu -> Level1 -> ... -> Level5 -> End.
    ///  - Thung thu cuoi man (hoac khe that o Man 5) goi CompleteLevel(): cong don so lan tua + bac NHIP cao nhat,
    ///    mo khoa man ke (PlayerPrefs "ES_Unlocked"), cho loadDelay giay roi nap man tiep theo.
    ///  - Ket (v2 muc 5) do lua chon o Man 5: SetEnding(vong). So lan tua chi con la thong ke.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        public const string MenuScene = "MainMenu";
        public const string UnlockKey = "ES_Unlocked";
        public string[] sceneOrder = { "Level1", "Level2", "Level3", "Level4", "Level5", "End" };
        public float loadDelay = 2f;
        [Tooltip("Cong them vao loadDelay cho lan nap man ke tiep (vd. de doc thoai cuoi man). Tu ve 0 sau khi dung.")]
        public float extraLoadDelay = 0f;

        public int TotalRewinds { get; private set; }
        public int TotalDeaths { get; private set; }
        public int MaxTier { get; private set; }
        public int CurrentRunNumber { get; private set; }
        public string CurrentRunId => CurrentRunNumber > 0 ? LeaderboardService.FormatRunId(CurrentRunNumber) : "Run#0000";
        public bool StartedFromLevel1 { get; private set; }
        public float CompletedLevelsSeconds { get; private set; }
        public float LevelElapsedSeconds { get; private set; }
        public float TotalRunSeconds => CompletedLevelsSeconds + LevelElapsedSeconds;
        public readonly List<string> CompletedLevels = new List<string>();
        public bool IsLoading { get; private set; }
        public bool HasEnding { get; private set; }
        public bool EndingVong { get; private set; }

        bool _timerActive;
        bool _currentLevelFlushed;
        int _currentLevelIndex;

        public static GameFlow Ensure()
        {
            if (Instance) return Instance;
            var go = new GameObject("GameFlow");
            Instance = go.AddComponent<GameFlow>();
            DontDestroyOnLoad(go);
            return Instance;
        }

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            AchievementService.EnsureInitialized();
            AchievementToastUI.Ensure();
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SyncTimerForScene(SceneManager.GetActiveScene().name);
        }

        void OnDestroy()
        {
            if (Instance == this)
                SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SyncTimerForScene(scene.name);
        }

        void SyncTimerForScene(string sceneName)
        {
            int lvl = ParseLevelIndex(sceneName);
            _currentLevelIndex = lvl;
            if (lvl >= 1 && lvl <= 5)
            {
                if (CurrentRunNumber <= 0)
                {
                    CurrentRunNumber = LeaderboardService.AllocateRunNumber();
                    StartedFromLevel1 = (lvl == 1);
                }
                LevelElapsedSeconds = 0f;
                _currentLevelFlushed = false;
                _timerActive = true;
            }
            else
            {
                _timerActive = false;
            }
        }

        void ComputeLiveTotals(out int rewinds, out int deaths, out int maxTier, out float totalSeconds)
        {
            rewinds = TotalRewinds;
            deaths = TotalDeaths;
            maxTier = MaxTier;
            totalSeconds = TotalRunSeconds;

            if (!_currentLevelFlushed && _currentLevelIndex >= 1 && _currentLevelIndex <= 5)
            {
                if (LevelClock.Instance) rewinds += LevelClock.Instance.RewindCount;
                if (PlayerHealth.Instance) deaths += PlayerHealth.Instance.Deaths;
                if (NhipBrain.Instance) maxTier = Mathf.Max(maxTier, NhipBrain.Instance.MaxTierReached);
            }
        }

        void Update()
        {
            if (!_timerActive || IsLoading || Mailbox.LevelCompleted) return;
            if (Time.timeScale <= 0f) return;
            LevelElapsedSeconds += Time.deltaTime;
        }

        static int ParseLevelIndex(string sceneName)
        {
            if (!string.IsNullOrEmpty(sceneName) && sceneName.StartsWith("Level") && sceneName.Length == 6)
            {
                if (int.TryParse(sceneName.Substring(5, 1), out int idx) && idx >= 1 && idx <= 5)
                    return idx;
            }
            return 0;
        }

        void SaveIncompleteRunIfNeeded()
        {
            if (CurrentRunNumber <= 0 || HasEnding) return;
            if (CompletedLevels.Count == 0 && TotalRunSeconds < 5f) return;
            LeaderboardService.RecordOverall(new RunRecord
            {
                runNumber = CurrentRunNumber,
                runId = CurrentRunId,
                playerName = "",
                fragments = MemoryStore.Count,
                totalRewinds = TotalRewinds,
                totalDeaths = TotalDeaths + (PlayerHealth.Instance ? PlayerHealth.Instance.Deaths : 0),
                maxTier = Mathf.Max(MaxTier, NhipBrain.Instance ? NhipBrain.Instance.MaxTierReached : 0),
                runSeconds = TotalRunSeconds,
                ending = "Incomplete",
                completed = false,
                startedFromLevel1 = StartedFromLevel1
            });
        }

        public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(UnlockKey, 1), 1, 5);

        /// <summary>Ghi thong ke man vua xong va nap man ke. Tra ve ten man ke (hoac null).</summary>
        public string CompleteLevel(string sceneName)
        {
            if (IsLoading) return null;
            _timerActive = false;
            _currentLevelFlushed = true;
            int rewinds = LevelClock.Instance ? LevelClock.Instance.RewindCount : 0;
            int deaths = PlayerHealth.Instance ? PlayerHealth.Instance.Deaths : 0;
            int tier = NhipBrain.Instance ? NhipBrain.Instance.MaxTierReached : 0;
            float lvlSec = LevelElapsedSeconds;
            int lvlIdx = ParseLevelIndex(sceneName);

            TotalRewinds += rewinds;
            TotalDeaths += deaths;
            CompletedLevelsSeconds += lvlSec;
            LevelElapsedSeconds = 0f;
            MaxTier = Mathf.Max(MaxTier, tier);
            CompletedLevels.Add(sceneName);

            if (CurrentRunNumber <= 0)
            {
                CurrentRunNumber = LeaderboardService.AllocateRunNumber();
                StartedFromLevel1 = (lvlIdx == 1);
            }

            if (lvlIdx >= 1 && lvlIdx <= 5)
            {
                LeaderboardService.RecordLevel(new LevelRecord
                {
                    levelIndex = lvlIdx,
                    runNumber = CurrentRunNumber,
                    runId = CurrentRunId,
                    playerName = "",
                    fragments = MemoryStore.CountInLevel(lvlIdx),
                    totalRewinds = rewinds,
                    totalDeaths = deaths,
                    maxTier = tier,
                    runSeconds = lvlSec,
                    completed = true
                });
                AchievementService.EvaluateLevelComplete(lvlIdx, rewinds, deaths);
            }

            if (HasEnding)
            {
                LeaderboardService.RecordOverall(new RunRecord
                {
                    runNumber = CurrentRunNumber,
                    runId = CurrentRunId,
                    playerName = "",
                    fragments = MemoryStore.Count,
                    totalRewinds = TotalRewinds,
                    totalDeaths = TotalDeaths,
                    maxTier = MaxTier,
                    runSeconds = TotalRunSeconds,
                    ending = EndingVong ? "Vong" : "Lang",
                    completed = true,
                    startedFromLevel1 = StartedFromLevel1
                });
            }

            int idx = System.Array.IndexOf(sceneOrder, sceneName);
            if (idx >= 0 && idx + 2 > Unlocked) { PlayerPrefs.SetInt(UnlockKey, Mathf.Min(5, idx + 2)); PlayerPrefs.Save(); }
            GameLog.Info($"[GameFlow] Xong {sceneName}: tua={rewinds}, chet={deaths}, bacMax={tier}, time={lvlSec:0.0}s. Tong tua={TotalRewinds}, tong time={TotalRunSeconds:0.0}s");

            string next = NextScene(sceneName);
            if (next == null) { GameLog.Info("[GameFlow] Khong con man tiep theo trong Build Settings."); return null; }
            StartCoroutine(LoadAfterDelay(next, loadDelay + Mathf.Max(0f, extraLoadDelay)));
            extraLoadDelay = 0f;
            return next;
        }

        public void SetEnding(bool vong)
        {
            HasEnding = true; EndingVong = vong;
            _timerActive = false;
            PlayerPrefs.SetInt(vong ? "ES_SeenVong" : "ES_SeenLang", 1); PlayerPrefs.Save();

            if (CurrentRunNumber <= 0)
                CurrentRunNumber = LeaderboardService.AllocateRunNumber();

            ComputeLiveTotals(out int finalRewinds, out int finalDeaths, out int finalMaxTier, out float finalSeconds);
            LeaderboardService.RecordOverall(new RunRecord
            {
                runNumber = CurrentRunNumber,
                runId = CurrentRunId,
                playerName = "",
                fragments = MemoryStore.Count,
                totalRewinds = finalRewinds,
                totalDeaths = finalDeaths,
                maxTier = finalMaxTier,
                runSeconds = finalSeconds,
                ending = vong ? "Vong" : "Lang",
                completed = true,
                startedFromLevel1 = StartedFromLevel1
            });
            AchievementService.EvaluateEnding(vong, StartedFromLevel1, finalDeaths, finalMaxTier);
            GameLog.Info($"[GameFlow] Ket: {(vong ? "Ket Vong" : "Ket Lang")} (tua={finalRewinds}, chet={finalDeaths}, bacMax={finalMaxTier}, time={finalSeconds:0.0}s)");
        }

        /// <summary>Choi lai tu dau: luu luot do dang (neu co) roi xoa thong ke luot hien tai (khong xoa thanh tuu/BXH).</summary>
        public void ResetRun()
        {
            SaveIncompleteRunIfNeeded();
            StopAllCoroutines();
            IsLoading = false;
            _timerActive = false;
            TotalRewinds = 0;
            TotalDeaths = 0;
            MaxTier = 0;
            CompletedLevelsSeconds = 0f;
            LevelElapsedSeconds = 0f;
            _currentLevelFlushed = false;
            HasEnding = false; EndingVong = false;
            CurrentRunNumber = 0;
            StartedFromLevel1 = false;
            CompletedLevels.Clear();
            extraLoadDelay = 0f;
            MemoryStore.ResetRun();
        }

        public void StartLevel(int levelIndex)
        {
            ResetRun();
            int clamped = Mathf.Clamp(levelIndex, 1, 5);
            CurrentRunNumber = LeaderboardService.AllocateRunNumber();
            StartedFromLevel1 = (clamped == 1);
            Time.timeScale = 1f;
            SceneManager.LoadScene("Level" + clamped);
        }

        public void GoMenu()
        {
            SaveIncompleteRunIfNeeded();
            StopAllCoroutines(); IsLoading = false; _timerActive = false; Time.timeScale = 1f;
            SceneManager.LoadScene(MenuScene);
        }

        /// <summary>Chi dung cho test / man End trong editor.</summary>
        public void SetTotalsForTest(int rewinds, int maxTier)
        {
            TotalRewinds = rewinds;
            MaxTier = maxTier;
        }

        public string NextScene(string current)
        {
            int i = System.Array.IndexOf(sceneOrder, current);
            for (int j = i + 1; j < sceneOrder.Length && i >= 0; j++)
                if (Application.CanStreamedLevelBeLoaded(sceneOrder[j])) return sceneOrder[j];
            return null;
        }

        IEnumerator LoadAfterDelay(string scene, float delay)
        {
            IsLoading = true;
            yield return new WaitForSecondsRealtime(delay);
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
            IsLoading = false;
        }
    }
}
