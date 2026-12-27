using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using BreachProtocol.Core;

namespace BreachProtocol
{
    public sealed class BreachGame : MonoBehaviour
    {
        private static BreachGame s_Instance;
        private bool _exitPrepared;
        private const float FieldSaveBatchSeconds = 10f;
        private bool _fieldSavePending;
        private float _fieldSaveDueAt;
        private const string BossRushBestTimeKey = "BreachProtocol.BossRush.BestTimeSeconds";
        private const string BossRushBestRoundsKey = "BreachProtocol.BossRush.BestRounds";
        private const string BossRushCompletionsKey = "BreachProtocol.BossRush.Completions";
        private const string DifficultyKey = "BreachProtocol.Difficulty";
        private const string AmmoModeKey = "BreachProtocol.AmmoMode";
        private const string EndlessBestWaveKey = "BreachProtocol.Endless.BestWave";
        private const string EndlessBestKillsKey = "BreachProtocol.Endless.BestKills";
        private const string EndlessBestScoreKey = "BreachProtocol.Endless.BestScore";

        public static BreachGame Instance => s_Instance;

        public GameConfig Config { get; private set; }
        public GameSettings Settings { get; private set; }
        public SessionStats Stats { get; private set; }
        public BreachInput Input { get; private set; }
        public AudioManager Audio { get; private set; }
        public LanSessionController Lan { get; private set; }
        public CampaignSpec Campaign { get; private set; }
        public CampaignProgress Progress { get; private set; }
        public string CampaignSavePath { get; private set; }
        public bool IsCampaignRun { get; private set; }
        public bool IsBossRushRun { get; private set; }
        public bool IsEndlessRun { get; private set; }
        public bool IsTrainingRangeRun { get; private set; }
        public DifficultyMode Difficulty { get; private set; } = DifficultyMode.Standard;
        public AmmoMode AmmoMode { get; private set; } = AmmoMode.Standard;
        public AmmoMode ActiveRunAmmoMode { get; private set; } = AmmoMode.Standard;
        public int BossRushRound { get; private set; }
        public int BossRushClearedRounds { get; private set; }
        public int BossRushTotalRounds => BossRushRules.RoundCount;
        public float BossRushBestTimeSeconds { get; private set; }
        public int BossRushBestRounds { get; private set; }
        public int BossRushCompletions { get; private set; }
        public int EndlessBestWave { get; private set; }
        public int EndlessBestKills { get; private set; }
        public int EndlessBestScore { get; private set; }
        public int SelectedHeroIndex { get; set; }
        public int SelectedStageIndex { get; set; } = 1;
        public ArenaController Arena { get; private set; }

        public static void ResetStaticState()
        {
            s_Instance = null;
        }

        private void Awake()
        {
            if (s_Instance != null && s_Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += HandleSceneLoaded;

            Config = Resources.Load<GameConfig>("GameConfig");
            if (!Config)
            {
                Config = ScriptableObject.CreateInstance<GameConfig>();
                Config.name = "运行时默认配置";
            }
            Campaign = Config.GetCampaignSpec();
            CampaignSavePath = ResolveCampaignSavePath();
            Progress = CampaignSaveStore.Load(Campaign, CampaignSavePath);
            LoadBossRushRecords();
            LoadDifficulty();
            LoadAmmoMode();
            LoadEndlessRecords();
            SelectedStageIndex = Mathf.Clamp(Progress.HighestUnlockedStage, 1,
                Mathf.Max(1, Campaign.TotalStages));
            Settings = GameSettings.Load();
            GraphicsQualityProfile.ApplyEnvironment(Settings.GraphicsQuality);
            ApplyResolution(false);
            Stats = new SessionStats();
            Input = gameObject.AddComponent<BreachInput>();
            Input.Initialize(ResolveInputActions());
            Audio = gameObject.AddComponent<AudioManager>();
            Audio.Initialize();
            Audio.StartBackgroundLayers();
            Audio.SetMasterVolume(Settings.MasterVolume);
            ApplyChannelVolumes();
            Lan = gameObject.AddComponent<LanSessionController>();
            Lan.Initialize(this);
            Debug.Log("破阵协议启动，版本 " + Application.version);
        }

        public InputActionAsset ResolveInputActions()
        {
            if (Config && Config.InputActions)
                return Config.InputActions;
            InputActionAsset projectWide = InputSystem.actions;
            if (projectWide)
                return projectWide;
            return Resources.Load<InputActionAsset>("InputSystem_Actions");
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            HandleActiveScene();
        }

        public void HandleActiveScene()
        {
            if (s_Instance != this)
                return;
            Scene scene = SceneManager.GetActiveScene();
            ClearScenePlaceholders(scene);
            if (Audio)
                Audio.StopAll();
            if (Audio)
                Audio.SetCombatMix(scene.name == "Arena");
            Arena = null;

            if (scene.name == "MainMenu")
            {
                Time.timeScale = 0f;
                Stats.Reset();
                SetRunMode(false, false, false, false);
                if (Lan)
                    Lan.OnMenuScene();
                Input.EnterMenuMode();
                GameObject controller = new GameObject("主菜单控制器");
                controller.AddComponent<MainMenuController>().Initialize(this);
            }
            else if (scene.name == "Arena")
            {
                Time.timeScale = 1f;
                GameObject arenaObject = new GameObject("训练场控制器");
                Arena = arenaObject.AddComponent<ArenaController>();
                Arena.Initialize(this);
                if (Lan)
                    Lan.OnArenaReady(Arena);
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        private void ClearScenePlaceholders(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] && roots[i] != gameObject)
                {
                    if (IsPlayModeTestController(roots[i]))
                        continue;
                    Camera camera = roots[i].GetComponentInChildren<Camera>(true);
                    if (camera)
                        camera.enabled = false;
                    AudioListener listener = roots[i].GetComponentInChildren<AudioListener>(true);
                    if (listener)
                        listener.enabled = false;
                    Destroy(roots[i]);
                }
            }
            EventSystemCleanup();
        }

        private static bool IsPlayModeTestController(GameObject root)
        {
            if (root.name == "Code-based tests runner")
                return true;
            MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour && behaviour.GetType().FullName == "UnityEngine.TestTools.TestRunner.PlaymodeTestsController")
                    return true;
            }
            return false;
        }

        private static void EventSystemCleanup()
        {
            UnityEngine.EventSystems.EventSystem[] systems =
                FindObjectsOfType<UnityEngine.EventSystems.EventSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] && !systems[i].transform.IsChildOf(BreachGame.Instance.transform))
                    Destroy(systems[i].gameObject);
            }
        }

        public void StartArena(int heroIndex)
        {
            StartCampaign(heroIndex, SelectedStageIndex);
        }

        public bool StartCampaign(int heroIndex, int stageIndex)
        {
            FlushDeferredSave();
            int total = Mathf.Max(1, Campaign != null ? Campaign.TotalStages : 1);
            int requested = Mathf.Clamp(stageIndex, 1, total);
            if (Progress == null)
                Progress = CampaignSaveStore.Load(Campaign, CampaignSavePath);
            int unlocked = Mathf.Clamp(Progress.HighestUnlockedStage, 1, total);
            if (requested > unlocked)
                return false;
            SelectedHeroIndex = Mathf.Clamp(heroIndex, 0, 3);
            SelectedStageIndex = requested;
            Stats.Reset();
            CaptureRunAmmoMode();
            SetRunMode(true, false, false, false);
            Time.timeScale = 1f;
            SceneManager.LoadScene("Arena");
            return true;
        }

        public void StartStage(int stageIndex, bool resetStats)
        {
            FlushDeferredSave();
            int total = Mathf.Max(1, Campaign != null ? Campaign.TotalStages : 1);
            SelectedStageIndex = Mathf.Clamp(stageIndex, 1, total);
            if (resetStats)
                Stats.Reset();
            CaptureRunAmmoMode();
            SetRunMode(true, false, false, false);
            Time.timeScale = 1f;
            SceneManager.LoadScene("Arena");
        }

        public bool StartBossRush(int heroIndex)
        {
            FlushDeferredSave();
            if (!BossRushRules.HasCompleteRoster(Campaign))
                return false;
            SelectedHeroIndex = Mathf.Clamp(heroIndex, 0, 3);
            Stats.Reset();
            CaptureRunAmmoMode();
            SetRunMode(false, true, false, false);
            Time.timeScale = 1f;
            SceneManager.LoadScene("Arena");
            return true;
        }

        public bool StartTrainingRange(int heroIndex)
        {
            FlushDeferredSave();
            SelectedHeroIndex = Mathf.Clamp(heroIndex, 0, 3);
            Stats.Reset();
            CaptureRunAmmoMode();
            SetRunMode(false, false, false, true);
            Time.timeScale = 1f;
            SceneManager.LoadScene("Arena");
            return true;
        }

        public bool StartEndless(int heroIndex)
        {
            FlushDeferredSave();
            SelectedHeroIndex = Mathf.Clamp(heroIndex, 0, 3);
            Stats.Reset();
            CaptureRunAmmoMode();
            SetRunMode(false, false, true, false);
            Time.timeScale = 1f;
            SceneManager.LoadScene("Arena");
            return true;
        }

        public void SetDifficulty(DifficultyMode mode)
        {
            DifficultyMode normalized = DifficultyRules.Normalize(mode);
            if (Difficulty == normalized)
                return;
            Difficulty = normalized;
            PlayerPrefs.SetInt(DifficultyKey, (int)Difficulty);
            PlayerPrefs.Save();
        }

        public DifficultyMode CycleDifficulty()
        {
            SetDifficulty(DifficultyRules.Next(Difficulty));
            return Difficulty;
        }

        private void LoadDifficulty()
        {
            int stored = PlayerPrefs.GetInt(DifficultyKey, (int)DifficultyMode.Standard);
            Difficulty = DifficultyRules.Normalize((DifficultyMode)stored);
        }

        public void SetAmmoMode(AmmoMode mode)
        {
            AmmoMode normalized = AmmoModeRules.Normalize(mode);
            if (AmmoMode == normalized)
                return;
            AmmoMode = normalized;
            PlayerPrefs.SetInt(AmmoModeKey, (int)AmmoMode);
            PlayerPrefs.Save();
        }

        private void CaptureRunAmmoMode()
        {
            // 本局资格在开局时固定，运行中改设置不会追溯改变结算和纪录。
            ActiveRunAmmoMode = AmmoModeRules.Normalize(AmmoMode);
        }

        public AmmoMode CycleAmmoMode()
        {
            SetAmmoMode(AmmoModeRules.Next(AmmoMode));
            return AmmoMode;
        }

        private void LoadAmmoMode()
        {
            int stored = PlayerPrefs.GetInt(AmmoModeKey, (int)AmmoMode.Standard);
            AmmoMode = AmmoModeRules.Normalize((AmmoMode)stored);
        }

        public bool AdvanceBossRushRound()
        {
            if (!IsBossRushRun || BossRushRound >= BossRushRules.RoundCount - 1)
                return false;
            BossRushRound++;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Arena");
            return true;
        }

        public bool RestartBossRush()
        {
            if (!IsBossRushRun)
                return false;
            return StartBossRush(SelectedHeroIndex);
        }

        public void RecordBossRushRoundClear()
        {
            if (!IsBossRushRun)
                return;
            BossRushClearedRounds = Mathf.Clamp(
                Mathf.Max(BossRushClearedRounds, BossRushRound + 1), 0, BossRushRules.RoundCount);
            if (!AmmoEligibilityRules.AllowsBossRushRecord(ActiveRunAmmoMode))
                return;
            BossRushBestRounds = Mathf.Max(BossRushBestRounds, BossRushClearedRounds);
            PlayerPrefs.SetInt(BossRushBestRoundsKey, BossRushBestRounds);
            if (BossRushClearedRounds >= BossRushRules.RoundCount)
            {
                BossRushCompletions = Mathf.Max(1, BossRushCompletions + 1);
                float elapsed = Stats != null ? Mathf.Max(0f, Stats.ElapsedSeconds) : 0f;
                if (BossRushBestTimeSeconds <= 0f || elapsed < BossRushBestTimeSeconds)
                {
                    BossRushBestTimeSeconds = elapsed;
                    PlayerPrefs.SetFloat(BossRushBestTimeKey, BossRushBestTimeSeconds);
                }
                PlayerPrefs.SetInt(BossRushCompletionsKey, BossRushCompletions);
            }
            PlayerPrefs.Save();
        }

        public bool RecordEndlessRun()
        {
            if (!IsEndlessRun || Stats == null ||
                !AmmoEligibilityRules.AllowsEndlessRecord(ActiveRunAmmoMode))
                return false;
            int wave = Mathf.Max(1, Stats.WaveReached);
            int kills = Mathf.Max(0, Stats.Kills);
            int score = EndlessRules.CalculateScore(wave, kills);
            bool newRecord = score > EndlessBestScore;
            EndlessBestWave = Mathf.Max(EndlessBestWave, wave);
            EndlessBestKills = Mathf.Max(EndlessBestKills, kills);
            EndlessBestScore = Mathf.Max(EndlessBestScore, score);
            PlayerPrefs.SetInt(EndlessBestWaveKey, EndlessBestWave);
            PlayerPrefs.SetInt(EndlessBestKillsKey, EndlessBestKills);
            PlayerPrefs.SetInt(EndlessBestScoreKey, EndlessBestScore);
            PlayerPrefs.Save();
            return newRecord;
        }

        private void LoadBossRushRecords()
        {
            BossRushBestRounds = Mathf.Clamp(PlayerPrefs.GetInt(BossRushBestRoundsKey, 0),
                0, BossRushRules.RoundCount);
            BossRushBestTimeSeconds = Mathf.Max(0f, PlayerPrefs.GetFloat(BossRushBestTimeKey, 0f));
            BossRushCompletions = Mathf.Max(0, PlayerPrefs.GetInt(BossRushCompletionsKey, 0));
        }

        private void LoadEndlessRecords()
        {
            EndlessBestWave = Mathf.Max(0, PlayerPrefs.GetInt(EndlessBestWaveKey, 0));
            EndlessBestKills = Mathf.Max(0, PlayerPrefs.GetInt(EndlessBestKillsKey, 0));
            EndlessBestScore = Mathf.Max(0, PlayerPrefs.GetInt(EndlessBestScoreKey, 0));
        }

        public bool RecordStageClear(StageSpec stage, out LootRewardSpec grantedReward, out bool firstClear)
        {
            return RecordStageClear(stage, out grantedReward, out firstClear, out _);
        }

        public bool RecordStageClear(StageSpec stage, out LootRewardSpec grantedReward, out bool firstClear,
            out bool formalClear)
        {
            bool applied = CampaignRules.ApplyStageClearForMode(Progress, Campaign, stage,
                DifficultyRules.RewardMultiplier(Difficulty), ActiveRunAmmoMode,
                out grantedReward, out firstClear, out formalClear);
            if (!applied)
                return false;
            if (formalClear && stage.Index < Campaign.TotalStages)
                SelectedStageIndex = stage.Index + 1;
            SaveCampaignNow();
            return true;
        }

        public int RecordFailureSalvage(int kills, float damageDealt, int waveReached)
        {
            int credits = CampaignRules.ApplyFailureSalvage(Progress, Campaign, kills, damageDealt, waveReached);
            if (credits > 0 || _fieldSavePending)
                SaveCampaignNow();
            return credits;
        }

        public int AwardFieldLoot(int credits, int alloy = 0, int dataCores = 0)
        {
            if (Progress == null || Campaign == null || IsBossRushRun || IsEndlessRun || IsTrainingRangeRun)
                return 0;
            CampaignRules.Normalize(Progress, Campaign);
            int grantedCredits = Mathf.Max(0, credits);
            int grantedAlloy = Mathf.Max(0, alloy);
            int grantedCores = Mathf.Max(0, dataCores);
            Progress.Credits += grantedCredits;
            Progress.Alloy += grantedAlloy;
            Progress.DataCores += grantedCores;
            if (!_fieldSavePending)
            {
                _fieldSavePending = true;
                _fieldSaveDueAt = Time.unscaledTime + FieldSaveBatchSeconds;
            }
            return grantedCredits;
        }

        public bool BuySupplyUpgrade(SupplyUpgradeKind kind, out int creditCost, out int alloyCost,
            out int dataCoreCost)
        {
            bool bought = CampaignRules.TryBuyUpgrade(Progress, Campaign, kind,
                out creditCost, out alloyCost, out dataCoreCost);
            if (bought)
                SaveCampaignNow();
            return bought;
        }

        public bool ResearchHeavyWeapon(InitialHeavyWeapon weapon, out int creditCost, out int alloyCost,
            out int dataCoreCost)
        {
            bool researched = CampaignRules.TryResearchHeavy(Progress, Campaign, weapon,
                out creditCost, out alloyCost, out dataCoreCost);
            if (researched)
                SaveCampaignNow();
            return researched;
        }

        public bool SetInitialHeavyWeapon(InitialHeavyWeapon weapon)
        {
            bool selected = CampaignRules.TrySetInitialHeavy(Progress, weapon);
            if (selected)
                SaveCampaignNow();
            return selected;
        }

        private void SaveCampaignNow()
        {
            if (Progress == null || Campaign == null)
            {
                _fieldSavePending = false;
                return;
            }
            bool saved = CampaignSaveStore.Save(Progress, Campaign, CampaignSavePath);
            _fieldSavePending = !saved;
            if (!saved)
                _fieldSaveDueAt = Time.unscaledTime + FieldSaveBatchSeconds;
        }

        public void FlushDeferredSave()
        {
            if (!_fieldSavePending)
                return;
            SaveCampaignNow();
        }

        public void SaveCampaignProgress()
        {
            SaveCampaignNow();
        }

        public void SetCampaignSavePath(string path, bool resetProgress = false)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            FlushDeferredSave();
            CampaignSavePath = path;
            if (resetProgress)
            {
                Progress = new CampaignProgress();
                CampaignRules.Normalize(Progress, Campaign);
                SelectedStageIndex = 1;
            }
            else
            {
                Progress = CampaignSaveStore.Load(Campaign, CampaignSavePath);
                SelectedStageIndex = Mathf.Clamp(Progress.HighestUnlockedStage, 1,
                    Mathf.Max(1, Campaign != null ? Campaign.TotalStages : 1));
            }
        }

        public bool StartLanHost(int heroIndex, ushort port)
        {
            if (!Lan)
                return false;
            FlushDeferredSave();
            SelectedHeroIndex = Mathf.Clamp(heroIndex, 0, 3);
            Stats.Reset();
            SetRunMode(false, false, false, false);
            if (!Lan.StartHost(SelectedHeroIndex, port))
                return false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Arena");
            return true;
        }

        public bool StartLanClient(int heroIndex, string address, ushort port)
        {
            if (!Lan)
                return false;
            FlushDeferredSave();
            SelectedHeroIndex = Mathf.Clamp(heroIndex, 0, 3);
            Stats.Reset();
            SetRunMode(false, false, false, false);
            return Lan.StartClient(address, port, SelectedHeroIndex);
        }

        public void EnterLanArenaFromWelcome()
        {
            Stats.Reset();
            SetRunMode(false, false, false, false);
            Time.timeScale = 1f;
            if (SceneManager.GetActiveScene().name != "Arena")
                SceneManager.LoadScene("Arena");
        }

        public void HandleLanRestartAll()
        {
            Time.timeScale = 1f;
            Stats.Reset();
            SetRunMode(false, false, false, false);
            SceneManager.LoadScene("Arena");
        }

        public void OnLanConnectionLost(string reason)
        {
            Time.timeScale = 1f;
            Stats.Reset();
            if (SceneManager.GetActiveScene().name != "MainMenu")
                SceneManager.LoadScene("MainMenu");
        }

        public void RestartArena()
        {
            FlushDeferredSave();
            if (Lan && Lan.IsClient)
            {
                Lan.RequestRestart();
                return;
            }
            if (IsBossRushRun)
            {
                RestartBossRush();
                return;
            }
            if (IsEndlessRun)
            {
                StartEndless(SelectedHeroIndex);
                return;
            }
            if (IsTrainingRangeRun)
            {
                StartTrainingRange(SelectedHeroIndex);
                return;
            }
            Time.timeScale = 1f;
            Stats.Reset();
            CaptureRunAmmoMode();
            if (!Lan || !Lan.IsHost)
                SetRunMode(true, false, false, false);
            if (Lan && Lan.IsHost)
                Lan.BroadcastRestartAll();
            SceneManager.LoadScene("Arena");
        }

        public void ReturnToMenu()
        {
            if (Arena)
                Arena.AwardAbandonSalvage();
            SaveCampaignProgress();
            if (Lan)
                Lan.DisconnectAndCleanup("已离开联机房间");
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        public bool OpenTerminalOnNextMenu { get; private set; }

        /// <summary>失败结算返回主菜单时直接打开作战终端，并保留当前关卡选择。</summary>
        public void ReturnToTerminalAfterFailure(int stageIndex)
        {
            SelectedStageIndex = Mathf.Clamp(stageIndex, 1, Mathf.Max(1, Campaign != null ? Campaign.TotalStages : 1));
            OpenTerminalOnNextMenu = true;
            ReturnToMenu();
        }

        public bool ConsumeOpenTerminalOnMenu()
        {
            bool pending = OpenTerminalOnNextMenu;
            OpenTerminalOnNextMenu = false;
            return pending;
        }

        public void QuitGame()
        {
            PrepareExit();
            Application.Quit();
        }

        private void OnApplicationQuit()
        {
            PrepareExit();
        }

        private void Update()
        {
            if (!_fieldSavePending || Time.unscaledTime < _fieldSaveDueAt)
                return;
            FlushDeferredSave();
        }

        private void PrepareExit()
        {
            if (_exitPrepared)
                return;
            _exitPrepared = true;
            if (Settings != null)
                Settings.Save();
            if (Arena)
                Arena.AwardAbandonSalvage();
            SaveCampaignProgress();
        }

        public void ApplySettings()
        {
            if (Settings == null)
                return;
            Settings.Sanitize();
            ApplyResolution(false);
            GraphicsQualityProfile.ApplyEnvironment(Settings.GraphicsQuality);
            if (Audio)
                Audio.SetMasterVolume(Settings.MasterVolume);
            ApplyChannelVolumes();
        }

        private void ApplyChannelVolumes()
        {
            if (!Audio || Settings == null)
                return;
            Audio.SetChannelVolumes(Settings.CombatSfxVolume, Settings.MusicVolume,
                Settings.AmbientVolume, Settings.UiVolume);
        }

        public void ApplyResolution(bool force)
        {
            if (Settings == null)
                return;
            if (!force && (Application.isEditor || Application.isBatchMode || HasCommandLineScreenOverride()))
                return;

            List<Vector2Int> options = GameSettings.GetResolutionOptions();
            Vector2Int wanted = new Vector2Int(Settings.ResolutionWidth, Settings.ResolutionHeight);
            if (options.Count > 0 && !options.Contains(wanted))
            {
                wanted = options[options.Count - 1];
                Settings.ResolutionWidth = wanted.x;
                Settings.ResolutionHeight = wanted.y;
                Settings.Save();
            }
            if (wanted.x < 640 || wanted.y < 360 || (Screen.width == wanted.x && Screen.height == wanted.y))
                return;
            Screen.SetResolution(wanted.x, wanted.y, Screen.fullScreenMode);
        }

        private static bool HasCommandLineScreenOverride()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-screen-width", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(args[i], "-screen-height", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void SetRunMode(bool campaign, bool bossRush, bool endless, bool training)
        {
            IsCampaignRun = campaign;
            IsBossRushRun = bossRush;
            IsEndlessRun = endless;
            IsTrainingRangeRun = training;
            BossRushRound = 0;
            BossRushClearedRounds = 0;
        }

        private static string ResolveCampaignSavePath()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], "-bpSavePath", StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return CampaignSaveStore.DefaultPath;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (Lan)
                Lan.Dispose();
            if (s_Instance == this)
                s_Instance = null;
        }
    }
}
