#if UNITY_EDITOR || BP_ENABLE_DIAGNOSTICS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace BreachProtocol
{
    // 仅在构建程序带 -bpSmokeTest 启动时创建，用真实构建走完整个战役、全部首领和最终重开流程。
    public sealed class BuildSmokeRunner : MonoBehaviour
    {
        private enum SmokeStep
        {
            MainMenu,
            Arena,
            StageWaves,
            StageResult,
            FinalResult,
            Restart,
            Done
        }

        private readonly List<string> _report = new List<string>(24);
        private SmokeStep _step = SmokeStep.MainMenu;
        private ArenaController _arena;
        private ArenaController _previousArena;
        private string _reportPath;
        private string _savePath;
        private float _deadline;
        private int _waveSteps;
        private int _resultFrames;
        private int _seed;
        private int _aiSoakSteps;
        private int _smokeStartStage = 1;
        private int _soakRemaining;
        private int _maxWaveSteps;
        private const int BotSubstepsPerFrame = 4;
        private const float BotTickSeconds = 0.05f;
        private readonly HashSet<int> _botPickupIds = new HashSet<int>();
        private bool _botActive;
        private int _botShots;
        private int _botHits;
        private float _botDamage;
        private int _botReloads;
        private int _botSwitches;
        private int _botWeaponMask;
        private int _botPickups;
        private int _botRepositions;
        private int _botNoTargetSteps;
        private int _botMissStreak;
        private int _botMaxMissStreak;
        private int _botMissRepositions;
        private int _botWeaponCursor;
        private int _botDesiredWeapon;
        private int _escortSummons;
        private readonly Queue<string> _recentBotStates = new Queue<string>(8);
        private readonly List<string> _botStallSamples = new List<string>(24);
        private int _nextBotStateStep;
        private int _botNoDamageSteps;
        private int _botMaxNoDamageSteps;
        private int _botMaxNoTargetSteps;
        private int _nextBotNoDamageSampleAt;
        private bool _finished;

        public static bool IsRequested()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], "-bpSmokeTest", StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            _reportPath = ResolveReportPath(args);
            _savePath = ReadArg(args, "-bpSavePath",
                Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_reportPath)) ?? ".", "campaign-smoke-save.json"));
            _seed = ReadIntArg(args, "-bpSeed", 20261222);
            _aiSoakSteps = Math.Max(0, ReadIntArg(args, "-bpAiSoakSteps", 0));
            _smokeStartStage = Math.Max(1, ReadIntArg(args, "-bpSmokeStartStage", 1));
            // 让导航代理和其他按显示帧推进的组件与每帧四步固定时长征对齐。
            Time.captureFramerate = Mathf.Max(1, Mathf.RoundToInt(1f / (BotSubstepsPerFrame * BotTickSeconds)));
            _deadline = Time.realtimeSinceStartup + 180f;
        }

        private void Update()
        {
            if (_finished)
                return;
            try
            {
                if (Time.realtimeSinceStartup > _deadline)
                    throw new TimeoutException("构建程序自动试玩超时，当前步骤：" + _step);

                switch (_step)
                {
                    case SmokeStep.MainMenu:
                        WaitForMainMenu();
                        break;
                    case SmokeStep.Arena:
                        WaitForArena();
                        break;
                    case SmokeStep.StageWaves:
                        AdvanceWaves();
                        break;
                    case SmokeStep.StageResult:
                        WaitForNextStage();
                        break;
                    case SmokeStep.FinalResult:
                        AdvanceFinalResult();
                        break;
                    case SmokeStep.Restart:
                        WaitForRestart();
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private void WaitForMainMenu()
        {
            if (SceneManager.GetActiveScene().name != "MainMenu" || !BreachGame.Instance ||
                !FindObjectOfType<MainMenuController>())
                return;

            int totalStages = Mathf.Max(1, BreachGame.Instance.Campaign != null
                ? BreachGame.Instance.Campaign.TotalStages
                : 1);
            _smokeStartStage = Mathf.Clamp(_smokeStartStage, 1, totalStages);
            if (_smokeStartStage <= 1)
            {
                DeleteIfExists(_savePath);
                DeleteIfExists(_savePath + ".bak");
                DeleteIfExists(_savePath + ".tmp");
                BreachGame.Instance.SetCampaignSavePath(_savePath, true);
            }
            else
            {
                if (!File.Exists(_savePath))
                    throw new InvalidOperationException("指定起始关调试模式缺少模板存档：" + _savePath);
                BreachGame.Instance.SetCampaignSavePath(_savePath, false);
            }
            _report.Add("PASSED");
            _report.Add("SEED=" + _seed);
            _report.Add("AI_SOAK_STEPS=" + _aiSoakSteps);
            _report.Add("SMOKE_START_STAGE=" + _smokeStartStage);
            _report.Add("STEP=MAINMENU");
            _deadline = Time.realtimeSinceStartup + 180f;
            _escortSummons = 0;
            _maxWaveSteps = 0;
            if (_smokeStartStage <= 1)
            {
                if (!BreachGame.Instance.StartCampaign(0, 1))
                    throw new InvalidOperationException("无法从主菜单启动第一关");
            }
            else
            {
                BreachGame.Instance.StartStage(_smokeStartStage, true);
            }
            _step = SmokeStep.Arena;
        }

        private void WaitForArena()
        {
            if (SceneManager.GetActiveScene().name != "Arena" || !BreachGame.Instance ||
                !BreachGame.Instance.Arena || !BreachGame.Instance.Arena.Player)
                return;

            _arena = BreachGame.Instance.Arena;
            BeginStageSoak();
            _report.Add("STEP=ARENA");
            _waveSteps = 0;
            _nextBotStateStep = 100;
            _recentBotStates.Clear();
            _step = SmokeStep.StageWaves;
        }

        private void AdvanceWaves()
        {
            int stepsThisFrame = 0;
            while (stepsThisFrame < BotSubstepsPerFrame && !_arena.IsEnded && _waveSteps < 8000)
            {
                _arena.TickGame(BotTickSeconds);
                _waveSteps++;
                stepsThisFrame++;
                if (_soakRemaining > 0)
                {
                    _soakRemaining--;
                    if (_soakRemaining == 0)
                        BeginWeaponBot();
                    continue;
                }
                if (!_botActive)
                    BeginWeaponBot();
                CollectBotPickups();
                float damageBefore = _botDamage;
                StepWeaponBot();
                if (_botActive)
                    TrackBotProgress(damageBefore);
                if (_waveSteps >= _nextBotStateStep)
                {
                    _recentBotStates.Enqueue(DescribeBotState("BOT_SAMPLE"));
                    while (_recentBotStates.Count > 8)
                        _recentBotStates.Dequeue();
                    _nextBotStateStep += 200;
                }
            }
            if (_waveSteps >= 8000 && !_arena.IsEnded)
            {
                AppendTimeoutDiagnostics();
                throw new InvalidOperationException("关卡自动流程超过 8000 步仍未结束，关卡：" +
                                                    (_arena.CurrentStage != null ? _arena.CurrentStage.Index : 0));
            }
            if (!_arena.IsEnded)
                return;

            if (!_arena.Victory)
                throw new InvalidOperationException("自动试玩在胜利前进入了失败结算");
            HudController hud = FindObjectOfType<HudController>();
            if (!hud || !hud.ResultVisible)
                throw new InvalidOperationException("关卡结算界面未显示");
            if (_arena.CurrentStage == null)
                throw new InvalidOperationException("单机自动试玩没有进入战役关卡");

            int stageIndex = _arena.CurrentStage.Index;
            int totalStages = _arena.CampaignTotalStages;
            int expectedKills = CountEnemiesBetween(_smokeStartStage, stageIndex);
            int actualKills = BreachGame.Instance.Stats.Kills;
            int escortSummons = _escortSummons + (_arena ? _arena.SummonedEscortCount : 0);
            int expectedWithEscorts = expectedKills + escortSummons;
            if (actualKills != expectedWithEscorts)
                throw new InvalidOperationException("第 " + stageIndex + " 关累计击杀不符，期望 " +
                                                    expectedWithEscorts + "（基础 " + expectedKills +
                                                    " + 召唤 " + escortSummons + "），实际 " + actualKills);
            _report.Add("STAGE=" + stageIndex + "/" + totalStages);
            _maxWaveSteps = Mathf.Max(_maxWaveSteps, _waveSteps);
            _report.Add("STAGE_STEPS=" + stageIndex + ":" + _waveSteps);
            _report.Add("STAGE_BOT_MAX_NO_TARGET=" + _botMaxNoTargetSteps);
            _report.Add("STAGE_BOT_MAX_NO_DAMAGE=" + _botMaxNoDamageSteps);
            _report.Add("STAGE_BOT_MAX_MISS_STREAK=" + _botMaxMissStreak);
            AppendStallDiagnostics();

            if (stageIndex < totalStages)
            {
                _escortSummons += _arena.SummonedEscortCount;
                _previousArena = _arena;
                _arena.AdvanceToNextStage();
                _deadline = Time.realtimeSinceStartup + 180f;
                _step = SmokeStep.StageResult;
                return;
            }

            CampaignProgress progress = BreachGame.Instance.Progress;
            CampaignSpec campaign = BreachGame.Instance.Campaign;
            int expectedBossKills = 0;
            if (campaign != null)
                for (int i = 0; i < campaign.TotalStages; i++)
                    if (campaign.Stages[i].IsBossStage)
                        expectedBossKills++;
            if (progress.HighestUnlockedStage != totalStages || progress.BossKills != expectedBossKills ||
                progress.CompletedRuns != 1)
                throw new InvalidOperationException("战役完成后的解锁、首领或周目统计不符");
            for (int i = 0; i < totalStages; i++)
                if (!progress.StageCleared[i])
                    throw new InvalidOperationException("第 " + (i + 1) + " 关通关状态未写入档案");
            if (progress.Credits <= 0 || progress.Alloy <= 0 || progress.DataCores <= 0)
                throw new InvalidOperationException("战役掉落没有写入资源库存");
            if (campaign == null || campaign.TotalStages != totalStages)
                throw new InvalidOperationException("战役配置不可用");
            ValidateWeaponBot();

            _report.Add("STEP=CAMPAIGN_VICTORY");
            _report.Add("BOT_MODE=WEAPON_RAYCAST");
            _report.Add("BOT_INVULNERABLE=1");
            _report.Add("KILLS=" + BreachGame.Instance.Stats.Kills);
            _report.Add("BOSS_KILLS=" + progress.BossKills);
            _report.Add("REWARD=" + progress.Credits + "/" + progress.Alloy + "/" + progress.DataCores);
            _report.Add("SHOTS_FIRED=" + _botShots);
            _report.Add("SHOTS_HIT=" + _botHits);
            _report.Add("DAMAGE_DEALT=" + _botDamage.ToString("0.###"));
            _report.Add("RELOADS=" + _botReloads);
            _report.Add("WEAPON_SWITCHES=" + _botSwitches);
            _report.Add("WEAPONS_FIRED=" + BuildFiredWeaponList());
            _report.Add("PICKUPS_COLLECTED=" + _botPickups);
            _report.Add("BOUNTY_REWARDS=" + BreachGame.Instance.Stats.BountyRewards);
            _report.Add("OVERDRIVE_BURSTS=" + BreachGame.Instance.Stats.OverdriveBursts);
            _report.Add("OVERDRIVE_BURST_KILLS=" + BreachGame.Instance.Stats.OverdriveBurstKills);
            _report.Add("BOT_REPOSITIONS=" + _botRepositions);
            _report.Add("BOT_MISS_REPOSITIONS=" + _botMissRepositions);
            _report.Add("MAX_STAGE_STEPS=" + _maxWaveSteps);
            _resultFrames = 0;
            _step = SmokeStep.FinalResult;
        }

        private void WaitForNextStage()
        {
            ArenaController current = BreachGame.Instance ? BreachGame.Instance.Arena : null;
            if (!current || current == _previousArena || !current.Player || current.Wave == null)
                return;
            _arena = current;
            BeginStageSoak();
            _waveSteps = 0;
            _nextBotStateStep = 100;
            _recentBotStates.Clear();
            _deadline = Time.realtimeSinceStartup + 180f;
            _step = SmokeStep.StageWaves;
        }

        private void BeginStageSoak()
        {
            if (!_arena || !_arena.Player)
                return;
            int stageIndex = _arena.CurrentStage != null ? _arena.CurrentStage.Index : 0;
            UnityEngine.Random.InitState(unchecked(_seed * 397 + stageIndex * 7919));
            _soakRemaining = _aiSoakSteps;
            _botActive = false;
            _botPickupIds.Clear();
            _botStallSamples.Clear();
            _botNoDamageSteps = 0;
            _botMaxNoDamageSteps = 0;
            _botMaxNoTargetSteps = 0;
            _botMissStreak = 0;
            _botMaxMissStreak = 0;
            _nextBotNoDamageSampleAt = 300;
            _arena.Player.SetDiagnosticInvulnerable(true);
            if (_soakRemaining == 0)
                BeginWeaponBot();
        }

        private void BeginWeaponBot()
        {
            if (!_arena || !_arena.Player || !_arena.Player.Weapons)
                return;
            _botActive = true;
            _botNoTargetSteps = 0;
            _botMissStreak = 0;
            int count = _arena.Player.Weapons.WeaponCount;
            int stage = _arena.CurrentStage != null ? _arena.CurrentStage.Index : 1;
            _botWeaponCursor = count > 0 ? Mathf.Abs(stage) % count : 0;
            _botDesiredWeapon = _botWeaponCursor;
            EnsureBotWeapon();
        }

        private void CollectBotPickups()
        {
            PlayerController player = _arena != null ? _arena.Player : null;
            if (!player || !player.IsAlive || _arena.ActivePickups == null)
                return;
            List<Pickup> snapshot = new List<Pickup>(_arena.ActivePickups);
            for (int i = 0; i < snapshot.Count; i++)
            {
                Pickup pickup = snapshot[i];
                if (!pickup)
                    continue;
                int id = pickup.GetInstanceID();
                if (!_botPickupIds.Add(id))
                    continue;
                player.SetDiagnosticPosition(pickup.transform.position - Vector3.up * 0.42f);
                if (pickup.TryCollect(player))
                    _botPickups++;
            }
        }

        private void EnsureBotWeapon()
        {
            PlayerController player = _arena != null ? _arena.Player : null;
            if (!player || !player.Weapons || player.Weapons.IsReloading)
                return;
            WeaponController weapons = player.Weapons;
            int desired = Mathf.Clamp(_botDesiredWeapon, 0, Mathf.Max(0, weapons.WeaponCount - 1));
            if (!weapons.IsWeaponUnlocked(desired))
            {
                desired = weapons.CurrentWeaponIndex;
                if (!weapons.IsWeaponUnlocked(desired))
                {
                    for (int i = 0; i < weapons.WeaponCount; i++)
                    {
                        if (!weapons.IsWeaponUnlocked(i))
                            continue;
                        desired = i;
                        break;
                    }
                }
                _botDesiredWeapon = desired;
            }
            if (weapons.CurrentWeaponIndex == desired)
                return;
            if (weapons.ServerTrySwitch((byte)desired))
                _botSwitches++;
        }

        private void StepWeaponBot()
        {
            PlayerController player = _arena != null ? _arena.Player : null;
            if (!_botActive || !player || !player.IsAlive || !player.Weapons)
                return;
            WeaponController weapons = player.Weapons;
            if (weapons.IsReloading)
                return;
            EnsureBotWeapon();
            int index = weapons.CurrentWeaponIndex;
            WeaponRuntime weapon = weapons.CurrentWeapon;
            if (weapon == null)
                return;
            if (weapon.Magazine <= 0)
            {
                if (weapon.Reserve > 0)
                {
                    if (weapons.ServerTryReload((byte)index))
                        _botReloads++;
                }
                else
                {
                    SwitchBotToLoadedWeapon();
                }
                return;
            }

            EnemyController target = FindVisibleBotTarget(player);
            if (!target)
            {
                _botNoTargetSteps++;
                if (_botNoTargetSteps >= 24 && TryRepositionBot(player))
                {
                    _botNoTargetSteps = 0;
                    _botRepositions++;
                }
                return;
            }

            _botNoTargetSteps = 0;
            if (_botMissStreak >= 8)
            {
                if (_botStallSamples.Count < 24)
                    _botStallSamples.Add(DescribeBotState("BOT_MISS_BEFORE_REPOSITION"));
                bool moved = TryRepositionBot(player, target);
                _botMissStreak = 0;
                if (moved)
                {
                    _botRepositions++;
                    _botMissRepositions++;
                    return;
                }
            }
            player.SetDiagnosticAimPoint(target.AimTransform.position);
            if (!weapons.DiagnosticTryFire(true, out ShotOutcome outcome))
                return;
            _botShots++;
            if (outcome.HitEnemy)
            {
                _botHits++;
                _botMissStreak = 0;
            }
            else
            {
                _botMissStreak++;
                if (_botMissStreak > _botMaxMissStreak)
                    _botMaxMissStreak = _botMissStreak;
            }
            _botDamage += outcome.Damage;
            _botWeaponMask |= 1 << index;
            if (outcome.Killed)
                RotateBotWeapon();
        }

        private void TrackBotProgress(float damageBefore)
        {
            if (_botNoTargetSteps > _botMaxNoTargetSteps)
                _botMaxNoTargetSteps = _botNoTargetSteps;
            if (_botDamage > damageBefore + 0.0001f)
            {
                _botNoDamageSteps = 0;
                _nextBotNoDamageSampleAt = 300;
                return;
            }
            _botNoDamageSteps++;
            if (_botNoDamageSteps > _botMaxNoDamageSteps)
                _botMaxNoDamageSteps = _botNoDamageSteps;
            if (_botNoDamageSteps >= _nextBotNoDamageSampleAt)
            {
                if (_botStallSamples.Count < 24)
                    _botStallSamples.Add(DescribeBotState("BOT_STALL"));
                _nextBotNoDamageSampleAt += 600;
            }
        }

        private void AppendStallDiagnostics()
        {
            if (_botStallSamples.Count <= 0)
                return;
            _report.Add("BOT_STALL_SAMPLES_BEGIN");
            for (int i = 0; i < _botStallSamples.Count; i++)
                _report.Add(_botStallSamples[i]);
            _report.Add("BOT_STALL_SAMPLES_END");
            _botStallSamples.Clear();
        }

        private EnemyController FindVisibleBotTarget(PlayerController player)
        {
            EnemyController best = null;
            float bestDistance = float.MaxValue;
            Vector3 origin = player.AimOrigin;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive || enemy.IsRemoteView)
                    continue;
                Vector3 target = enemy.AimTransform.position;
                Vector3 delta = target - origin;
                float distance = delta.magnitude;
                if (distance < 0.05f || distance >= bestDistance)
                    continue;
                if (!CombatQueries.RaycastForTeam(Team.PlayerTeam, new Ray(origin, delta / distance),
                        distance + 1.5f, out RaycastHit hit))
                    continue;
                if (ResolveHitEnemy(hit) != enemy)
                    continue;
                best = enemy;
                bestDistance = distance;
            }
            return best;
        }

        private bool TryRepositionBot(PlayerController player, EnemyController preferred = null)
        {
            if (!TryFindBotReposition(player, preferred, out Vector3 position))
                return false;
            player.SetDiagnosticPosition(position);
            return true;
        }

        private bool TryFindBotReposition(PlayerController player, out Vector3 destination)
        {
            return TryFindBotReposition(player, null, out destination);
        }

        private bool TryFindBotReposition(PlayerController player, EnemyController preferred, out Vector3 destination)
        {
            destination = default;
            if (preferred && preferred.IsAlive && !preferred.IsRemoteView &&
                TryFindBotRepositionForEnemy(preferred, out destination))
                return true;
            for (int e = 0; e < RuntimeRegistry.Enemies.Count; e++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[e];
                if (!enemy || !enemy.IsAlive || enemy.IsRemoteView || enemy == preferred)
                    continue;
                if (TryFindBotRepositionForEnemy(enemy, out destination))
                    return true;
            }
            return false;
        }

        private bool TryFindBotRepositionForEnemy(EnemyController enemy, out Vector3 destination)
        {
            destination = default;
            bool hasFallback = false;
            Vector3 fallback = default;
            for (int ring = 0; ring < 2; ring++)
            {
                float distance = 4.5f + ring * 3.5f;
                for (int direction = 0; direction < 12; direction++)
                {
                    float angle = direction * 30f * Mathf.Deg2Rad;
                    Vector3 candidate = enemy.transform.position +
                                        new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                    if (Mathf.Abs(candidate.x) > GameRules.PlayableHalfExtentX - 0.8f ||
                        Mathf.Abs(candidate.z) > GameRules.PlayableHalfExtentZ - 0.8f)
                        continue;
                    if (!NavMesh.SamplePosition(candidate, out NavMeshHit navHit, 2.5f, NavMesh.AllAreas))
                        continue;
                    Vector3 position = navHit.position + Vector3.up * 0.05f;
                    if (Physics.CheckCapsule(position + Vector3.up * 0.42f,
                            position + Vector3.up * 1.42f, 0.28f, Layers.GroundMask,
                            QueryTriggerInteraction.Ignore))
                        continue;
                    Vector3 origin = position + Vector3.up * 1.5f;
                    Vector3 target = enemy.AimTransform.position;
                    Vector3 delta = target - origin;
                    float length = delta.magnitude;
                    if (length < 0.2f ||
                        !CombatQueries.RaycastForTeam(Team.PlayerTeam, new Ray(origin, delta / length),
                            length + 1.5f, out RaycastHit hit) || ResolveHitEnemy(hit) != enemy)
                        continue;
                    if (!HasWideBotShotLine(origin, target, enemy))
                    {
                        if (!hasFallback)
                        {
                            fallback = position;
                            hasFallback = true;
                        }
                        continue;
                    }
                    destination = position;
                    return true;
                }
            }
            if (hasFallback)
            {
                destination = fallback;
                return true;
            }
            return false;
        }

        private static bool HasWideBotShotLine(Vector3 origin, Vector3 center, EnemyController enemy)
        {
            Vector3 right = enemy.transform.right * 0.24f;
            return BotRayHitsEnemy(origin, center - right, enemy) && BotRayHitsEnemy(origin, center + right, enemy);
        }

        private static bool BotRayHitsEnemy(Vector3 origin, Vector3 target, EnemyController enemy)
        {
            Vector3 delta = target - origin;
            float distance = delta.magnitude;
            return distance >= 0.2f &&
                   CombatQueries.RaycastForTeam(Team.PlayerTeam, new Ray(origin, delta / distance),
                       distance + 1.5f, out RaycastHit hit) && ResolveHitEnemy(hit) == enemy;
        }

        private void AppendTimeoutDiagnostics()
        {
            _report.Add("TIMEOUT_DIAGNOSTICS_BEGIN");
            foreach (string sample in _recentBotStates)
                _report.Add(sample);
            _report.Add(DescribeBotState("BOT_FINAL"));
            PlayerController player = _arena != null ? _arena.Player : null;
            bool repositionAvailable = player && TryFindBotReposition(player, out Vector3 _);
            _report.Add("BOT_REPOSITION_AVAILABLE=" + (repositionAvailable ? "1" : "0"));
            _report.Add("TIMEOUT_DIAGNOSTICS_END");
        }

        private string DescribeBotState(string tag)
        {
            StringBuilder builder = new StringBuilder(640);
            builder.Append(tag);
            builder.Append(" step=").Append(_waveSteps);
            builder.Append(" soak=").Append(_soakRemaining);
            builder.Append(" bot=").Append(_botActive ? "1" : "0");
            builder.Append(" shots=").Append(_botShots);
            builder.Append(" hits=").Append(_botHits);
            builder.Append(" damage=").Append(_botDamage.ToString("0.0", CultureInfo.InvariantCulture));
            builder.Append(" reloads=").Append(_botReloads);
            builder.Append(" switches=").Append(_botSwitches);
            builder.Append(" pickups=").Append(_botPickups);
            builder.Append(" noTarget=").Append(_botNoTargetSteps);
            builder.Append(" missStreak=").Append(_botMissStreak);
            builder.Append(" repos=").Append(_botRepositions);
            builder.Append(" desired=").Append(_botDesiredWeapon + 1);

            StageSpec stage = _arena != null ? _arena.CurrentStage : null;
            WaveManager wave = _arena != null ? _arena.Wave : null;
            builder.Append(" stage=").Append(stage != null ? stage.Index : 0);
            if (wave != null)
            {
                builder.Append(" wave=").Append(wave.CurrentWaveNumber).Append("/").Append(wave.TotalWaves);
                builder.Append(" phase=").Append(wave.Phase);
                builder.Append(" remaining=").Append(wave.RemainingEnemies);
                builder.Append(" onField=").Append(wave.OnFieldEnemies);
                builder.Append(" pending=").Append(wave.PendingReinforcements);
                builder.Append(" warning=").Append(wave.WarningActive ? "1" : "0");
                if (wave.WarningActive)
                    builder.Append(" pendingKind=").Append(wave.PendingKind);
            }

            PlayerController player = _arena != null ? _arena.Player : null;
            if (player != null)
            {
                builder.Append(" player=").Append(DescribeVector(player.transform.position));
                builder.Append(" aimOrigin=").Append(DescribeVector(player.AimOrigin));
                builder.Append(" aimForward=").Append(DescribeVector(player.AimRotation * Vector3.forward));
                builder.Append(" alive=").Append(player.IsAlive ? "1" : "0");
                WeaponController weapons = player.Weapons;
                if (weapons != null)
                {
                    WeaponRuntime current = weapons.CurrentWeapon;
                    builder.Append(" weapon=").Append(weapons.CurrentWeaponIndex + 1);
                    builder.Append(" weaponName=").Append(current != null && current.Spec != null
                        ? current.Spec.Id
                        : "none");
                    builder.Append(" reloading=").Append(weapons.IsReloading ? "1" : "0");
                    builder.Append(" reloadRemaining=").Append(
                        weapons.ReloadRemaining.ToString("0.00", CultureInfo.InvariantCulture));
                    builder.Append(" infiniteReserve=").Append(weapons.InfiniteReserve ? "1" : "0");
                    builder.Append(" infiniteMagazine=").Append(weapons.InfiniteMagazine ? "1" : "0");
                    builder.Append(" unlocked=").Append(weapons.UnlockedMask);
                    builder.Append(" ammo=");
                    for (int i = 0; i < weapons.WeaponCount; i++)
                    {
                        if (i > 0)
                            builder.Append(",");
                        builder.Append(i + 1).Append(":");
                        builder.Append(weapons.IsWeaponUnlocked(i) ? "U" : "L").Append(":");
                        builder.Append(weapons.MagazineAt(i)).Append("/").Append(weapons.ReserveAt(i));
                    }
                }
            }

            EnemyController visibleTarget = player != null ? FindVisibleBotTarget(player) : null;
            builder.Append(" visibleTarget=").Append(visibleTarget != null ? visibleTarget.GetInstanceID() : 0);
            int aliveEnemies = 0;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive || enemy.IsRemoteView)
                    continue;
                aliveEnemies++;
                if (aliveEnemies > 12)
                    continue;
                builder.Append(" | enemy=").Append(enemy.GetInstanceID());
                builder.Append(" kind=").Append(enemy.Spec != null ? enemy.Spec.Kind : EnemyKind.Assault);
                builder.Append(" boss=").Append(enemy.Spec != null && enemy.Spec.IsBoss ? "1" : "0");
                builder.Append(" hp=").Append(enemy.HealthNormalized.ToString("0.000", CultureInfo.InvariantCulture));
                builder.Append(" pos=").Append(DescribeVector(enemy.transform.position));
                builder.Append(" aim=").Append(DescribeVector(enemy.AimTransform.position));
                builder.Append(" phase2=").Append(enemy.IsPhaseTwo ? "1" : "0");
                builder.Append(" ray=").Append(DescribeTargetRay(player, enemy));
            }
            builder.Append(" aliveEnemies=").Append(aliveEnemies);
            return builder.ToString();
        }

        private static string DescribeVector(Vector3 value)
        {
            return "(" + value.x.ToString("0.00", CultureInfo.InvariantCulture) + "," +
                   value.y.ToString("0.00", CultureInfo.InvariantCulture) + "," +
                   value.z.ToString("0.00", CultureInfo.InvariantCulture) + ")";
        }

        private static string DescribeTargetRay(PlayerController player, EnemyController enemy)
        {
            if (!player || !enemy)
                return "NO_ACTOR";
            Vector3 origin = player.AimOrigin;
            Vector3 target = enemy.AimTransform.position;
            Vector3 delta = target - origin;
            float distance = delta.magnitude;
            if (distance < 0.05f)
                return "TOO_CLOSE";
            if (!CombatQueries.RaycastForTeam(Team.PlayerTeam, new Ray(origin, delta / distance),
                    distance + 1.5f, out RaycastHit hit))
                return "NO_HIT";
            EnemyController hitEnemy = ResolveHitEnemy(hit);
            if (hitEnemy == enemy)
                return "TARGET@" + hit.distance.ToString("0.00", CultureInfo.InvariantCulture);
            if (hitEnemy)
                return "OTHER_ENEMY@" + hit.distance.ToString("0.00", CultureInfo.InvariantCulture);
            Transform parent = hit.collider.transform.parent;
            return "BLOCKED@" + hit.distance.ToString("0.00", CultureInfo.InvariantCulture) + ":" +
                   hit.collider.name + (parent ? "<" + parent.name + ">" : string.Empty);
        }

        private static EnemyController ResolveHitEnemy(RaycastHit hit)
        {
            HitZone zone = hit.collider.GetComponent<HitZone>();
            return zone ? zone.Owner : hit.collider.GetComponentInParent<EnemyController>();
        }

        private void RotateBotWeapon()
        {
            PlayerController player = _arena != null ? _arena.Player : null;
            if (!player || !player.Weapons)
                return;
            WeaponController weapons = player.Weapons;
            int count = weapons.WeaponCount;
            if (count <= 0)
                return;
            for (int step = 1; step <= count; step++)
            {
                int candidate = (weapons.CurrentWeaponIndex + step) % count;
                if (!weapons.IsWeaponUnlocked(candidate))
                    continue;
                _botWeaponCursor = candidate;
                _botDesiredWeapon = candidate;
                if (weapons.ServerTrySwitch((byte)candidate))
                    _botSwitches++;
                return;
            }
        }

        private void SwitchBotToLoadedWeapon()
        {
            PlayerController player = _arena != null ? _arena.Player : null;
            if (!player || !player.Weapons)
                return;
            WeaponController weapons = player.Weapons;
            for (int step = 1; step <= weapons.WeaponCount; step++)
            {
                int candidate = (weapons.CurrentWeaponIndex + step) % weapons.WeaponCount;
                if (!weapons.IsWeaponUnlocked(candidate) ||
                    weapons.MagazineAt(candidate) + weapons.ReserveAt(candidate) <= 0)
                    continue;
                _botDesiredWeapon = candidate;
                if (weapons.ServerTrySwitch((byte)candidate))
                    _botSwitches++;
                return;
            }
        }

        private void ValidateWeaponBot()
        {
            SessionStats stats = BreachGame.Instance.Stats;
            if (_botShots <= 0 || _botHits <= 0 || _botDamage <= 0f || stats.DamageDealt <= 0f)
                throw new InvalidOperationException("武器试玩没有形成真实命中与伤害结算");
            if (stats.ShotsFired != _botShots || stats.ShotsHit != _botHits)
                throw new InvalidOperationException("武器试玩的开火统计与生产射线统计不一致，期望 " +
                                                    _botShots + "/" + _botHits + "，实际 " +
                                                    stats.ShotsFired + "/" + stats.ShotsHit);
            if ((_botWeaponMask & 0b11111) != 0b11111)
                throw new InvalidOperationException("武器试玩没有实际使用全部五把武器，发射掩码：" +
                                                    BuildFiredWeaponList());
            if (_botReloads <= 0 || _botSwitches <= 0)
                throw new InvalidOperationException("武器试玩没有走完换弹与切换流程");
            if (_botPickups < 3)
                throw new InvalidOperationException("武器试玩没有通过地面拾取解锁 S-12、V-4 与 AWM");
        }

        private string BuildFiredWeaponList()
        {
            List<string> fired = new List<string>(5);
            for (int i = 0; i < 5; i++)
                if ((_botWeaponMask & (1 << i)) != 0)
                    fired.Add((i + 1).ToString());
            return fired.Count > 0 ? string.Join(",", fired.ToArray()) : "NONE";
        }

        private void AdvanceFinalResult()
        {
            _resultFrames++;
            if (_resultFrames < 3)
                return;
            _previousArena = _arena;
            BreachGame.Instance.RestartArena();
            _deadline = Time.realtimeSinceStartup + 180f;
            _step = SmokeStep.Restart;
        }

        private void WaitForRestart()
        {
            ArenaController current = BreachGame.Instance ? BreachGame.Instance.Arena : null;
            if (!current || current == _previousArena || !current.Player || current.Wave == null)
                return;
            if (BreachGame.Instance.Stats.Kills != 0 || BreachGame.Instance.Stats.DamageDealt != 0f ||
                current.Wave.CurrentWaveNumber != 1 || current.IsEnded)
                throw new InvalidOperationException("重开后统计或首波状态没有清零");

            _report.Add("STEP=RESTART");
            _report.Add("RESET=OK");
            _finished = true;
            _step = SmokeStep.Done;
            WriteReport();
            Debug.Log("破阵协议构建程序自动冒烟试玩通过。");
            Application.Quit(0);
        }

        private static int CountEnemiesBetween(int firstStageNumber, int lastStageNumber)
        {
            CampaignSpec campaign = BreachGame.Instance != null ? BreachGame.Instance.Campaign : null;
            int total = 0;
            if (campaign == null || campaign.Stages == null)
                return total;
            for (int s = 0; s < campaign.Stages.Length; s++)
            {
                StageSpec stage = campaign.Stages[s];
                if (stage == null || stage.Index < firstStageNumber || stage.Index > lastStageNumber)
                    continue;
                for (int w = 0; w < stage.Waves.Length; w++)
                    total += stage.Waves[w].TotalEnemies;
            }
            return total;
        }

        private void Fail(Exception exception)
        {
            if (_finished)
                return;
            _finished = true;
            _report.Insert(0, "FAILED");
            _report.Add(exception.ToString());
            WriteReport();
            Debug.LogException(exception);
            Application.Quit(1);
        }

        private void WriteReport()
        {
            try
            {
                string directory = Path.GetDirectoryName(Path.GetFullPath(_reportPath));
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);
                File.WriteAllLines(_reportPath, _report, new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static string ResolveReportPath(string[] args)
        {
            return ReadArg(args, "-bpSmokeReport",
                Path.Combine(Application.persistentDataPath, "bp_smoke_report.txt"));
        }

        private static string ReadArg(string[] args, string key, string fallback)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return fallback;
        }

        private static int ReadIntArg(string[] args, string key, int fallback)
        {
            string value = ReadArg(args, key, null);
            return int.TryParse(value, out int parsed) ? parsed : fallback;
        }

        private static void DeleteIfExists(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                File.Delete(path);
        }
    }
}
#endif
