using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public sealed partial class ArenaController : MonoBehaviour
    {
        private BreachGame _game;
#if UNITY_EDITOR || BP_ENABLE_DIAGNOSTICS
        private bool _diagnosticManualTicks;
#endif
        private ArenaLayout _layout;
        private readonly List<EnergyWall> _walls = new List<EnergyWall>(4);
        private readonly List<Projectile> _projectiles = new List<Projectile>(8);
        private readonly List<Pickup> _pickups = new List<Pickup>(4);
        private readonly List<HealBeacon> _beacons = new List<HealBeacon>(2);
        private readonly List<PlayerController> _tickPlayers = new List<PlayerController>(4);
        private readonly List<EnemyController> _tickEnemies = new List<EnemyController>(32);
        private readonly List<Projectile> _tickProjectiles = new List<Projectile>(16);
        private readonly List<EnergyWall> _tickWalls = new List<EnergyWall>(8);
        private readonly List<HealBeacon> _tickBeacons = new List<HealBeacon>(4);
        private readonly List<Pickup> _tickPickups = new List<Pickup>(8);
        private readonly List<TrainingTarget> _trainingTargets = new List<TrainingTarget>(8);
        private readonly List<KeyValuePair<int, Pickup>> _tickRemotePickups =
            new List<KeyValuePair<int, Pickup>>(LanProtocol.MaxSnapshotPickups);
        private readonly Dictionary<int, EnemyController> _remoteEnemies =
            new Dictionary<int, EnemyController>(LanProtocol.MaxSnapshotEnemies);
        private readonly Dictionary<int, Pickup> _remotePickups =
            new Dictionary<int, Pickup>(LanProtocol.MaxSnapshotPickups);
        private readonly List<int> _remoteRemoveBuffer = new List<int>(LanProtocol.MaxSnapshotEnemies);
        private readonly Dictionary<EnemyKind, EnemySpec> _enemySpecs = new Dictionary<EnemyKind, EnemySpec>();
        private EnemySpec[] _enemySpecArray;
        private HudController _hud;
        private bool _paused;
        private bool _ended;
        private bool _victory;
        private PlayerController _lanProxy;
        private GameObject _remoteHostAvatar;
        private int _nextEnemyNetId = 1;
        private int _nextPickupNetId = 1;
        private bool _clientDeathShown;
        private bool _hasAppliedSnapshot;
        private StageInteractable _stageDevice;
        private bool _stageDeviceActivated;
        private CampaignSpec _campaign;
        private StageSpec _stage;
        private LootRewardSpec _lastReward;
        private bool _lastRewardFirstClear;
        private bool _lastRewardFormalClear = true;
        private bool _abandonSalvageAwarded;
        private int _lastFailureSalvageCredits;
        private int _dropSequence;
        private AiDifficultyProfile _aiProfile = AiTactics.ProfileFor(1f);
        private readonly KillChainTracker _killChain = new KillChainTracker();
        private EnemyController _bountyEnemy;
        private bool _bountyEnabled;
        private bool _bountyAssigned;
        private int _bountyWaveIndex = -1;
        private int _bountyCredits;
        private bool _resolvingOverdriveBurst;
        private bool _runRecorded;
        private int _trainingHits;
        private int _trainingHeadshots;
        private int _trainingScore;
        private string _lastTrainingTarget = string.Empty;
        private EndlessUpgradePanel _endlessUpgradePanel;
        private EndlessUpgradeDefinition[] _endlessChoices;
        private int[] _endlessUpgradeStacks;
        private int _endlessSelectionsRemaining;
        private int _endlessSelectionWave;
        private int _endlessZoneIndex = -1;
        private string _endlessZoneLabel = "外环接驳训练区";
        private StageSpec _endlessActiveZoneStage;
        private int _pendingEliteUpgradeSelections;
        private int _endlessEliteSpawnedWave;
        private int _endlessChoiceSequence;

        public BreachGame Game => _game;
        public SessionStats Stats => _game != null ? _game.Stats : null;
        public PlayerController Player { get; private set; }
        public WaveManager Wave { get; private set; }
        public Transform DynamicRoot { get; private set; }
        public bool IsPaused => _paused;
        public bool IsEnded => _ended;
        public bool Victory => _victory;
        public int ActiveProjectileCount => _projectiles.Count;
        public int ActiveWallCount => _walls.Count;
        public int ActiveBeaconCount => _beacons.Count;
        public bool IsLanHost => _game != null && _game.Lan != null && _game.Lan.IsHost;
        public bool IsLanClient => _game != null && _game.Lan != null && _game.Lan.IsClient;
        public PlayerController LanProxy => _lanProxy;
        public List<Pickup> ActivePickups => _pickups;
        public IReadOnlyList<Vector3> EnemySpawnPoints => _layout.EnemySpawns;
        public Vector3 LanClientSpawnPosition => _layout.PlayerStart + new Vector3(2.6f, 0f, 0f);
        public StageSpec CurrentStage => _stage;
        public bool IsCampaignMode => _stage != null && !IsLanHost && !IsLanClient &&
                                      _game != null && !_game.IsBossRushRun && !_game.IsEndlessRun &&
                                      !_game.IsTrainingRangeRun;
        public bool IsBossRushMode => _stage != null && !IsLanHost && !IsLanClient &&
                                      _game != null && _game.IsBossRushRun;
        public bool IsEndlessMode => !IsLanHost && !IsLanClient && _game != null && _game.IsEndlessRun;
        public bool IsTrainingMode => !IsLanHost && !IsLanClient && _game != null &&
                                      _game.IsTrainingRangeRun;
        public int BossRushRoundNumber => _game != null ? _game.BossRushRound + 1 : 0;
        public int BossRushTotalRounds => BossRushRules.RoundCount;
        public int CampaignStageIndex => _stage != null ? _stage.Index : 0;
        public int CampaignTotalStages => _campaign != null ? _campaign.TotalStages : 0;
        public bool HasStageDevice => _stageDevice != null && _stageDevice.IsAlive;
        public StageInteractable StageDevice => _stageDevice;
        public bool StageDeviceActivated => _stageDeviceActivated;
        public StageLayoutVariant LayoutVariant => _layout != null ? _layout.Variant : StageLayoutVariant.Standard;
        public LootRewardSpec LastReward => _lastReward;
        public bool LastRewardFirstClear => _lastRewardFirstClear;
        public bool LastRewardFormalClear => _lastRewardFormalClear;
        public int LastFailureSalvageCredits => _lastFailureSalvageCredits;
        public string LastToastMessage { get; private set; } = string.Empty;
        public AiDifficultyProfile AiProfile => _aiProfile;
        public int KillChainCount => _killChain.Count;
        public float KillChainRemaining => _killChain.Remaining;
        public int SummonedEscortCount { get; private set; }
        public bool BountyActive => _bountyEnabled && _bountyAssigned && _bountyEnemy != null &&
                                    _bountyEnemy.IsAlive;
        public EnemyController BountyTarget => _bountyEnemy;
        public int BountyCredits => _bountyCredits;
        public int BountyWaveIndex => _bountyWaveIndex;
        public IReadOnlyList<TrainingTarget> TrainingTargets => _trainingTargets;
        public int TrainingHits => _trainingHits;
        public int TrainingHeadshots => _trainingHeadshots;
        public int TrainingScore => _trainingScore;
        public string LastTrainingTarget => _lastTrainingTarget;
        public bool IsEndlessChoiceOpen => _endlessUpgradePanel && _endlessUpgradePanel.IsOpen;
        public int EndlessSelectionsRemaining => _endlessSelectionsRemaining;
        public int EndlessZoneIndex => Mathf.Max(0, _endlessZoneIndex);
        public string EndlessZoneLabel => _endlessZoneLabel;
        public int PendingEliteUpgradeSelections => _pendingEliteUpgradeSelections;
        public IReadOnlyList<EndlessUpgradeDefinition> CurrentEndlessChoices => _endlessChoices;
        public int[] EndlessUpgradeStacks => _endlessUpgradeStacks;
        public int StaticBatchCombinedRenderers => _layout != null ? _layout.StaticBatchCombinedRenderers : 0;
        public int StaticBatchCount => _layout != null ? _layout.StaticBatchCount : 0;

        public int AliveEnemyCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                {
                    EnemyController enemy = RuntimeRegistry.Enemies[i];
                    if (enemy && enemy.IsAlive)
                        count++;
                }
                return count;
            }
        }

        public void Initialize(BreachGame game)
        {
            _game = game;
#if UNITY_EDITOR || BP_ENABLE_DIAGNOSTICS
            // 自动试玩自己按固定步长推进战斗，避免真实帧间隔再叠加一次时长征。
            _diagnosticManualTicks = BuildSmokeRunner.IsRequested();
#endif
            _ended = false;
            _paused = false;
            _clientDeathShown = false;
            _hasAppliedSnapshot = false;
            _stageDevice = null;
            _stageDeviceActivated = false;
            _nextEnemyNetId = 1;
            _nextPickupNetId = 1;
            _abandonSalvageAwarded = false;
            _lastFailureSalvageCredits = 0;
            _lastRewardFormalClear = true;
            _dropSequence = 0;
            SummonedEscortCount = 0;
            _bountyEnemy = null;
            _bountyEnabled = false;
            _bountyAssigned = false;
            _bountyWaveIndex = -1;
            _bountyCredits = 0;
            _resolvingOverdriveBurst = false;
            _runRecorded = false;
            _trainingHits = 0;
            _trainingHeadshots = 0;
            _trainingScore = 0;
            _lastTrainingTarget = string.Empty;
            _endlessUpgradeStacks = new int[EndlessProgressionRules.UpgradeCount];
            _endlessSelectionsRemaining = 0;
            _endlessSelectionWave = 0;
            _endlessZoneIndex = -1;
            _endlessZoneLabel = "外环接驳训练区";
            _endlessActiveZoneStage = null;
            _pendingEliteUpgradeSelections = 0;
            _endlessEliteSpawnedWave = 0;
            _endlessChoiceSequence = 0;
            _endlessChoices = null;
            _trainingTargets.Clear();
            LastToastMessage = string.Empty;
            _campaign = game.Campaign;
            bool lanSession = IsLanHost || IsLanClient;
            if (!lanSession && _campaign != null && game.IsBossRushRun)
                _stage = BossRushRules.CreateRound(_campaign, game.BossRushRound);
            else
                _stage = !lanSession && game.IsCampaignRun && _campaign != null
                    ? _campaign.GetStage(game.SelectedStageIndex)
                    : null;
            _aiProfile = AiTactics.ProfileFor(_stage != null ? _stage.AiDifficulty : 1f);
            _killChain.Reset();
            RuntimeRegistry.RemoveDestroyedReferences();
            Layers.ConfigureCollisionMatrix();
            GameObject dynamicRoot = new GameObject("动态对象");
            dynamicRoot.transform.SetParent(transform, false);
            DynamicRoot = dynamicRoot.transform;
            _layout = ArenaBuilder.Build(transform, _stage);
            if (_layout.HasStageDevice && _stage != null && _stage.DeviceEffect != StageDeviceEffect.None)
            {
                _stageDevice = StageInteractable.Create(this, DynamicRoot, _layout.StageDevicePosition,
                    _stage.DeviceEffect, StageDeviceHealth(_stage));
                if (_stageDevice)
                {
                    Vector3 toPlayer = _layout.PlayerStart - _layout.StageDevicePosition;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.01f)
                        _stageDevice.transform.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                }
            }

            GameObject playerObject = new GameObject("玩家");
            playerObject.transform.SetParent(transform, false);
            playerObject.AddComponent<CharacterController>();
            Player = playerObject.AddComponent<PlayerController>();
            HeroSpec[] heroes = game.Config.GetHeroSpecs();
            bool lanClient = IsLanClient && game.Lan.HasWelcome;
            if (lanClient)
            {
                int clientHero = Mathf.Clamp(game.Lan.ClientHeroIndex, 0, heroes.Length - 1);
                HeroSpec clientSpec = heroes[clientHero];
                LanWelcome welcome = game.Lan.ClientWelcome;
                Player.InitializeClientLocal(this, clientSpec, welcome.SpawnPosition,
                    Mathf.Max(1, (int)welcome.Slot), clientHero);
            }
            else
            {
                HeroSpec hero = heroes[Mathf.Clamp(game.SelectedHeroIndex, 0, heroes.Length - 1)];
                Player.Initialize(this, hero, _layout.PlayerStart);
                if (IsCampaignMode && _stage != null && game.Progress != null)
                {
                    Player.Weapons.ConfigureCampaignInitialHeavy(
                        CampaignRules.ResolveInitialHeavy(game.Progress));
                    Player.ApplyCampaignSupplies(game.Progress.ArmorLevel, game.Progress.AmmoLevel);
                }
            }
            if (_stage != null)
                Player.ApplyStageRule(_stage.Rule);
            else if (IsEndlessMode)
            {
                _endlessActiveZoneStage = EndlessRules.CreateZoneStage(1);
                _endlessZoneIndex = 0;
                _endlessZoneLabel = _endlessActiveZoneStage.DisplayName;
            }
            ApplyAmmoModeToWeapons(Player.Weapons);
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
                if (RuntimeRegistry.Players[i] != Player)
                    ApplyAmmoModeToWeapons(RuntimeRegistry.Players[i].Weapons);

            GameObject hudObject = new GameObject("战斗界面控制器");
            hudObject.transform.SetParent(transform, false);
            _hud = hudObject.AddComponent<HudController>();
            _hud.Build(game, this, ResumeGame, RestartGame, ReturnToMenu, AdvanceToNextStage,
                AdjustLoadoutAfterFailure);
            _endlessUpgradePanel = gameObject.AddComponent<EndlessUpgradePanel>();
            _endlessUpgradePanel.Build(transform, ChooseEndlessUpgrade);

            _enemySpecArray = game.Config.GetEnemySpecs();
            _enemySpecs.Clear();
            for (int i = 0; i < _enemySpecArray.Length; i++)
                _enemySpecs[_enemySpecArray[i].Kind] = _enemySpecArray[i];

            WaveSpec[] waveSpecs = _stage != null && _stage.Waves != null && _stage.Waves.Length > 0
                ? _stage.Waves
                : game.Config.GetWaveSpecs();
            System.Func<int, WaveSpec> endlessFactory = IsEndlessMode ? EndlessRules.CreateWave : null;
            Wave = new WaveManager(this, _layout, waveSpecs, _enemySpecArray, endlessFactory);
            game.Input.EnterGameplayMode();
            if (lanClient)
            {
                Wave.ConfigureClient();
                ShowToast("已加入局域网合作：当前使用竞技场地图，不含战役关卡与终端机制", 4.5f);
                return;
            }
            if (IsTrainingMode)
            {
                ConfigureTrainingRange();
                ShowToast("训练靶场：全部武器已解锁 · 备弹无限 · 命中头部双倍积分", 5f);
                return;
            }
            Wave.Start();
            if (IsCampaignMode && _stage != null && _stage.Index == 3)
            {
                _hud.ShowStageBriefing("第 3 关战术提示",
                    "先清侧翼包抄的敌人，再处理正面目标；看到地面扇形预警或敌人举刀时先撤离范围。遇到重装单位先找掩体，集中火力逐个击破，不要站在开阔处换弹。",
                    8f);
            }
            if (IsLanHost)
                ShowToast("主机房间已创建，等待队友加入… 局域网合作使用竞技场地图，不含战役关卡与终端机制", 4.5f);
        }

        private static float StageDeviceHealth(StageSpec stage)
        {
            int stageIndex = stage != null ? stage.Index : 1;
            return Mathf.Clamp(120f - Mathf.Max(0, stageIndex - 1) * 4f, 80f, 120f);
        }

        private void Update()
        {
            if (_game == null || _hud == null)
                return;
            BreachInput input = _game.Input;
            float unscaledDelta = Time.unscaledDeltaTime;

            if (_ended)
            {
                _hud.Refresh(unscaledDelta, false);
                return;
            }

            if (IsEndlessChoiceOpen)
            {
                _hud.Refresh(unscaledDelta, false);
                return;
            }

            if (_paused)
            {
                if (input.UiCancelPressedThisFrame)
                {
                    if (_hud.SettingsOpen)
                        _hud.CloseSettings();
                    else
                        ResumeGame();
                }
                // 联机覆盖暂停不冻结世界，避免另一名玩家在主机暂停时被敌人单方面攻击。
                if (_paused && (IsLanHost || IsLanClient))
                    TickGame(Time.deltaTime);
                _hud.Refresh(unscaledDelta, false);
                return;
            }

            if (input.PausePressedThisFrame)
            {
                PauseGame();
                _hud.Refresh(unscaledDelta, false);
                return;
            }

#if UNITY_EDITOR || BP_ENABLE_DIAGNOSTICS
            if (_diagnosticManualTicks)
            {
                _hud.Refresh(unscaledDelta, input.ScoreboardHeld);
                return;
            }
#endif
            float deltaTime = Time.deltaTime;
            TickGame(deltaTime);
            _hud.Refresh(unscaledDelta, input.ScoreboardHeld);
        }

        public void TickGame(float deltaTime)
        {
            if (_ended || deltaTime <= 0f || Player == null)
                return;
            if (_paused && !IsLanHost && !IsLanClient)
                return;

            bool clientMode = IsLanClient;
            if (!clientMode)
            {
                _game.Stats.ElapsedSeconds += deltaTime;
                _killChain.Tick(deltaTime);
            }

            _tickPlayers.Clear();
            _tickPlayers.AddRange(RuntimeRegistry.Players);
            for (int i = _tickPlayers.Count - 1; i >= 0; i--)
            {
                PlayerController participant = _tickPlayers[i];
                if (participant)
                    participant.Tick(deltaTime);
            }

            _tickEnemies.Clear();
            _tickEnemies.AddRange(RuntimeRegistry.Enemies);
            for (int i = _tickEnemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = _tickEnemies[i];
                if (!enemy)
                    continue;
                if (clientMode)
                {
                    if (enemy.IsRemoteView)
                        enemy.TickRemote(deltaTime);
                }
                else if (!enemy.IsRemoteView)
                {
                    enemy.Tick(deltaTime);
                }
            }

            if (clientMode)
            {
                _tickRemotePickups.Clear();
                foreach (KeyValuePair<int, Pickup> pair in _remotePickups)
                    _tickRemotePickups.Add(pair);
                for (int i = 0; i < _tickRemotePickups.Count; i++)
                {
                    KeyValuePair<int, Pickup> pair = _tickRemotePickups[i];
                    if (pair.Value)
                        pair.Value.Tick(deltaTime);
                }
                if (Wave != null)
                    Wave.TickClientPresentation(deltaTime);
                return;
            }

            _tickProjectiles.Clear();
            _tickProjectiles.AddRange(_projectiles);
            for (int i = _tickProjectiles.Count - 1; i >= 0; i--)
                if (_tickProjectiles[i])
                    _tickProjectiles[i].Tick(deltaTime);
            _tickWalls.Clear();
            _tickWalls.AddRange(_walls);
            for (int i = _tickWalls.Count - 1; i >= 0; i--)
                if (_tickWalls[i])
                    _tickWalls[i].Tick(deltaTime);
            _tickBeacons.Clear();
            _tickBeacons.AddRange(_beacons);
            for (int i = _tickBeacons.Count - 1; i >= 0; i--)
                if (_tickBeacons[i])
                    _tickBeacons[i].Tick(deltaTime);
            _tickPickups.Clear();
            _tickPickups.AddRange(_pickups);
            for (int i = _tickPickups.Count - 1; i >= 0; i--)
            {
                Pickup pickup = _tickPickups[i];
                if (!pickup)
                    continue;
                pickup.Tick(deltaTime);
                for (int p = _tickPlayers.Count - 1; p >= 0; p--)
                {
                    PlayerController participant = _tickPlayers[p];
                    if (participant && pickup.TryCollect(participant))
                        break;
                }
            }
            if (Wave != null)
                Wave.Tick(deltaTime);
        }

        public EnemyController SpawnEnemy(EnemyKind kind, Vector3 position)
        {
            if (!_enemySpecs.TryGetValue(kind, out EnemySpec spec))
                spec = _enemySpecArray[0];
            int endlessWave = IsEndlessMode && Wave != null ? Wave.CurrentWaveNumber : 0;
            DifficultyMode difficulty = _game != null ? _game.Difficulty : DifficultyMode.Standard;
            if (IsLanHost || IsLanClient)
                difficulty = DifficultyMode.Standard;
            spec = ScaleEnemySpec(spec, _stage, difficulty,
                endlessWave);
            if (endlessWave > 0 && !spec.IsBoss && _endlessEliteSpawnedWave != endlessWave &&
                EndlessProgressionRules.IsEliteEventWave(endlessWave))
            {
                EliteAffix affix = EndlessProgressionRules.EliteAffixForWave(endlessWave);
                if (affix != EliteAffix.None)
                {
                    spec = EndlessProgressionRules.ApplyEliteAffix(spec, affix, endlessWave);
                    _endlessEliteSpawnedWave = endlessWave;
                }
            }
            GameObject enemyObject = new GameObject("敌人_" + spec.DisplayName);
            enemyObject.transform.SetParent(DynamicRoot, false);
            EnemyController controller = enemyObject.AddComponent<EnemyController>();
            controller.Initialize(this, spec, position, Player);
            controller.NetId = _nextEnemyNetId++;
            return controller;
        }

        public void PrepareWave(int waveIndex, WaveSpec wave)
        {
            if (!IsEndlessMode)
                return;
            int waveNumber = Mathf.Max(1, waveIndex + 1);
            _aiProfile = AiTactics.ProfileFor(EndlessRules.AiDifficulty(waveNumber));
            _endlessEliteSpawnedWave = 0;
        }

        /// <summary>波次开始时决定是否投放悬赏目标；第一关保留为教学波，不抢开局提示。</summary>
        public void PrepareWaveBounty(int waveIndex, int totalEnemies)
        {
            _bountyEnemy = null;
            _bountyEnabled = false;
            _bountyAssigned = false;
            _bountyWaveIndex = waveIndex;
            _bountyCredits = 0;
            if (!IsCampaignMode || _stage == null || _stage.Index <= 1 || totalEnemies < 3)
                return;
            _bountyEnabled = true;
            _bountyCredits = 10 + _stage.Index * 2;
        }

        /// <summary>每波只标记第一名普通敌人，后续增援、召唤物和首领不会被重复标成悬赏。</summary>
        public void NotifyWaveEnemySpawned(EnemyController enemy)
        {
            if (!_bountyEnabled || _bountyAssigned || !enemy || !enemy.IsAlive ||
                enemy.Spec == null || enemy.Spec.IsBoss)
                return;
            _bountyAssigned = true;
            _bountyEnemy = enemy;
            enemy.PromoteToBounty();
            ShowToast("悬赏目标已标记 · 击破可得 +" + _bountyCredits + " 信用点与 20% 终极充能", 3.2f);
        }

        public void NotifyEscortSpawned()
        {
            SummonedEscortCount++;
        }

        public void ActivateStageDevice(StageDeviceEffect effect, Vector3 position)
        {
            if (_stageDeviceActivated || _game == null)
                return;
            _stageDeviceActivated = true;
            PlayerController player = Player;
            int affected = 0;
            switch (effect)
            {
                case StageDeviceEffect.SupplyCache:
                {
                    bool applied = false;
                    foreach (PlayerController participant in StagePlayers())
                    {
                        participant.RestoreStageSupply(0.35f, 25f);
                        applied = true;
                    }
                    if (applied)
                        _game.Audio.Play(Sfx.Pickup, 0.95f, 0.92f);
                    ShowToast("战术终端：补给缓存已开启，恢复 25 生命与 35% 备弹");
                    break;
                }
                case StageDeviceEffect.OverdrivePulse:
                {
                    bool applied = false;
                    foreach (PlayerController participant in StagePlayers())
                    {
                        participant.GrantStageOverdrive(10f);
                        applied = true;
                    }
                    if (applied)
                        _game.Audio.Play(Sfx.Ability, 0.95f, 1.08f);
                    ShowToast("战术终端：超载脉冲启动 10 秒");
                    break;
                }
                case StageDeviceEffect.JammerPulse:
                    affected = ApplyDeviceSlow(position, 20f, 0.65f, 6f, false);
                    _game.Audio.Play(Sfx.Ability, 0.92f, 0.84f);
                    ShowToast("战术终端：干扰脉冲压制 " + affected + " 名敌人");
                    break;
                case StageDeviceEffect.CoolantBurst:
                    affected = ApplyDeviceSlow(position, 24f, 0.72f, 7f, false);
                    _game.Audio.Play(Sfx.Ability, 0.92f, 1.15f);
                    ShowToast("战术终端：冷却泄压冻结并标记 " + affected + " 名敌人");
                    break;
                case StageDeviceEffect.BossDisruptor:
                    affected = ApplyDeviceSlow(position, 24f, 0.75f, 6f, true);
                    ApplyDeviceDamage(position, 24f, 45f, player, "首领干扰器", true);
                    _game.Audio.Play(Sfx.Warning, 0.85f, 0.82f);
                    ShowToast(affected > 0
                        ? "战术终端：首领干扰器压制 " + affected + " 名敌人并打断首领"
                        : "战术终端：区域干扰已触发");
                    break;
                case StageDeviceEffect.AirdropBeacon:
                {
                    int spawned = 0;
                    PickupKind[] kinds =
                    {
                        PickupKind.MiniMedical, PickupKind.MiniAmmo, PickupKind.CreditChip
                    };
                    for (int i = 0; i < kinds.Length; i++)
                    {
                        Vector3 drop = FindDropPosition(position, i, kinds.Length);
                        RegisterPickup(Pickup.Create(this, kinds[i], drop + Vector3.up * 0.42f));
                        spawned++;
                    }
                    _game.Audio.Play(Sfx.Pickup, 0.95f, 0.88f);
                    ShowToast("战术终端：空投信标已投放 " + spawned + " 份应急物资");
                    break;
                }
                case StageDeviceEffect.ArcDischarge:
                    affected = ApplyDeviceSlow(position, 18f, 0.45f, 4f, false);
                    ApplyDeviceDamage(position, 18f, 70f, player, "电弧终端");
                    _game.Audio.Play(Sfx.Ability, 0.95f, 0.74f);
                    ShowToast("战术终端：电弧放电命中 " + affected + " 名敌人");
                    break;
                case StageDeviceEffect.ShieldGenerator:
                {
                    bool applied = false;
                    foreach (PlayerController participant in StagePlayers())
                    {
                        participant.GrantStageShield(70f, 18f);
                        applied = true;
                    }
                    if (applied)
                        _game.Audio.Play(Sfx.Ability, 0.92f, 1.10f);
                    ShowToast("战术终端：护盾发生器提供 70 点临时护盾");
                    break;
                }
                case StageDeviceEffect.NanoRepair:
                {
                    bool applied = false;
                    foreach (PlayerController participant in StagePlayers())
                    {
                        participant.RestoreStageSupply(0.55f, 55f);
                        participant.GrantStageShield(35f, 12f);
                        applied = true;
                    }
                    if (applied)
                        _game.Audio.Play(Sfx.Pickup, 0.96f, 1.02f);
                    ShowToast("战术终端：纳米修复恢复 55 生命、55% 备弹并补充护盾");
                    break;
                }
                case StageDeviceEffect.BountyScanner:
                {
                    affected = MarkAllEnemies(12f);
                    foreach (PlayerController participant in StagePlayers())
                    {
                        if (participant.Abilities)
                            participant.Abilities.GrantUltimateCharge(35f);
                    }
                    _game.Audio.Play(Sfx.Warning, 0.86f, 1.05f);
                    ShowToast("战术终端：赏金扫描标记 " + affected + " 名敌人，终极充能 +35%");
                    break;
                }
                default:
                    ShowToast("战术终端已触发");
                    break;
            }
        }

        private IEnumerable<PlayerController> StagePlayers()
        {
            bool yielded = false;
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
            {
                PlayerController participant = RuntimeRegistry.Players[i];
                if (!participant || !participant.IsAlive)
                    continue;
                yielded = true;
                yield return participant;
            }
            if (!yielded && Player && Player.IsAlive)
                yield return Player;
        }

        private static bool HasLineOfSight(Vector3 origin, Vector3 target)
        {
            Vector3 from = origin + Vector3.up * 0.55f;
            return !Physics.Linecast(from, target, Layers.GroundMask | (1 << Layers.EnergyWall), QueryTriggerInteraction.Ignore);
        }

        private int ApplyDeviceSlow(Vector3 origin, float radius, float fraction, float duration, bool preferBoss)
        {
            int affected = 0;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive || Vector3.Distance(enemy.transform.position, origin) > radius)
                    continue;
                Vector3 target = enemy.AimTransform ? enemy.AimTransform.position : enemy.transform.position + Vector3.up * 0.9f;
                if (!HasLineOfSight(origin, target))
                    continue;
                bool boss = enemy.Spec != null && enemy.Spec.IsBoss;
                float appliedDuration = preferBoss && boss ? Mathf.Min(duration, 2.5f) : duration;
                enemy.ApplySlow(fraction, appliedDuration, "战术终端");
                enemy.SetMarked(appliedDuration + 2f);
                enemy.SetRevealed(appliedDuration + 2f);
                if (preferBoss && boss)
                    enemy.InterruptAttack();
                affected++;
            }
            return affected;
        }

        private int MarkAllEnemies(float duration)
        {
            int affected = 0;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive)
                    continue;
                enemy.SetMarked(duration);
                enemy.SetRevealed(duration);
                affected++;
            }
            return affected;
        }

        private static void ApplyDeviceDamage(Vector3 origin, float radius, float amount,
            PlayerController sourcePlayer, string sourceName, bool bossesOnly = false)
        {
            for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive || Vector3.Distance(enemy.transform.position, origin) > radius)
                    continue;
                if (bossesOnly && (enemy.Spec == null || !enemy.Spec.IsBoss))
                    continue;
                Vector3 point = enemy.AimTransform ? enemy.AimTransform.position : enemy.transform.position;
                if (!HasLineOfSight(origin, point))
                    continue;
                DamageInfo info = new DamageInfo
                {
                    SourceTeam = Team.PlayerTeam,
                    PlayerSource = sourcePlayer,
                    Amount = amount,
                    Point = point,
                    Direction = Vector3.down,
                    HitZone = HitZoneType.Torso,
                    SourceName = sourceName,
                    FromAbility = true
                };
                DamageSystem.Apply(enemy, in info);
            }
        }

        private static EnemySpec ScaleEnemySpec(EnemySpec source, StageSpec stage, DifficultyMode difficulty,
            int endlessWave)
        {
            bool boss = source.Kind == EnemyKind.Boss;
            float health = stage != null
                ? SurvivalBalanceRules.CampaignHealthCurve(stage.EnemyHealthMultiplier, stage.Index) *
                  (boss ? stage.BossHealthMultiplier : 1f)
                : 1f;
            float damage = stage != null
                ? stage.EnemyDamageMultiplier * (boss ? stage.BossDamageMultiplier : 1f)
                : 1f;
            BossPattern pattern = boss && stage != null && stage.IsBossStage
                ? stage.BossPattern
                : source.BossPattern;
            string displayName = boss && stage != null && stage.IsBossStage
                ? stage.BossName
                : source.DisplayName;
            if (endlessWave > 0)
            {
                health = EndlessRules.EnemyHealthMultiplier(endlessWave) *
                         (boss ? EndlessRules.BossHealthMultiplier(endlessWave) : 1f);
                damage = EndlessRules.EnemyDamageMultiplier(endlessWave) *
                         (boss ? EndlessRules.BossDamageMultiplier(endlessWave) : 1f);
                if (boss)
                {
                    pattern = EndlessRules.BossPatternForWave(endlessWave);
                    displayName = CampaignRules.BossPatternLabel(pattern);
                }
            }
            health *= DifficultyRules.EnemyHealthMultiplier(difficulty);
            damage *= DifficultyRules.EnemyDamageMultiplier(difficulty);
            EnemySpec result = source.Clone();
            result.BossPattern = pattern;
            result.DisplayName = displayName;
            result.MaxHealth = source.MaxHealth * Mathf.Max(0.1f, health);
            result.DamagePerShot = source.DamagePerShot * Mathf.Max(0.1f, damage);
            result.ElementDps = source.ElementDps * Mathf.Max(0.1f, damage);
            return result;
        }

        private void ApplyAmmoModeToWeapons(WeaponController weapons)
        {
            if (!weapons || !_game)
                return;
            AmmoMode mode = _game.AmmoMode;
            weapons.SetInfiniteReserve(AmmoModeRules.HasInfiniteReserve(mode, IsTrainingMode));
            weapons.SetInfiniteMagazine(AmmoModeRules.HasInfiniteMagazine(mode, IsTrainingMode));
        }

        /// <summary>主机为客户端玩家创建可被敌人感知、可拾取补给的代理角色。</summary>

        public void RefreshWaveSupplies(int waveIndex)
        {
            ClearNonDropPickups();
            if (_layout.MedicalPickups.Count >= 2)
            {
                int first = waveIndex % _layout.MedicalPickups.Count;
                int second = (first + 1) % _layout.MedicalPickups.Count;
                RegisterPickup(Pickup.Create(this, PickupKind.Medical, _layout.MedicalPickups[first] + Vector3.up * 0.42f));
                RegisterPickup(Pickup.Create(this, PickupKind.Medical, _layout.MedicalPickups[second] + Vector3.up * 0.42f));
            }
            if (_layout.AmmoPickups.Count >= 2)
            {
                int first = waveIndex % _layout.AmmoPickups.Count;
                int second = (first + 1) % _layout.AmmoPickups.Count;
                RegisterPickup(Pickup.Create(this, PickupKind.Ammo, _layout.AmmoPickups[first] + Vector3.up * 0.42f));
                RegisterPickup(Pickup.Create(this, PickupKind.Ammo, _layout.AmmoPickups[second] + Vector3.up * 0.42f));
            }
            if (_layout.WeaponPickups.Count > 0 && NeedsWeaponPickup(2))
            {
                int weaponPoint = waveIndex % _layout.WeaponPickups.Count;
                RegisterPickup(Pickup.Create(this, PickupKind.WeaponShotgun,
                    _layout.WeaponPickups[weaponPoint] + Vector3.up * 0.42f));
            }
            if (_layout.RailPickups.Count > 0 && NeedsWeaponPickup(3))
            {
                int weaponPoint = (waveIndex + 1) % _layout.RailPickups.Count;
                RegisterPickup(Pickup.Create(this, PickupKind.WeaponRailgun,
                    _layout.RailPickups[weaponPoint] + Vector3.up * 0.42f));
            }
            if (_layout.RailPickups.Count > 0 && NeedsWeaponPickup(4))
            {
                int weaponPoint = waveIndex % _layout.RailPickups.Count;
                RegisterPickup(Pickup.Create(this, PickupKind.WeaponSniper,
                    _layout.RailPickups[weaponPoint] + Vector3.up * 0.42f));
            }
            if (_stage != null && _stage.IsBossStage && waveIndex >= _stage.TotalWaves - 1)
            {
                if (_layout.MedicalPickups.Count > 0)
                {
                    int index = (waveIndex + 2) % _layout.MedicalPickups.Count;
                    RegisterPickup(Pickup.Create(this, PickupKind.Medical,
                        _layout.MedicalPickups[index] + Vector3.up * 0.42f));
                }
                if (_layout.AmmoPickups.Count > 0)
                {
                    int index = (waveIndex + 2) % _layout.AmmoPickups.Count;
                    RegisterPickup(Pickup.Create(this, PickupKind.Ammo,
                        _layout.AmmoPickups[index] + Vector3.up * 0.42f));
                }
            }
        }

        private bool NeedsWeaponPickup(int weaponIndex)
        {
            bool checkedParticipant = false;
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
            {
                PlayerController participant = RuntimeRegistry.Players[i];
                if (!participant || !participant.Weapons)
                    continue;
                checkedParticipant = true;
                if (!participant.Weapons.IsWeaponUnlocked(weaponIndex))
                    return true;
            }
            return !checkedParticipant && Player && Player.Weapons && !Player.Weapons.IsWeaponUnlocked(weaponIndex);
        }

        private void ClearPickups()
        {
            for (int i = 0; i < _pickups.Count; i++)
                if (_pickups[i])
                    Destroy(_pickups[i].gameObject);
            _pickups.Clear();
        }

        private void ClearNonDropPickups()
        {
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                Pickup pickup = _pickups[i];
                if (pickup && pickup.IsEnemyDrop)
                    continue;
                if (pickup)
                    Destroy(pickup.gameObject);
                _pickups.RemoveAt(i);
            }
        }

        public void RegisterPickup(Pickup pickup)
        {
            if (pickup && !_pickups.Contains(pickup))
            {
                if (pickup.NetId == 0)
                    pickup.NetId = _nextPickupNetId++;
                _pickups.Add(pickup);
            }
        }

        public void UnregisterPickup(Pickup pickup)
        {
            _pickups.Remove(pickup);
        }

        public void RegisterProjectile(Projectile projectile)
        {
            if (projectile && !_projectiles.Contains(projectile))
            {
                _projectiles.Add(projectile);
                for (int i = 0; i < _walls.Count; i++)
                    IgnoreFriendlyCollision(projectile, _walls[i]);
            }
        }

        public void UnregisterProjectile(Projectile projectile)
        {
            _projectiles.Remove(projectile);
        }

        public void RegisterWall(EnergyWall wall)
        {
            if (wall && !_walls.Contains(wall))
            {
                _walls.Add(wall);
                for (int i = 0; i < _projectiles.Count; i++)
                    IgnoreFriendlyCollision(_projectiles[i], wall);
            }
        }

        private static void IgnoreFriendlyCollision(Projectile projectile, EnergyWall wall)
        {
            if (projectile && wall && projectile.Team == wall.Team && projectile.ProjectileCollider && wall.Collider)
                Physics.IgnoreCollision(projectile.ProjectileCollider, wall.Collider, true);
        }

        public void UnregisterWall(EnergyWall wall)
        {
            _walls.Remove(wall);
        }

        public void RegisterBeacon(HealBeacon beacon)
        {
            if (beacon && !_beacons.Contains(beacon))
                _beacons.Add(beacon);
        }

        public void UnregisterBeacon(HealBeacon beacon)
        {
            _beacons.Remove(beacon);
        }

        public void ExpireBeacon(Team team)
        {
            for (int i = _beacons.Count - 1; i >= 0; i--)
            {
                HealBeacon beacon = _beacons[i];
                if (beacon && beacon.IsAlive && beacon.Team == team)
                    beacon.Expire();
            }
        }

        public void NotifyHit(bool headshot, bool killed, float damage, bool ability = false,
            Vector3? worldPoint = null)
        {
            if (_hud)
                _hud.NotifyHit(headshot, killed, damage, ability, worldPoint);
        }

        public void NotifyMiss()
        {
            if (_hud)
                _hud.NotifyMiss();
        }

        public void NotifyPlayerDamaged(PlayerController player, Vector3 source)
        {
            if (_hud && player && player == Player)
                _hud.NotifyDamageFrom(player, source);
        }

        /// <summary>客户端应用主机快照：血量、技能、武器、波次、远端玩家与敌人视图统一在此同步。</summary>

        public void ShowToast(string message, float duration = 2.8f)
        {
            LastToastMessage = message ?? string.Empty;
            if (_hud)
                _hud.ShowToast(message, duration);
        }

        public void SpawnGroundSlamEffect(Vector3 position, float radius, Color color)
        {
            if (!DynamicRoot)
                return;
            VisualEffects.SpawnGroundSlam(DynamicRoot, position, radius, color);
        }

        public void SpawnExplosionEffect(Vector3 position, float radius, Color color)
        {
            if (!DynamicRoot)
                return;
            VisualEffects.SpawnExplosion(DynamicRoot, position, radius, color);
        }

        public void SpawnImpactEffect(Vector3 position, Vector3 normal)
        {
            if (!DynamicRoot)
                return;
            VisualEffects.SpawnImpact(DynamicRoot, position, normal, new Color(1f, 0.62f, 0.20f));
        }

        public void OnWaveCleared(int waveNumber)
        {
            if (_ended)
                return;
            if (_game)
                _game.FlushDeferredSave();

            int recovered = 0;
            foreach (PlayerController participant in StagePlayers())
            {
                if (!participant || !participant.IsAlive)
                    continue;
                float ratio = participant.Hero != null && participant.Hero.Id == HeroId.Medic
                    ? SurvivalBalanceRules.MedicWaveClearHealFraction
                    : SurvivalBalanceRules.WaveClearHealFraction;
                participant.RecoverBetweenWaves(ratio);
                recovered++;
                if (!IsTrainingMode && !IsLanClient && participant.Weapons)
                {
                    if (!participant.Weapons.InfiniteReserve)
                        participant.Weapons.AddReserveFraction(0.30f);
                }
            }

            if (!IsTrainingMode)
            {
                int spawnedMed = 0;
                foreach (PlayerController participant in StagePlayers())
                {
                    if (!participant || spawnedMed >= 2)
                        continue;
                    Vector3 dropPos = FindDropPosition(participant.transform.position, spawnedMed, 2);
                    RegisterPickup(Pickup.Create(this, PickupKind.Medical, dropPos + Vector3.up * 0.42f, true));
                    spawnedMed++;
                }
            }
            ShowToast("第 " + waveNumber + " 波已清空 · 生命回复与元素净化");
        }

        public void BeginEndlessUpgradeSelection(int waveNumber)
        {
            if (!IsEndlessMode || _ended || !_endlessUpgradePanel)
                return;
            _endlessSelectionWave = Mathf.Max(1, waveNumber);
            _endlessSelectionsRemaining = 1 + _pendingEliteUpgradeSelections;
            _pendingEliteUpgradeSelections = 0;
            _endlessChoiceSequence = 0;
            if (_game != null && _game.Input != null)
                _game.Input.EnterMenuMode();
            ShowNextEndlessChoice();
        }

        private void ShowNextEndlessChoice()
        {
            _endlessChoiceSequence++;
            int seed = _endlessSelectionWave * 7919 + _endlessChoiceSequence * 131 +
                       Mathf.Max(0, Stats != null ? Stats.Kills : 0);
            _endlessChoices = EndlessProgressionRules.CreateChoices(_endlessSelectionWave, seed, _endlessUpgradeStacks);
            _endlessUpgradePanel.Show(_endlessSelectionWave, _endlessChoices, _endlessUpgradeStacks,
                _endlessSelectionsRemaining);
        }

        /// <summary>界面按钮和自动化测试共用入口；一次选择完成后再推进剩余选择或下一波。</summary>
        public void ChooseEndlessUpgrade(int choiceIndex)
        {
            if (!IsEndlessChoiceOpen || _endlessChoices == null || choiceIndex < 0 ||
                choiceIndex >= _endlessChoices.Length || !Player)
                return;
            EndlessUpgradeDefinition choice = _endlessChoices[choiceIndex];
            int id = (int)choice.Id;
            int currentStacks = _endlessUpgradeStacks != null && id >= 0 && id < _endlessUpgradeStacks.Length
                ? _endlessUpgradeStacks[id]
                : 0;
            bool applied = currentStacks == 0 || EndlessProgressionRules.CanApplyUpgrade(choice.Id, currentStacks)
                ? Player.ApplyEndlessUpgrade(choice.Id)
                : false;
            if (!applied)
            {
                // 极端情况下十张卡全满时给出保底补给并照常推进，避免选卡界面卡死。
                Player.Health.Heal(Player.Health.MaxHealth);
                if (Player.Abilities != null)
                    Player.Abilities.ReduceCooldowns(8f);
                ShowToast(choice.Title + " 已满层，转化为战地补给：生命恢复并缩短技能冷却", 3.2f);
            }
            else
            {
                ShowToast("已获得强化：" + choice.Title, 2.6f);
            }
            if (applied && _endlessUpgradeStacks != null && id >= 0 && id < _endlessUpgradeStacks.Length)
                _endlessUpgradeStacks[id]++;
            _endlessSelectionsRemaining = Mathf.Max(0, _endlessSelectionsRemaining - 1);
            if (_endlessSelectionsRemaining > 0)
            {
                ShowNextEndlessChoice();
                return;
            }
            _endlessUpgradePanel.Hide();
            _endlessChoices = null;
            if (_game != null && _game.Input != null)
                _game.Input.EnterGameplayMode();
            if (_endlessSelectionWave % EndlessRules.BossInterval == 0)
                TransitionToEndlessZone(_endlessSelectionWave + 1);
            if (Wave != null)
                Wave.ContinueAfterUpgrade();
        }

        private StageRule EffectiveStageRule
        {
            get
            {
                if (_stage != null)
                    return _stage.Rule;
                return IsEndlessMode && _endlessActiveZoneStage != null
                    ? _endlessActiveZoneStage.Rule
                    : StageRule.Standard;
            }
        }

        /// <summary>
        /// 无尽首领波清空、选完强化后原地换区。全程同步执行，兼容测试在一帧内连续清空多波；
        /// 不修改 _stage，保留 CurrentStage == null 的无尽语义，也不触碰无尽强化叠层和武器解锁。
        /// </summary>
        public bool TransitionToEndlessZone(int nextWaveNumber)
        {
            if (!IsEndlessMode || _ended || !Player)
                return false;
            int nextWave = Mathf.Max(1, nextWaveNumber);
            int targetZoneIndex = (nextWave - 1) / EndlessRules.ZoneWaveSpan;
            StageSpec zoneStage = EndlessRules.CreateZoneStage(nextWave);
            if (zoneStage == null)
                return false;
            if (_endlessZoneIndex == targetZoneIndex && _layout != null &&
                _layout.Variant == zoneStage.LayoutVariant)
                return true;

            if (_stageDevice)
                Destroy(_stageDevice.gameObject);
            _stageDevice = null;
            _stageDeviceActivated = false;
            _bountyEnemy = null;
            _bountyAssigned = false;
            _bountyEnabled = false;

            ClearCombatTransients();
            ClearPickups();

            if (_layout != null)
            {
                if (_layout.Surface != null)
                    _layout.Surface.RemoveData();
                if (_layout.GeometryRoot != null)
                {
                    Transform oldRoot = _layout.GeometryRoot;
                    oldRoot.SetParent(null, true);
                    oldRoot.gameObject.SetActive(false);
                    Destroy(oldRoot.gameObject);
                }
            }

            Physics.SyncTransforms();
            _layout = ArenaBuilder.Build(transform, zoneStage);
            _endlessZoneIndex = targetZoneIndex;
            _endlessZoneLabel = zoneStage.DisplayName;
            _endlessActiveZoneStage = zoneStage;

            if (_layout.HasStageDevice && zoneStage.DeviceEffect != StageDeviceEffect.None)
            {
                _stageDevice = StageInteractable.Create(this, DynamicRoot, _layout.StageDevicePosition,
                    zoneStage.DeviceEffect, StageDeviceHealth(zoneStage));
                if (_stageDevice)
                {
                    Vector3 toPlayer = _layout.PlayerStart - _layout.StageDevicePosition;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.01f)
                        _stageDevice.transform.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                }
            }

            if (Wave != null)
                Wave.UpdateLayout(_layout);
            Player.TeleportToArenaSpawn(_layout.PlayerStart);
            Player.ApplyStageRule(zoneStage.Rule);
            Player.RestoreStageSupply(0.40f, 30f);
            RefreshWaveSupplies(Mathf.Max(0, nextWave - 1));
            Physics.SyncTransforms();

            ShowToast("进入无尽区域 " + (targetZoneIndex + 1) + " · " + zoneStage.DisplayName +
                      " · " + CampaignRules.StageRuleLabel(zoneStage.Rule) + "（生命 +30、备弹 +40%）", 5.2f);
            return true;
        }

        private void ClearCombatTransients()
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                if (_projectiles[i])
                {
                    _projectiles[i].gameObject.SetActive(false);
                    Destroy(_projectiles[i].gameObject);
                }
            }
            _projectiles.Clear();
            for (int i = _walls.Count - 1; i >= 0; i--)
            {
                if (_walls[i])
                {
                    _walls[i].gameObject.SetActive(false);
                    Destroy(_walls[i].gameObject);
                }
            }
            _walls.Clear();
            for (int i = _beacons.Count - 1; i >= 0; i--)
            {
                if (_beacons[i])
                {
                    _beacons[i].gameObject.SetActive(false);
                    Destroy(_beacons[i].gameObject);
                }
            }
            _beacons.Clear();
            for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive)
                    continue;
                RuntimeRegistry.Unregister(enemy);
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
        }

        public void OnEnemyKilled(EnemyController enemy)
        {
            if (!IsLanHost && !IsLanClient && _game != null && _game.Stats != null)
            {
                bool isBounty = enemy != null && enemy == _bountyEnemy && enemy.IsBounty;
                int chain = _killChain.RegisterKill();
                _game.Stats.BestKillChain = Mathf.Max(_game.Stats.BestKillChain, chain);
                if (chain >= 2)
                    ShowToast(chain == 2 ? "连杀 ×2" : "连杀 ×" + chain + " · 超频续期");
                if (chain >= 3 && Player)
                {
                    // ×3 启动 4 秒，之后每多一次连杀延长 0.5 秒，最多 7 秒。
                    float duration = Mathf.Min(7f, 4f + (chain - 3) * 0.5f);
                    Player.GrantComboOverdrive(duration);
                    if (chain == 3)
                    {
                        SpawnExplosionEffect(Player.transform.position, 2.2f, new Color(1f, 0.48f, 0.12f, 0.42f));
                        if (_game.Audio)
                            _game.Audio.Play(Sfx.Ability, 0.9f, 1.12f);
                        ShowToast("连杀 ×3 · 超频启动：射速 +20%，击杀引发爆裂", 3.2f);
                    }
                }
                if (chain == 5 && Player && Player.Abilities)
                {
                    Player.Abilities.GrantUltimateCharge(15f);
                    ShowToast("连杀 ×5 · 终极充能 +15%", 3.2f);
                }
                if (isBounty)
                    ResolveBounty(enemy);
                if (Player && Player.ComboOverdriveActive && enemy && enemy.Spec != null && !enemy.Spec.IsBoss)
                    TriggerOverdriveBurst(enemy.transform.position, chain);
            }
            // 击杀统计与终极充能由 DamageSystem 回到玩家来源后一次性结算。
            if (enemy && enemy.Spec != null && enemy.Spec.IsBoss && !_ended)
                ShowToast("首领已击破，继续清理剩余目标");
            TrySpawnEnemyDrop(enemy);
            if (enemy && enemy.IsElite && IsEndlessMode && !_ended)
            {
                _pendingEliteUpgradeSelections++;
                if (Player && Player.Grenades)
                    Player.Grenades.AddCharges(1);
                if (Player && Player.Abilities)
                {
                    if (enemy.EliteAffix == EliteAffix.Suppressor)
                        Player.Abilities.ReduceCooldowns(4f);
                    else
                        Player.Abilities.GrantUltimateCharge(18f);
                }
                ShowToast("精英击破 · 追加强化 +1 · 手榴弹补充 1 枚", 3.8f);
            }
        }

        private void ResolveBounty(EnemyController enemy)
        {
            if (!IsCampaignMode || !_bountyEnabled || enemy == null || enemy != _bountyEnemy)
                return;
            int credits = _bountyCredits;
            _bountyEnemy = null;
            _bountyAssigned = false;
            _bountyEnabled = false;
            int awarded = _game != null ? _game.AwardFieldLoot(credits) : 0;
            if (_game != null && _game.Stats != null)
                _game.Stats.BountyRewards++;
            if (Player && Player.Abilities)
                Player.Abilities.GrantUltimateCharge(20f);
            bool extended = Player && Player.ComboOverdriveActive;
            if (extended)
                Player.GrantComboOverdrive(Mathf.Min(7f, Player.ComboOverdriveRemaining + 1.5f));
            SpawnExplosionEffect(enemy.transform.position, 2.6f, new Color(1f, 0.62f, 0.16f, 0.58f));
            if (_game != null && _game.Audio)
                _game.Audio.Play(Sfx.Pickup, 0.92f, 1.12f);
            ShowToast("悬赏目标击破 · +" + awarded + " 信用点 · 终极充能 +20%" +
                      (extended ? " · 超频延长 1.5 秒" : ""), 3.4f);
        }

        private void TriggerOverdriveBurst(Vector3 origin, int chain)
        {
            if (_resolvingOverdriveBurst || !IsCampaignMode || Player == null ||
                !Player.ComboOverdriveActive || _game == null || _game.Stats == null)
                return;
            _resolvingOverdriveBurst = true;
            float radius = Mathf.Min(6.5f, 4.6f + Mathf.Max(0, chain - 3) * 0.25f);
            float damage = 26f + Mathf.Min(chain, 8) * 4f;
            int hits = 0;
            int kills = 0;
            List<EnemyController> targets = new List<EnemyController>(RuntimeRegistry.Enemies);
            for (int i = 0; i < targets.Count; i++)
            {
                EnemyController other = targets[i];
                if (!other || !other.IsAlive || other.IsRemoteView)
                    continue;
                if (Mathf.Abs(other.transform.position.y - origin.y) > 2.5f)
                    continue;
                Vector3 point = other.AimTransform ? other.AimTransform.position : other.transform.position + Vector3.up * 0.9f;
                if (!HasLineOfSight(origin, point))
                    continue;
                Vector3 delta = other.transform.position - origin;
                delta.y = 0f;
                if (delta.sqrMagnitude > radius * radius)
                    continue;
                bool boss = other.Spec != null && other.Spec.IsBoss;
                float amount = boss ? damage * 0.35f : damage;
                bool wasAlive = other.IsAlive;
                DamageInfo info = new DamageInfo
                {
                    SourceTeam = Team.PlayerTeam,
                    PlayerSource = Player,
                    Amount = amount,
                    Point = point,
                    Direction = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.up,
                    HitZone = HitZoneType.Torso,
                    SourceName = "超频爆裂",
                    FromAbility = true
                };
                float applied = DamageSystem.Apply(other, in info);
                if (applied > 0f)
                {
                    hits++;
                    if (wasAlive && !other.IsAlive)
                        kills++;
                }
            }
            _resolvingOverdriveBurst = false;
            if (hits <= 0)
                return;
            SpawnExplosionEffect(origin, radius, new Color(1f, 0.48f, 0.12f, 0.48f));
            if (_game.Audio)
                _game.Audio.Play(Sfx.Ability, 0.72f, 1.20f);
            _game.Stats.OverdriveBursts++;
            _game.Stats.OverdriveBurstKills += kills;
        }

        private void TrySpawnEnemyDrop(EnemyController enemy)
        {
            bool endless = IsEndlessMode;
            if (!enemy || enemy.Spec == null || (!endless && _stage == null) || IsLanHost || IsLanClient || _ended)
                return;
            bool boss = enemy.Spec.IsBoss;
            bool elite = enemy.Spec.IsElite;
            int existingDrops = CountEnemyDrops();
            if (endless && elite && !boss && existingDrops > 4)
            {
                RemoveOldestEnemyDrops(existingDrops - 4);
                existingDrops = 4;
            }
            if (existingDrops >= 6)
                return;

            bool heavy = enemy.Spec.Kind == EnemyKind.Heavy;
            bool frost = enemy.Spec.Kind == EnemyKind.FrostBruiser;
            bool melee = enemy.Spec.IsMelee;
            float chance = boss ? 1f : heavy || frost ? 0.62f : melee ? 0.48f : 0.34f;
            if (EffectiveStageRule == StageRule.SupplyHunt)
                chance = boss ? 1f : Mathf.Min(0.92f, chance + 0.28f);
            else if (EffectiveStageRule == StageRule.FinalStand)
                chance = boss ? 1f : Mathf.Min(0.92f, chance + 0.12f);
            else if (endless)
                chance = boss ? 1f : elite ? 1f : heavy || frost ? 0.48f : melee ? 0.36f : 0.26f;
            if (!boss && !elite && Random.value > chance)
                return;

            int dropCount = boss ? Mathf.Min(3, 6 - existingDrops) :
                elite ? Mathf.Min(2, 6 - existingDrops) : 1;
            for (int i = 0; i < dropCount; i++)
            {
                PickupKind kind;
                if (boss)
                    kind = i == 0 ? PickupKind.MiniMedical :
                        i == 1 ? PickupKind.MiniAmmo : endless ? PickupKind.MiniAmmo : PickupKind.CreditChip;
                else if (elite && endless)
                    kind = i == 0 ? PickupKind.MiniMedical : PickupKind.MiniAmmo;
                else if (melee && _dropSequence % 2 == 0)
                    kind = PickupKind.MiniMedical;
                else
                    kind = endless ? ChooseEndlessDropKind() : ChooseDropKind();
                Vector3 position = FindDropPosition(enemy.transform.position, i, dropCount);
                RegisterPickup(Pickup.Create(this, kind, position + Vector3.up * 0.42f, true));
            }
        }

        private PickupKind ChooseEndlessDropKind()
        {
            return _dropSequence++ % 2 == 0 ? PickupKind.MiniMedical : PickupKind.MiniAmmo;
        }

        private PickupKind ChooseDropKind()
        {
            int pick = _dropSequence++ % 3;
            if (pick == 0)
                return PickupKind.MiniMedical;
            return pick == 1 ? PickupKind.MiniAmmo : PickupKind.CreditChip;
        }

        private int CountEnemyDrops()
        {
            int count = 0;
            for (int i = 0; i < _pickups.Count; i++)
                if (_pickups[i] && _pickups[i].IsEnemyDrop)
                    count++;
            return count;
        }

        private void RemoveOldestEnemyDrops(int count)
        {
            for (int i = 0; i < _pickups.Count && count > 0; i++)
            {
                Pickup pickup = _pickups[i];
                if (!pickup || !pickup.IsEnemyDrop)
                    continue;
                Destroy(pickup.gameObject);
                _pickups.RemoveAt(i);
                i--;
                count--;
            }
        }

        private static Vector3 FindDropPosition(Vector3 source, int index, int count)
        {
            Vector3 offset = count > 1
                ? Quaternion.Euler(0f, index * (360f / count), 0f) * Vector3.forward * 0.75f
                : Vector3.zero;
            Vector3 candidate = source + offset;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                candidate = hit.position;
            candidate.x = Mathf.Clamp(candidate.x, -GameRules.PlayableHalfExtentX + 1f,
                GameRules.PlayableHalfExtentX - 1f);
            candidate.z = Mathf.Clamp(candidate.z, -GameRules.PlayableHalfExtentZ + 1f,
                GameRules.PlayableHalfExtentZ - 1f);
            candidate.y = Mathf.Max(0f, candidate.y);
            return candidate;
        }

        public void AlertEnemies(EnemyController source, Vector3 position, float radius)
        {
            if (IsLanClient || radius <= 0f)
                return;
            float radiusSqr = radius * radius;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || enemy == source || !enemy.IsAlive || enemy.IsRemoteView || enemy.Perception == null)
                    continue;
                if ((enemy.transform.position - position).sqrMagnitude <= radiusSqr)
                    enemy.Perception.ShareContact(position, 4f);
            }
        }

        public void NotifyGunshot(Vector3 position, float loudness)
        {
            if (IsLanClient)
                return;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (enemy && enemy.IsAlive && !enemy.IsRemoteView && enemy.Perception != null)
                    enemy.Perception.HearGunshot(position, loudness);
            }
        }

        public void OnAllWavesCleared()
        {
            if (_ended)
                return;
            SalvageRemainingEnemyDrops();
            if (IsBossRushMode)
            {
                _game.RecordBossRushRoundClear();
                if (_game.BossRushRound < BossRushRules.RoundCount - 1)
                {
                    EndBossRushRound();
                    return;
                }
                EndRun(true);
                return;
            }
            if (IsCampaignMode && _stage != null)
            {
                if (!_game.RecordStageClear(_stage, out _lastReward, out _lastRewardFirstClear,
                        out _lastRewardFormalClear))
                {
                    EndRun(false);
                    return;
                }
                if (!_lastRewardFormalClear || _stage.Index < _campaign.TotalStages)
                {
                    EndStage();
                    return;
                }
            }
            EndRun(true);
        }

        private void SalvageRemainingEnemyDrops()
        {
            int credits = 0;
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                Pickup pickup = _pickups[i];
                if (!pickup || !pickup.IsEnemyDrop)
                    continue;
                credits += pickup.Kind == PickupKind.CreditChip ? pickup.CreditValue : 2;
                Destroy(pickup.gameObject);
                _pickups.RemoveAt(i);
            }
            if (credits <= 0 || _game == null || IsLanHost || IsLanClient || IsBossRushMode)
                return;
            int awarded = _game.AwardFieldLoot(credits);
            if (awarded > 0)
                ShowToast("战场回收：未拾取的应急物资折算 +" + awarded + " 信用点", 3.2f);
        }

        private void EndStage()
        {
            if (IsLanClient)
                return;
            _ended = true;
            _victory = true;
            _paused = false;
            Wave?.Stop();
            CleanupCombatObjects();
            ResetPlayerState(Player);
            ResetPlayerState(_lanProxy);
            Time.timeScale = 0f;
            _game.Input.EnterMenuMode();
            _game.Audio.Play(Sfx.Victory, 1f);
            _hud.ShowStageClear(_stage, _campaign.TotalStages, _lastReward, _lastRewardFirstClear,
                _lastRewardFormalClear);
        }

        private void EndBossRushRound()
        {
            if (IsLanClient)
                return;
            _ended = true;
            _victory = true;
            _paused = false;
            Wave?.Stop();
            CleanupCombatObjects();
            ResetPlayerState(Player);
            ResetPlayerState(_lanProxy);
            Time.timeScale = 0f;
            _game.Input.EnterMenuMode();
            _game.Audio.Play(Sfx.Victory, 1f);
            int nextRound = Mathf.Clamp(_game.BossRushRound + 1, 0, BossRushRules.RoundCount - 1);
            StageSpec nextStage = BossRushRules.CreateRound(_campaign, nextRound);
            _hud.ShowBossRushRoundClear(_game.BossRushClearedRounds, BossRushRules.RoundCount, nextStage);
        }

        public void OnPlayerDied(PlayerController player)
        {
            if (_ended)
                return;
            if (IsLanClient)
                return;
            bool anyAlive = false;
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
            {
                PlayerController participant = RuntimeRegistry.Players[i];
                if (participant && participant.IsAlive)
                    anyAlive = true;
            }
            if (!anyAlive)
            {
                EndRun(false);
                return;
            }
            if (Player && player == Player)
                ShowToast("你已阵亡，等待队友完成本局…");
            else
                ShowToast("队友已阵亡，继续战斗…");
        }

        private void EndRun(bool victory)
        {
            if (IsLanClient)
                return;
            _ended = true;
            _victory = victory;
            _paused = false;
            _game.Stats.WaveReached = Mathf.Max(1, _game.Stats.WaveReached);
            _lastFailureSalvageCredits = 0;
            if (IsEndlessMode && !_runRecorded)
            {
                _game.RecordEndlessRun();
                _runRecorded = true;
            }
            if (!victory && IsCampaignMode && _stage != null)
            {
                _lastFailureSalvageCredits = _game.RecordFailureSalvage(_game.Stats.Kills,
                    _game.Stats.DamageDealt, _game.Stats.WaveReached);
                _abandonSalvageAwarded = true;
            }
            Wave?.Stop();
            CleanupCombatObjects();
            ResetPlayerState(Player);
            ResetPlayerState(_lanProxy);
            Time.timeScale = 0f;
            _game.Input.EnterMenuMode();
            _game.Audio.Play(victory ? Sfx.Victory : Sfx.Defeat, 1f);
            _hud.ShowResult(victory, IsCampaignMode, _lastFailureSalvageCredits, IsBossRushMode);
            if (IsLanHost && _game.Lan)
                _game.Lan.BroadcastResult(victory, _game.Lan.CaptureStatsSnapshot());
        }

        /// <summary>中途退出或返回菜单时，把本局有效战斗贡献折算为一次行动补给。</summary>
        public int AwardAbandonSalvage()
        {
            if (IsEndlessMode)
            {
                if (!_runRecorded && _game)
                {
                    _game.RecordEndlessRun();
                    _runRecorded = true;
                }
                return 0;
            }
            if (_abandonSalvageAwarded || _ended || !IsCampaignMode || _stage == null || !_game || _game.Stats == null)
                return 0;
            _abandonSalvageAwarded = true;
            _lastFailureSalvageCredits = _game.RecordFailureSalvage(_game.Stats.Kills,
                _game.Stats.DamageDealt, _game.Stats.WaveReached);
            return _lastFailureSalvageCredits;
        }

        private static void ResetPlayerState(PlayerController player)
        {
            if (!player)
                return;
            if (player.Weapons)
                player.Weapons.ResetForCleanup();
            if (player.Melee)
                player.Melee.ResetForCleanup();
            if (player.Rescue)
                player.Rescue.ResetForCleanup();
            if (player.Abilities)
                player.Abilities.ResetForCleanup();
            player.ResetForCleanup();
        }

        private void CleanupCombatObjects()
        {
            _bountyEnemy = null;
            _bountyEnabled = false;
            _bountyAssigned = false;
            _resolvingOverdriveBurst = false;
            ClearRemoteViews();
            for (int i = 0; i < _projectiles.Count; i++)
                if (_projectiles[i])
                    Destroy(_projectiles[i].gameObject);
            _projectiles.Clear();
            for (int i = 0; i < _walls.Count; i++)
                if (_walls[i])
                    Destroy(_walls[i].gameObject);
            _walls.Clear();
            for (int i = 0; i < _beacons.Count; i++)
                if (_beacons[i])
                    Destroy(_beacons[i].gameObject);
            _beacons.Clear();
            ClearPickups();
            for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (enemy)
                    Destroy(enemy.gameObject);
            }
            if (DynamicRoot)
            {
                for (int i = DynamicRoot.childCount - 1; i >= 0; i--)
                {
                    Transform child = DynamicRoot.GetChild(i);
                    if (child)
                        Destroy(child.gameObject);
                }
            }
            RuntimeRegistry.RemoveDestroyedReferences();
        }

        private void ClearRemoteViews()
        {
            foreach (KeyValuePair<int, EnemyController> pair in _remoteEnemies)
            {
                if (!pair.Value)
                    continue;
                RuntimeRegistry.Unregister(pair.Value);
                Destroy(pair.Value.gameObject);
            }
            _remoteEnemies.Clear();
            foreach (KeyValuePair<int, Pickup> pair in _remotePickups)
                if (pair.Value)
                    Destroy(pair.Value.gameObject);
            _remotePickups.Clear();
            if (_remoteHostAvatar)
                Destroy(_remoteHostAvatar);
            _remoteHostAvatar = null;
        }

        private void PauseGame()
        {
            if (_paused || _ended)
                return;
            _paused = true;
            if (_game)
                _game.FlushDeferredSave();
            if (!IsLanHost && !IsLanClient)
                Time.timeScale = 0f;
            _game.Input.EnterMenuMode();
            _hud.ShowPause(Wave.CurrentWaveNumber, Wave.TotalWaves);
        }

        private void ResumeGame()
        {
            if (!_paused || _ended)
                return;
            _hud.HidePause();
            _paused = false;
            Time.timeScale = 1f;
            _game.Input.EnterGameplayMode();
        }

        private void RestartGame()
        {
            Time.timeScale = 1f;
            _game.RestartArena();
        }

        public void AdvanceToNextStage()
        {
            if (IsBossRushMode)
            {
                Time.timeScale = 1f;
                _game.AdvanceBossRushRound();
                return;
            }
            if (!IsCampaignMode || _stage == null || _campaign == null ||
                !_lastRewardFormalClear || _stage.Index >= _campaign.TotalStages)
                return;
            Time.timeScale = 1f;
            _game.StartStage(_stage.Index + 1, false);
        }

        private void ReturnToMenu()
        {
            Time.timeScale = 1f;
            _game.ReturnToMenu();
        }

        private void AdjustLoadoutAfterFailure()
        {
            if (_stage != null)
                _game.ReturnToTerminalAfterFailure(_stage.Index);
            else
                _game.ReturnToMenu();
        }

        private void OnDestroy()
        {
            Wave?.Stop();
            CleanupCombatObjects();
        }
    }
}
