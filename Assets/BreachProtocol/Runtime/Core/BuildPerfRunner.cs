#if UNITY_EDITOR || BP_ENABLE_DIAGNOSTICS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BreachProtocol.Core;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace BreachProtocol
{
    // 仅在带 -bpPerfTest 启动的验收包/性能包或编辑器中启用。默认固定六名敌人；加 -bpPerfStress 进入真实交战压力。
    public sealed class BuildPerfRunner : MonoBehaviour
    {
        private enum Step
        {
            WaitMenu,
            MenuShotHold,
            WaitArena,
            Settle,
            ArenaShotHold,
            Warmup,
            Measure,
            Done
        }

        private static readonly EnemyKind[] StressKinds =
        {
            EnemyKind.Assault, EnemyKind.Assault, EnemyKind.Rifleman,
            EnemyKind.Rifleman, EnemyKind.Heavy, EnemyKind.FlameRaider,
            EnemyKind.FrostBruiser, EnemyKind.ShockStalker
        };

        private const int StressTargetEnemies = 12;
        private const int StressMinEnemies = 10;

        private Step _step = Step.WaitMenu;
        private string _reportPath;
        private string _shotPath;
        private string _menuShotPath;
        private int _warmupFrames = 180;
        private int _measureFrames = 900;
        private float _measureSeconds = 10f;
        private int _warmupCount;
        private int _measuredCount;
        private int _settleFrames;
        private int _spawnedEnemies;
        private float _stepDeadline;
        private float _deadline;
        private bool _finished;
        private bool _measureStarted;
        private float _measureStartGameTime;
        private ArenaController _arena;
        private readonly List<double> _samples = new List<double>();

        private double _warmupStartWallSeconds;
        private double _measureStartWallSeconds;
        private double _previousFrameStartWallSeconds;
        private long _allocatedAtPreviousFrame;
        private long _allocatedTotal;
        private long _allocatedMax;
        private int _gc0AtStart;
        private int _gc1AtStart;
        private int _gc2AtStart;
        private int _timeScaleNonOneFrames;

        private bool _disableAnimation;
        private bool _disablePostFx;
        private bool _disableHud;
        private bool _disableAudio;
        private bool _disableShadows;
        private bool _disableMsaa;
        private bool _reducePixelLights;
        private bool _verboseLog;
        private bool _stressMode;
        private int _perfStage = 16;
        private bool _overrideGraphicsQuality;
        private GraphicsPreset _perfGraphicsQuality = GraphicsPreset.High;
        private GraphicsPreset _activeGraphicsQuality = GraphicsPreset.High;
        private int _stressShots;
        private int _stressExplosions;
        private int _stressReloads;
        private int _stressWeaponSwitches;
        private int _stressAbilitiesCast;
        private int _stressGrenadesThrown;
        private int _stressRespawns;
        private int _minAliveEnemiesDuringMeasure = int.MaxValue;
        private float _stressActionClock;
        private float _stressAbilityClock;
        private float _stressGrenadeClock;
        private float _stressUltimateClock;
        private float _stressAimClock;
        private bool _aiming;
        private EnemyController _currentTarget;

        private ProfilerRecorder _gcAllocationRecorder;
        private ProfilerRecorder _mainThreadRecorder;
        private ProfilerRecorder _renderThreadRecorder;
        private ProfilerRecorder _drawCallsRecorder;
        private ProfilerRecorder _setPassRecorder;
        private double _gcAllocationTotal;
        private long _gcAllocationMax;
        private double _mainThreadTotal;
        private long _mainThreadMax;
        private double _renderThreadTotal;
        private long _renderThreadMax;
        private double _drawCallsTotal;
        private long _drawCallsMax;
        private double _setPassTotal;
        private long _setPassMax;
        private int _profilerSampleCount;

        private readonly FrameTiming[] _frameTimings = new FrameTiming[16];
        private ulong _lastFrameTimingTimestamp;
        private ulong _maxFrameTimingTimestamp;
        private int _frameTimingSamples;
        private int _gpuTimingSamples;
        private double _cpuFrameTotal;
        private double _cpuFrameMax;
        private double _gpuFrameTotal;
        private double _gpuFrameMax;
        private double _renderCpuFrameTotal;
        private double _renderCpuFrameMax;
        private double _presentWaitTotal;
        private double _presentWaitMax;
        private readonly List<string> _report = new List<string>(96);

        public static bool IsRequested()
        {
            return HasArg(Environment.GetCommandLineArgs(), "-bpPerfTest");
        }

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            _reportPath = ReadArg(args, "-bpPerfReport",
                Path.Combine(Application.persistentDataPath, "bp_perf_report.txt"));
            _shotPath = ReadArg(args, "-bpPerfShot", string.Empty);
            _menuShotPath = ReadArg(args, "-bpPerfMenuShot", string.Empty);
            int.TryParse(ReadArg(args, "-bpPerfWarmup", "180"), out _warmupFrames);
            int.TryParse(ReadArg(args, "-bpPerfFrames", "900"), out _measureFrames);
            float.TryParse(ReadArg(args, "-bpPerfSeconds", "10"), NumberStyles.Float, CultureInfo.InvariantCulture, out _measureSeconds);
            _measureSeconds = Mathf.Clamp(_measureSeconds, 2f, 120f);
            _disableAnimation = HasArg(args, "-bpPerfDisableAnimation");
            _disablePostFx = HasArg(args, "-bpPerfDisablePostFx");
            _disableHud = HasArg(args, "-bpPerfDisableHud");
            _disableAudio = HasArg(args, "-bpPerfDisableAudio");
            _disableShadows = HasArg(args, "-bpPerfDisableShadows");
            _disableMsaa = HasArg(args, "-bpPerfDisableMsaa");
            _reducePixelLights = HasArg(args, "-bpPerfReducePixelLights");
            _verboseLog = HasArg(args, "-bpPerfVerbose");
            _stressMode = HasArg(args, "-bpPerfStress");
            string quality = ReadArg(args, "-bpPerfQuality", string.Empty).Trim().ToLowerInvariant();
            if (quality == "low")
            {
                _perfGraphicsQuality = GraphicsPreset.Low;
                _overrideGraphicsQuality = true;
            }
            else if (quality == "medium")
            {
                _perfGraphicsQuality = GraphicsPreset.Medium;
                _overrideGraphicsQuality = true;
            }
            else if (quality == "high")
            {
                _perfGraphicsQuality = GraphicsPreset.High;
                _overrideGraphicsQuality = true;
            }
            if (int.TryParse(ReadArg(args, "-bpPerfStage", "16"), out int stageIndex))
                _perfStage = Mathf.Clamp(stageIndex, 1, 20);
            _warmupFrames = Mathf.Clamp(_warmupFrames, 30, 2400);
            _measureFrames = Mathf.Clamp(_measureFrames, 120, 7200);
            _samples.Clear();
            _deadline = Time.realtimeSinceStartup + 180f;
            Application.runInBackground = true;
            EnsureParentDirectory(_reportPath);
            EnsureParentDirectory(_shotPath);
            EnsureParentDirectory(_menuShotPath);
        }

        private void Update()
        {
            double frameStartWall = Time.realtimeSinceStartupAsDouble;
            if (_finished)
                return;
            if (_verboseLog && Time.frameCount % 120 == 0 && (_step == Step.Warmup || _step == Step.Measure))
                Debug.Log($"[BPPerfHeartbeat] step={_step} frame={Time.frameCount} warm={_warmupCount} measured={_measuredCount} wall={frameStartWall:0.000} warmStart={_warmupStartWallSeconds:0.000} measureStart={_measureStartWallSeconds:0.000} delta={Time.deltaTime:0.000} unscaled={Time.unscaledDeltaTime:0.000} timeScale={Time.timeScale}");
            try
            {
                float now = Time.realtimeSinceStartup;
                if (now > _deadline)
                    throw new TimeoutException("性能采样流程总超时，当前步骤：" + _step);
                BreachGame game = BreachGame.Instance;
                if (!game)
                    return;
                switch (_step)
                {
                    case Step.WaitMenu:
                        if (SceneManager.GetActiveScene().name != "MainMenu" ||
                            !FindObjectOfType<MainMenuController>())
                            return;
                        game.SetCampaignSavePath(
                            Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_reportPath)) ?? ".",
                                "campaign-perf-save.json"), true);
                        if (!string.IsNullOrEmpty(_menuShotPath))
                        {
                            CaptureScreenshot(_menuShotPath);
                            _stepDeadline = now + 0.4f;
                            _step = Step.MenuShotHold;
                            return;
                        }
                        StartPerfRun(game);
                        _step = Step.WaitArena;
                        _stepDeadline = now + 20f;
                        break;
                    case Step.MenuShotHold:
                        if (now < _stepDeadline)
                            return;
                        StartPerfRun(game);
                        _step = Step.WaitArena;
                        _stepDeadline = now + 20f;
                        break;
                    case Step.WaitArena:
                        if (SceneManager.GetActiveScene().name != "Arena" || !game.Arena ||
                            !game.Arena.Player)
                        {
                            if (now > _stepDeadline)
                                throw new TimeoutException("等待性能测试竞技场加载超时");
                            return;
                        }
                        _arena = game.Arena;
                        PrepareScenario();
                        _settleFrames = 0;
                        _step = Step.Settle;
                        break;
                    case Step.Settle:
                        TickScenarioLoad(0.016f, false);
                        _settleFrames++;
                        if (_settleFrames < 8)
                            return;
                        if (!string.IsNullOrEmpty(_shotPath))
                        {
                            CaptureScreenshot(_shotPath);
                            _stepDeadline = now + 0.5f;
                            _step = Step.ArenaShotHold;
                            return;
                        }
                        StartWarmup(frameStartWall);
                        break;
                    case Step.ArenaShotHold:
                        TickScenarioLoad(Time.deltaTime, false);
                        if (now < _stepDeadline)
                            return;
                        StartWarmup(frameStartWall);
                        break;
                    case Step.Warmup:
                        if (_arena.IsEnded)
                            throw new InvalidOperationException("性能采样预热阶段进入结算");
                        TickScenarioLoad(Time.deltaTime, false);
                        _warmupCount++;
                        if (_warmupCount < _warmupFrames || frameStartWall - _warmupStartWallSeconds < 2.0)
                            return;
                        BeginMeasure();
                        break;
                    case Step.Measure:
                        if (_arena.IsEnded)
                            throw new InvalidOperationException("性能采样阶段进入结算");
                        if (Time.timeScale != 1f)
                            _timeScaleNonOneFrames++;
                        if (!_measureStarted)
                        {
                            _measureStarted = true;
                            _measureStartGameTime = Time.time;
                            _measureStartWallSeconds = frameStartWall;
                            _previousFrameStartWallSeconds = frameStartWall;
                            _allocatedAtPreviousFrame = GC.GetAllocatedBytesForCurrentThread();
                        }
                        else
                        {
                            CompleteMeasuredFrame(frameStartWall);
                            float gameElapsed = Time.time - _measureStartGameTime;
                            if ((_measuredCount >= _measureFrames && gameElapsed >= _measureSeconds) ||
                                _measuredCount >= 100000)
                            {
                                FinishSampling(gameElapsed);
                                return;
                            }
                        }
                        TickScenarioLoad(Time.deltaTime, true);
                        CaptureProfilerSamples();
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private void StartPerfRun(BreachGame game)
        {
            if (game.Settings != null)
            {
                if (_overrideGraphicsQuality)
                {
                    game.Settings.GraphicsQuality = _perfGraphicsQuality;
                    game.ApplySettings();
                }
                _activeGraphicsQuality = game.Settings.GraphicsQuality;
            }
            if (_stressMode)
                game.StartStage(_perfStage, true);
            else
                game.StartArena(0);
        }

        private void PrepareScenario()
        {
            UnityEngine.Random.InitState(20261226);
            if (_arena.Wave != null)
                _arena.Wave.Stop();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Time.timeScale = 1f;

            PlayerController player = _arena.Player;
            player.SetDiagnosticInvulnerable(true);
            WeaponController weapons = player.Weapons;
            if (weapons)
            {
                weapons.SetInfiniteMagazine(false);
                weapons.SetInfiniteReserve(false);
                weapons.UnlockAllWeapons();
                weapons.TrySelectWeapon(0);
            }

            _spawnedEnemies = 0;
            _stressShots = 0;
            _stressExplosions = 0;
            _stressReloads = 0;
            _stressWeaponSwitches = 0;
            _stressAbilitiesCast = 0;
            _stressGrenadesThrown = 0;
            _stressRespawns = 0;
            _minAliveEnemiesDuringMeasure = int.MaxValue;
            _stressActionClock = 0f;
            _stressAbilityClock = 0f;
            _stressGrenadeClock = 0f;
            _stressUltimateClock = 0f;
            _stressAimClock = 0f;
            _aiming = false;
            _currentTarget = null;

            IReadOnlyList<Vector3> points = _arena.EnemySpawnPoints;
            if (points.Count == 0)
                throw new InvalidOperationException("性能压测场景没有可用出生点");

            if (_stressMode)
            {
                for (int i = 0; i < StressTargetEnemies; i++)
                {
                    Vector3 candidate = SpawnCandidate(points, i);
                    if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 6f, NavMesh.AllAreas) &&
                        _arena.SpawnEnemy(StressKinds[i % StressKinds.Length], hit.position))
                        _spawnedEnemies++;
                }
                if (_arena.AliveEnemyCount < StressMinEnemies)
                    throw new InvalidOperationException("性能压测场景初始存活敌人不足：" + _arena.AliveEnemyCount);
            }
            else
            {
                EnemyKind[] kinds =
                {
                    EnemyKind.Assault, EnemyKind.Assault, EnemyKind.Rifleman,
                    EnemyKind.Rifleman, EnemyKind.Heavy, EnemyKind.Heavy
                };
                for (int i = 0; i < kinds.Length; i++)
                {
                    Vector3 candidate = SpawnCandidate(points, i);
                    if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 4f, NavMesh.AllAreas) &&
                        _arena.SpawnEnemy(kinds[i], hit.position))
                        _spawnedEnemies++;
                }
                if (_arena.AliveEnemyCount < 5)
                    throw new InvalidOperationException("性能场景初始存活敌人不足：" + _arena.AliveEnemyCount);
            }
            ApplyDiagnosticIsolation();
        }

        private static Vector3 SpawnCandidate(IReadOnlyList<Vector3> points, int index)
        {
            Vector3 candidate = points[index % points.Count];
            if (index >= points.Count)
            {
                float angle = (index - points.Count) * 1.37f;
                candidate += new Vector3(Mathf.Cos(angle) * 1.6f, 0f, Mathf.Sin(angle) * 1.6f);
            }
            return candidate;
        }

        private void TickScenarioLoad(float deltaTime, bool countMetrics)
        {
            if (!_arena || !_arena.Player)
                return;
            float dt = Mathf.Max(0f, deltaTime);
            int targetCount = _stressMode ? StressTargetEnemies : 6;
            int minCount = _stressMode ? StressMinEnemies : 5;
            if (Time.frameCount % 15 == 0 && _arena.AliveEnemyCount < minCount)
            {
                int before = _arena.AliveEnemyCount;
                MaintainEnemies(targetCount, 1);
                if (countMetrics && _arena.AliveEnemyCount > before)
                    _stressRespawns++;
            }

            if (_stressMode)
            {
                RunCombatFire(dt, countMetrics);
                RunCombatAbilities(dt, countMetrics);
            }
        }

        private void MaintainEnemies(int targetCount, int maxPerBatch)
        {
            IReadOnlyList<Vector3> points = _arena.EnemySpawnPoints;
            if (points.Count == 0)
                return;
            int alive = _arena.AliveEnemyCount;
            int spawned = 0;
            int seed = Time.frameCount;
            while (alive < targetCount && spawned < maxPerBatch)
            {
                int index = Mathf.Abs(seed + _stressRespawns * 3 + spawned * 7) % points.Count;
                Vector3 candidate = SpawnCandidate(points, index + Time.frameCount % 13);
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                {
                    EnemyKind kind = StressKinds[Mathf.Abs(seed + alive + spawned) % StressKinds.Length];
                    if (_arena.SpawnEnemy(kind, hit.position))
                        alive++;
                }
                spawned++;
            }
        }

        private void RunCombatFire(float dt, bool countMetrics)
        {
            PlayerController player = _arena.Player;
            WeaponController weapons = player.Weapons;
            if (!weapons || weapons.WeaponCount == 0)
                return;

            EnemyController target = FindNearestVisibleEnemy(player.AimOrigin);
            if (target)
            {
                _currentTarget = target;
                player.SetDiagnosticAimPoint(target.AimTransform.position);
            }

            _stressAimClock += dt;
            if (_stressAimClock >= 2.5f)
            {
                _stressAimClock = 0f;
                _aiming = !_aiming;
                weapons.DiagnosticSetAiming(_aiming);
            }

            WeaponRuntime current = weapons.CurrentWeapon;
            if (current == null)
                return;

            if (!weapons.IsReloading && current.Magazine <= 0)
            {
                if (current.Reserve > 0 || weapons.InfiniteReserve)
                {
                    if (weapons.ServerTryReload((byte)weapons.CurrentWeaponIndex) && countMetrics)
                        _stressReloads++;
                }
                else
                {
                    SwitchToNextLoadedWeapon(weapons, current);
                }
                return;
            }

            _stressActionClock += dt;
            float interval = 1f / Mathf.Max(0.5f, current.Spec.FireRate * player.FireRateMultiplier);
            if (_stressActionClock >= interval && target)
            {
                _stressActionClock = 0f;
                if (weapons.DiagnosticTryFire(_aiming, out _) && countMetrics)
                    _stressShots++;
            }

            if (Time.frameCount % 24 == 0)
            {
                float angle = Time.frameCount * 0.13f;
                Vector3 position = player.transform.position +
                                  new Vector3(Mathf.Cos(angle) * 5f, 0.2f, Mathf.Sin(angle) * 5f);
                _arena.SpawnExplosionEffect(position, 2.4f, new Color(1f, 0.48f, 0.12f, 0.58f));
                if (countMetrics)
                    _stressExplosions++;
            }
        }

        private void SwitchToNextLoadedWeapon(WeaponController weapons, WeaponRuntime current)
        {
            for (int offset = 1; offset < weapons.WeaponCount; offset++)
            {
                int index = (weapons.CurrentWeaponIndex + offset) % weapons.WeaponCount;
                if (!weapons.IsWeaponUnlocked(index) || weapons.ReserveAt(index) <= 0)
                    continue;
                if (weapons.TrySelectWeapon(index))
                {
                    _stressWeaponSwitches++;
                    return;
                }
            }
        }

        private void RunCombatAbilities(float dt, bool countMetrics)
        {
            PlayerController player = _arena.Player;
            AbilityController abilities = player.Abilities;
            if (abilities)
            {
                _stressAbilityClock += dt;
                if (_stressAbilityClock >= 5.5f)
                {
                    _stressAbilityClock = 0f;
                    bool cast = abilities.TryActivateQ();
                    cast |= abilities.TryActivateE();
                    if (cast && countMetrics)
                        _stressAbilitiesCast++;
                }
                _stressUltimateClock += dt;
                if (_stressUltimateClock >= 10f)
                {
                    _stressUltimateClock = 0f;
                    abilities.GrantUltimateCharge(30f);
                    if (abilities.UltimateCharge >= 100f && abilities.TryActivateUltimate() && countMetrics)
                        _stressAbilitiesCast++;
                }
            }
            if (player.Grenades && player.Grenades.Charges > 0)
            {
                _stressGrenadeClock += dt;
                if (_stressGrenadeClock >= 14f)
                {
                    _stressGrenadeClock = 0f;
                    Vector3 direction = _currentTarget
                        ? (_currentTarget.transform.position - player.AimOrigin).normalized
                        : player.transform.forward;
                    if (player.Grenades.TryThrow(direction) && countMetrics)
                        _stressGrenadesThrown++;
                }
            }
        }

        private EnemyController FindNearestVisibleEnemy(Vector3 origin)
        {
            EnemyController best = null;
            float bestScore = float.MaxValue;
            Vector3 forward = _arena.Player.AimRotation * Vector3.forward;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive)
                    continue;
                Vector3 point = enemy.AimTransform.position;
                Vector3 to = point - origin;
                float distance = to.magnitude;
                if (distance < 0.5f)
                    continue;
                if (Physics.Linecast(origin, point, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) &&
                    hit.transform != enemy.transform && !hit.transform.IsChildOf(enemy.transform))
                    continue;
                float score = distance + (1f - Mathf.Max(0f, Vector3.Dot(to / distance, forward))) * 12f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = enemy;
                }
            }
            return best;
        }

        private void ApplyDiagnosticIsolation()
        {
            if (_disableAnimation)
            {
                foreach (EnemyController enemy in RuntimeRegistry.Enemies)
                {
                    if (!enemy)
                        continue;
                    Animation[] animations = enemy.GetComponentsInChildren<Animation>(true);
                    for (int i = 0; i < animations.Length; i++)
                        animations[i].enabled = false;
                }
            }
            if (_disablePostFx && _arena && _arena.Player)
            {
                ScreenPostFx postFx = _arena.Player.GetComponentInChildren<ScreenPostFx>(true);
                if (postFx)
                    postFx.enabled = false;
            }
            if (_disableHud)
            {
                HudController hud = FindObjectOfType<HudController>();
                Canvas hudCanvas = hud ? hud.GetComponentInChildren<Canvas>(true) : null;
                if (hudCanvas)
                    hudCanvas.enabled = false;
            }
            if (_disableAudio)
            {
                AudioManager audio = FindObjectOfType<AudioManager>();
                if (audio)
                    audio.StopBackgroundLayers();
                AudioListener.pause = true;
            }
            if (_disableShadows)
            {
                QualitySettings.shadows = ShadowQuality.Disable;
                Light[] lights = FindObjectsOfType<Light>();
                for (int i = 0; i < lights.Length; i++)
                    lights[i].shadows = LightShadows.None;
            }
            if (_disableMsaa)
                QualitySettings.antiAliasing = 0;
            if (_reducePixelLights)
                QualitySettings.pixelLightCount = 2;
        }

        private void StartWarmup(double nowWallSeconds)
        {
            _warmupStartWallSeconds = nowWallSeconds;
            _warmupCount = 0;
            _step = Step.Warmup;
        }

        private void BeginMeasure()
        {
            const ProfilerRecorderOptions recorderOptions = ProfilerRecorderOptions.StartImmediately |
                ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.SumAllSamplesInFrame;
            _gcAllocationRecorder.Dispose();
            _mainThreadRecorder.Dispose();
            _renderThreadRecorder.Dispose();
            _drawCallsRecorder.Dispose();
            _setPassRecorder.Dispose();
            _gcAllocationRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 30, recorderOptions);
            _mainThreadRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 30, recorderOptions);
            _renderThreadRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread", 30, recorderOptions);
            _drawCallsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 30, recorderOptions);
            _setPassRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 30, recorderOptions);

            _measuredCount = 0;
            _measureStarted = false;
            _measureStartGameTime = 0f;
            _stressShots = 0;
            _stressReloads = 0;
            _stressWeaponSwitches = 0;
            _stressAbilitiesCast = 0;
            _stressGrenadesThrown = 0;
            _stressRespawns = 0;
            _stressExplosions = 0;
            _measureStartWallSeconds = 0.0;
            _allocatedTotal = 0L;
            _allocatedMax = 0L;
            _timeScaleNonOneFrames = 0;
            _minAliveEnemiesDuringMeasure = int.MaxValue;
            _gcAllocationTotal = 0.0;
            _gcAllocationMax = 0L;
            _mainThreadTotal = 0.0;
            _mainThreadMax = 0L;
            _renderThreadTotal = 0.0;
            _renderThreadMax = 0L;
            _drawCallsTotal = 0.0;
            _drawCallsMax = 0L;
            _setPassTotal = 0.0;
            _setPassMax = 0L;
            _profilerSampleCount = 0;
            _lastFrameTimingTimestamp = 0;
            _maxFrameTimingTimestamp = 0;
            _frameTimingSamples = 0;
            _gpuTimingSamples = 0;
            _cpuFrameTotal = 0.0;
            _cpuFrameMax = 0.0;
            _gpuFrameTotal = 0.0;
            _gpuFrameMax = 0.0;
            _renderCpuFrameTotal = 0.0;
            _renderCpuFrameMax = 0.0;
            _presentWaitTotal = 0.0;
            _presentWaitMax = 0.0;
            _gc0AtStart = GC.CollectionCount(0);
            _gc1AtStart = GC.CollectionCount(1);
            _gc2AtStart = GC.CollectionCount(2);
            _step = Step.Measure;
        }

        private void CompleteMeasuredFrame(double frameStartWall)
        {
            double frameMs = (frameStartWall - _previousFrameStartWallSeconds) * 1000.0;
            _samples.Add(frameMs > 0.0 ? frameMs : 0.0);
            long allocatedNow = GC.GetAllocatedBytesForCurrentThread();
            long allocatedThisFrame = Math.Max(0L, allocatedNow - _allocatedAtPreviousFrame);
            _allocatedTotal += allocatedThisFrame;
            if (allocatedThisFrame > _allocatedMax)
                _allocatedMax = allocatedThisFrame;

            _previousFrameStartWallSeconds = frameStartWall;
            _allocatedAtPreviousFrame = allocatedNow;
            int alive = _arena.AliveEnemyCount;
            if (alive < _minAliveEnemiesDuringMeasure)
                _minAliveEnemiesDuringMeasure = alive;
            _measuredCount++;
        }

        private void CaptureProfilerSamples()
        {
            bool anyProfilerValid = _gcAllocationRecorder.Valid || _mainThreadRecorder.Valid ||
                                    _renderThreadRecorder.Valid || _drawCallsRecorder.Valid ||
                                    _setPassRecorder.Valid;
            if (anyProfilerValid)
                _profilerSampleCount++;

            if (_gcAllocationRecorder.Valid)
            {
                long value = _gcAllocationRecorder.LastValue;
                _gcAllocationTotal += value;
                if (value > _gcAllocationMax)
                    _gcAllocationMax = value;
            }
            if (_mainThreadRecorder.Valid)
            {
                long value = _mainThreadRecorder.LastValue;
                _mainThreadTotal += value;
                if (value > _mainThreadMax)
                    _mainThreadMax = value;
            }
            if (_renderThreadRecorder.Valid)
            {
                long value = _renderThreadRecorder.LastValue;
                _renderThreadTotal += value;
                if (value > _renderThreadMax)
                    _renderThreadMax = value;
            }
            if (_drawCallsRecorder.Valid)
            {
                long value = _drawCallsRecorder.LastValue;
                _drawCallsTotal += value;
                if (value > _drawCallsMax)
                    _drawCallsMax = value;
            }
            if (_setPassRecorder.Valid)
            {
                long value = _setPassRecorder.LastValue;
                _setPassTotal += value;
                if (value > _setPassMax)
                    _setPassMax = value;
            }

            _maxFrameTimingTimestamp = _lastFrameTimingTimestamp;
            FrameTimingManager.CaptureFrameTimings();
            if (!FrameTimingManager.IsFeatureEnabled())
                return;
            int fetched = (int)FrameTimingManager.GetLatestTimings((uint)_frameTimings.Length, _frameTimings);
            for (int i = 0; i < fetched; i++)
            {
                FrameTiming timing = _frameTimings[i];
                if (timing.frameStartTimestamp <= _lastFrameTimingTimestamp)
                    continue;
                if (timing.frameStartTimestamp > _maxFrameTimingTimestamp)
                    _maxFrameTimingTimestamp = timing.frameStartTimestamp;
                if (timing.cpuFrameTime < 0.05 || timing.cpuFrameTime > 1000.0)
                    continue;
                _frameTimingSamples++;
                _cpuFrameTotal += timing.cpuFrameTime;
                _cpuFrameMax = Math.Max(_cpuFrameMax, timing.cpuFrameTime);
                _renderCpuFrameTotal += timing.cpuRenderThreadFrameTime;
                _renderCpuFrameMax = Math.Max(_renderCpuFrameMax, timing.cpuRenderThreadFrameTime);
                _presentWaitTotal += timing.cpuMainThreadPresentWaitTime;
                _presentWaitMax = Math.Max(_presentWaitMax, timing.cpuMainThreadPresentWaitTime);
                if (timing.gpuFrameTime > 0.0 && timing.gpuFrameTime < 500.0)
                {
                    _gpuTimingSamples++;
                    _gpuFrameTotal += timing.gpuFrameTime;
                    _gpuFrameMax = Math.Max(_gpuFrameMax, timing.gpuFrameTime);
                }
            }
            _lastFrameTimingTimestamp = _maxFrameTimingTimestamp;
        }

        private void OnDestroy()
        {
            _gcAllocationRecorder.Dispose();
            _mainThreadRecorder.Dispose();
            _renderThreadRecorder.Dispose();
            _drawCallsRecorder.Dispose();
            _setPassRecorder.Dispose();
        }

        private void FinishSampling(float measureGameSeconds)
        {
            int validCount = Math.Min(_measuredCount, _samples.Count);
            double[] sorted = new double[validCount];
            for (int i = 0; i < validCount; i++)
                sorted[i] = _samples[i];
            Array.Sort(sorted);
            double total = 0.0;
            for (int i = 0; i < sorted.Length; i++)
                total += sorted[i];
            double averageMs = total / sorted.Length;
            double p95 = Percentile(sorted, 0.95);
            double p99 = Percentile(sorted, 0.99);
            double max = sorted[sorted.Length - 1];
            double averageFps = averageMs > 0.0 ? 1000.0 / averageMs : 0.0;
            double onePercentLowFps = p99 > 0.0 ? 1000.0 / p99 : 0.0;

            double measureWallSeconds = _previousFrameStartWallSeconds - _measureStartWallSeconds;
            double wallMilliseconds = measureWallSeconds * 1000.0;
            bool wallConsistent = Math.Abs(wallMilliseconds - total) <= Math.Max(5.0, wallMilliseconds * 0.02);
            bool validSample = _measuredCount >= _measureFrames &&
                               measureGameSeconds >= _measureSeconds - 0.05f &&
                               _timeScaleNonOneFrames == 0 &&
                               wallConsistent &&
                               averageMs > 0.1;
            if (_stressMode)
                validSample &= _stressShots >= 30 && _stressReloads >= 1 && _stressAbilitiesCast >= 1 && _minAliveEnemiesDuringMeasure >= 8;

            string invalidReason = string.Empty;
            if (!validSample)
            {
                if (_measuredCount < _measureFrames || measureGameSeconds < _measureSeconds - 0.05f) invalidReason += "帧数或逻辑时长不足;";
                if (_timeScaleNonOneFrames > 0) invalidReason += "时间缩放非1;";
                if (!wallConsistent) invalidReason += "墙钟与帧间隔不一致;";
                if (averageMs <= 0.1) invalidReason += "帧间隔接近零;";
                if (_stressMode && _stressShots < 30) invalidReason += "压力模式开火不足30发;";
                if (_stressMode && _stressReloads < 1) invalidReason += "压力模式无换弹;";
                if (_stressMode && _stressAbilitiesCast < 1) invalidReason += "压力模式未释放技能;";
                if (_stressMode && _minAliveEnemiesDuringMeasure < 8) invalidReason += "压力敌人数量未维持;";
            }

            _report.Clear();
            _report.Add(validSample ? "PASSED" : "FAILED");
            _report.Add("VALID_SAMPLE=" + (validSample ? "1" : "0"));
            if (!string.IsNullOrEmpty(invalidReason))
                _report.Add("INVALID_REASON=" + invalidReason);
            _report.Add("UNITY=" + Application.unityVersion);
            _report.Add("BUILD_DEVELOPMENT=" + IsDevelopmentBuild());
            _report.Add("RUN_IN_BACKGROUND=" + (Application.runInBackground ? "1" : "0"));
            _report.Add("GPU=" + SystemInfo.graphicsDeviceName);
            _report.Add("GRAPHICS_API=" + SystemInfo.graphicsDeviceType);
            _report.Add("QUALITY_PRESET=" + _activeGraphicsQuality.ToString().ToLowerInvariant());
            _report.Add("QUALITY_OVERRIDE=" + (_overrideGraphicsQuality ? "1" : "0"));
            _report.Add("CPU=" + SystemInfo.processorType);
            _report.Add("CPU_CORES=" + SystemInfo.processorCount.ToString(CultureInfo.InvariantCulture));
            _report.Add("MEMORY_MB=" + SystemInfo.systemMemorySize.ToString(CultureInfo.InvariantCulture));
            _report.Add("SCREEN=" + Screen.width + "x" + Screen.height);
            _report.Add("FULLSCREEN=" + (Screen.fullScreen ? "1" : "0"));
            _report.Add("VSYNC=" + QualitySettings.vSyncCount.ToString(CultureInfo.InvariantCulture));
            _report.Add("TARGET_FPS=" + Application.targetFrameRate.ToString(CultureInfo.InvariantCulture));
            _report.Add("APP_FOCUSED=" + (Application.isFocused ? "1" : "0"));
            _report.Add("WARMUP_FRAMES=" + _warmupFrames.ToString(CultureInfo.InvariantCulture));
            _report.Add("MEASURED_FRAMES=" + _measuredCount.ToString(CultureInfo.InvariantCulture));
            _report.Add("MEASURE_GAME_SECONDS=" + measureGameSeconds.ToString("0.000", CultureInfo.InvariantCulture));
            _report.Add("WALL_SECONDS=" + measureWallSeconds.ToString("0.0000", CultureInfo.InvariantCulture));
            _report.Add("SUM_FRAME_MS=" + total.ToString("0.0", CultureInfo.InvariantCulture));
            _report.Add("TIME_SCALE_NON_ONE_FRAMES=" + _timeScaleNonOneFrames.ToString(CultureInfo.InvariantCulture));
            _report.Add("SCENE_ENEMIES=" + _spawnedEnemies.ToString(CultureInfo.InvariantCulture));
            _report.Add("MIN_ALIVE_ENEMIES=" + (_minAliveEnemiesDuringMeasure == int.MaxValue ? 0 : _minAliveEnemiesDuringMeasure).ToString(CultureInfo.InvariantCulture));
            _report.Add("STRESS_MODE=" + (_stressMode ? "1" : "0"));
            _report.Add("STRESS_AMMO_STANDARD=" + (_stressMode && !_arena.Player.Weapons.InfiniteMagazine && !_arena.Player.Weapons.InfiniteReserve ? "1" : "0"));
            _report.Add("PERF_STAGE=" + (_stressMode ? _perfStage : 0).ToString(CultureInfo.InvariantCulture));
            _report.Add("STRESS_SHOTS_FIRED=" + _stressShots.ToString(CultureInfo.InvariantCulture));
            _report.Add("STRESS_RELOADS=" + _stressReloads.ToString(CultureInfo.InvariantCulture));
            _report.Add("STRESS_WEAPON_SWITCHES=" + _stressWeaponSwitches.ToString(CultureInfo.InvariantCulture));
            _report.Add("STRESS_ABILITIES_CAST=" + _stressAbilitiesCast.ToString(CultureInfo.InvariantCulture));
            _report.Add("STRESS_GRENADES_THROWN=" + _stressGrenadesThrown.ToString(CultureInfo.InvariantCulture));
            _report.Add("STRESS_RESPAWNS=" + _stressRespawns.ToString(CultureInfo.InvariantCulture));
            _report.Add("STRESS_EXPLOSIONS=" + _stressExplosions.ToString(CultureInfo.InvariantCulture));
            _report.Add("AVG_FPS=" + averageFps.ToString("0.00", CultureInfo.InvariantCulture));
            _report.Add("AVG_MS=" + averageMs.ToString("0.000", CultureInfo.InvariantCulture));
            _report.Add("P95_MS=" + p95.ToString("0.000", CultureInfo.InvariantCulture));
            _report.Add("P99_MS=" + p99.ToString("0.000", CultureInfo.InvariantCulture));
            _report.Add("MAX_MS=" + max.ToString("0.000", CultureInfo.InvariantCulture));
            _report.Add("ONE_PERCENT_LOW_FPS=" + onePercentLowFps.ToString("0.00", CultureInfo.InvariantCulture));
            int gc0Total = GC.CollectionCount(0) - _gc0AtStart;
            bool threadAllocReliable = !(_allocatedMax == 0L &&
                                         (gc0Total > 0 || (_gcAllocationRecorder.Valid && _gcAllocationMax > 0L)));
            _report.Add("GC_ALLOC_AVG_BYTES=" + FormatMetric(
                threadAllocReliable && _measuredCount > 0,
                _measuredCount > 0 ? _allocatedTotal / (double)_measuredCount : 0.0, "0"));
            _report.Add("GC_ALLOC_MAX_BYTES=" + FormatMetric(threadAllocReliable, _allocatedMax, "0"));
            _report.Add("THREAD_GC_COUNTER_RELIABLE=" + (threadAllocReliable ? "1" : "0"));
            _report.Add("GC_COLLECTIONS_0=" + (GC.CollectionCount(0) - _gc0AtStart).ToString(CultureInfo.InvariantCulture));
            _report.Add("GC_COLLECTIONS_1=" + (GC.CollectionCount(1) - _gc1AtStart).ToString(CultureInfo.InvariantCulture));
            _report.Add("GC_COLLECTIONS_2=" + (GC.CollectionCount(2) - _gc2AtStart).ToString(CultureInfo.InvariantCulture));
            _report.Add("PROFILER_GC_ALLOC_VALID=" + (_gcAllocationRecorder.Valid ? "1" : "0"));
            _report.Add("PROFILER_GC_ALLOC_AVG_BYTES=" + FormatMetric(
                _gcAllocationRecorder.Valid && _profilerSampleCount > 0,
                _profilerSampleCount > 0 ? _gcAllocationTotal / _profilerSampleCount : 0.0, "0"));
            _report.Add("PROFILER_GC_ALLOC_MAX_BYTES=" + FormatMetric(
                _gcAllocationRecorder.Valid && _profilerSampleCount > 0, _gcAllocationMax, "0"));
            _report.Add("PROFILER_MAIN_THREAD_VALID=" + (_mainThreadRecorder.Valid ? "1" : "0"));
            _report.Add("PROFILER_MAIN_THREAD_AVG_NS=" + FormatMetric(
                _mainThreadRecorder.Valid && _profilerSampleCount > 0,
                _profilerSampleCount > 0 ? _mainThreadTotal / _profilerSampleCount : 0.0, "0"));
            _report.Add("PROFILER_MAIN_THREAD_MAX_NS=" + FormatMetric(
                _mainThreadRecorder.Valid && _profilerSampleCount > 0, _mainThreadMax, "0"));
            _report.Add("PROFILER_MAIN_THREAD_AVG_MS=" + FormatMetric(
                _mainThreadRecorder.Valid && _profilerSampleCount > 0,
                _profilerSampleCount > 0 ? _mainThreadTotal / _profilerSampleCount / 1000000.0 : 0.0, "0.000"));
            _report.Add("PROFILER_RENDER_THREAD_VALID=" + (_renderThreadRecorder.Valid ? "1" : "0"));
            _report.Add("PROFILER_RENDER_THREAD_AVG_NS=" + FormatMetric(
                _renderThreadRecorder.Valid && _profilerSampleCount > 0,
                _profilerSampleCount > 0 ? _renderThreadTotal / _profilerSampleCount : 0.0, "0"));
            _report.Add("PROFILER_RENDER_THREAD_MAX_NS=" + FormatMetric(
                _renderThreadRecorder.Valid && _profilerSampleCount > 0, _renderThreadMax, "0"));
            _report.Add("PROFILER_RENDER_THREAD_AVG_MS=" + FormatMetric(
                _renderThreadRecorder.Valid && _profilerSampleCount > 0,
                _profilerSampleCount > 0 ? _renderThreadTotal / _profilerSampleCount / 1000000.0 : 0.0, "0.000"));
            _report.Add("PROFILER_DRAW_CALLS_VALID=" + (_drawCallsRecorder.Valid ? "1" : "0"));
            _report.Add("DRAW_CALLS_AVG=" + FormatMetric(
                _drawCallsRecorder.Valid && _profilerSampleCount > 0,
                _profilerSampleCount > 0 ? _drawCallsTotal / _profilerSampleCount : 0.0, "0"));
            _report.Add("DRAW_CALLS_MAX=" + FormatMetric(
                _drawCallsRecorder.Valid && _profilerSampleCount > 0, _drawCallsMax, "0"));
            _report.Add("PROFILER_SET_PASS_VALID=" + (_setPassRecorder.Valid ? "1" : "0"));
            _report.Add("SET_PASS_CALLS_AVG=" + FormatMetric(
                _setPassRecorder.Valid && _profilerSampleCount > 0,
                _profilerSampleCount > 0 ? _setPassTotal / _profilerSampleCount : 0.0, "0"));
            _report.Add("SET_PASS_CALLS_MAX=" + FormatMetric(
                _setPassRecorder.Valid && _profilerSampleCount > 0, _setPassMax, "0"));
            bool frameTimingEnabled = FrameTimingManager.IsFeatureEnabled();
            _report.Add("FRAME_TIMING_ENABLED=" + (frameTimingEnabled ? "1" : "0"));
            _report.Add("FRAME_TIMING_SAMPLES=" + _frameTimingSamples.ToString(CultureInfo.InvariantCulture));
            _report.Add("FRAME_TIMING_CPU_AVG_MS=" + FormatMetric(
                frameTimingEnabled && _frameTimingSamples > 0,
                _frameTimingSamples > 0 ? _cpuFrameTotal / _frameTimingSamples : 0.0, "0.000"));
            _report.Add("FRAME_TIMING_CPU_MAX_MS=" + FormatMetric(
                frameTimingEnabled && _frameTimingSamples > 0, _cpuFrameMax, "0.000"));
            _report.Add("FRAME_TIMING_RENDER_AVG_MS=" + FormatMetric(
                frameTimingEnabled && _frameTimingSamples > 0,
                _frameTimingSamples > 0 ? _renderCpuFrameTotal / _frameTimingSamples : 0.0, "0.000"));
            _report.Add("FRAME_TIMING_RENDER_MAX_MS=" + FormatMetric(
                frameTimingEnabled && _frameTimingSamples > 0, _renderCpuFrameMax, "0.000"));
            _report.Add("FRAME_TIMING_PRESENT_WAIT_AVG_MS=" + FormatMetric(
                frameTimingEnabled && _frameTimingSamples > 0,
                _frameTimingSamples > 0 ? _presentWaitTotal / _frameTimingSamples : 0.0, "0.000"));
            _report.Add("FRAME_TIMING_PRESENT_WAIT_MAX_MS=" + FormatMetric(
                frameTimingEnabled && _frameTimingSamples > 0, _presentWaitMax, "0.000"));
            _report.Add("FRAME_TIMING_GPU_SAMPLES=" + _gpuTimingSamples.ToString(CultureInfo.InvariantCulture));
            _report.Add("FRAME_TIMING_GPU_AVG_MS=" + FormatMetric(
                _gpuTimingSamples > 0,
                _gpuTimingSamples > 0 ? _gpuFrameTotal / _gpuTimingSamples : 0.0, "0.000"));
            _report.Add("FRAME_TIMING_GPU_MAX_MS=" + FormatMetric(
                _gpuTimingSamples > 0, _gpuFrameMax, "0.000"));
            _report.Add("ISOLATION_ANIMATION_OFF=" + (_disableAnimation ? "1" : "0"));
            _report.Add("ISOLATION_POSTFX_OFF=" + (_disablePostFx ? "1" : "0"));
            _report.Add("ISOLATION_HUD_OFF=" + (_disableHud ? "1" : "0"));
            _report.Add("ISOLATION_AUDIO_OFF=" + (_disableAudio ? "1" : "0"));
            _report.Add("ISOLATION_SHADOWS_OFF=" + (_disableShadows ? "1" : "0"));
            _report.Add("ISOLATION_MSAA_OFF=" + (_disableMsaa ? "1" : "0"));
            _report.Add("ISOLATION_PIXEL_LIGHTS_2=" + (_reducePixelLights ? "1" : "0"));
            _report.Add("SHOT=" + (_shotPath ?? string.Empty));
            WriteReport();
            _finished = true;
            _step = Step.Done;
            if (!validSample)
            {
                Debug.LogError("破阵协议性能采样无效：" + invalidReason);
                Application.Quit(2);
                return;
            }
            Debug.Log("破阵协议性能采样完成：平均 " + averageFps.ToString("0.0") + " FPS，P99 " +
                      p99.ToString("0.00") + " ms。");
            Application.Quit(0);
        }

        private static string IsDevelopmentBuild()
        {
#if DEVELOPMENT_BUILD
            return "1";
#else
            return "0";
#endif
        }

        private static string FormatMetric(bool valid, double value, string format)
        {
            return valid ? value.ToString(format, CultureInfo.InvariantCulture) : "N/A";
        }

        private static double Percentile(double[] sorted, double percentile)
        {
            if (sorted.Length == 0)
                return 0.0;
            double position = (sorted.Length - 1) * percentile;
            int lower = (int)Math.Floor(position);
            int upper = Math.Min(sorted.Length - 1, lower + 1);
            double blend = position - lower;
            return sorted[lower] * (1.0 - blend) + sorted[upper] * blend;
        }

        private static void CaptureScreenshot(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;
            Type captureType = Type.GetType("UnityEngine.ScreenCapture, UnityEngine.ScreenCaptureModule");
            if (captureType == null)
            {
                Debug.LogWarning("未加载 ScreenCaptureModule，跳过截图：" + path);
                return;
            }
            System.Reflection.MethodInfo method = captureType.GetMethod(
                "CaptureScreenshot", new[] { typeof(string), typeof(int) });
            if (method == null)
            {
                Debug.LogWarning("未找到截图接口，跳过截图：" + path);
                return;
            }
            method.Invoke(null, new object[] { path, 1 });
        }

        private void Fail(Exception exception)
        {
            if (_finished)
                return;
            _finished = true;
            _report.Clear();
            _report.Add("FAILED");
            _report.Add("VALID_SAMPLE=0");
            _report.Add(exception.ToString());
            WriteReport();
            Debug.LogException(exception);
            Application.Quit(1);
        }

        private void WriteReport()
        {
            try
            {
                EnsureParentDirectory(_reportPath);
                File.WriteAllLines(_reportPath, _report, new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static void EnsureParentDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
        }

        private static bool HasArg(string[] args, string key)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static string ReadArg(string[] args, string key, string fallback)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return fallback;
        }
    }
}
#endif
