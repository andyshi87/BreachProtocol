using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public enum WavePhase
    {
        Preparing,
        Spawning,
        Fighting,
        AwaitingUpgrade,
        Finished
    }

    public sealed class WaveManager
    {
        private readonly ArenaController _arena;
        private ArenaLayout _layout;
        private readonly WaveSpec[] _waves;
        private readonly System.Func<int, WaveSpec> _endlessWaveFactory;
        private readonly EnemySpec[] _enemySpecs;
        private readonly List<EnemyKind> _queue = new List<EnemyKind>(12);
        private int _queueIndex;
        private int _waveIndex = -1;
        private float _preparationRemaining;
        private float _warningRemaining;
        private bool _warningActive;
        private EnemyKind _pendingKind;
        private Vector3 _pendingPosition;
        private GameObject _warningObject;
        private int _spawnedThisWave;
        private bool _clientSynced;
        private int _clientRemaining;
        private bool _clientWarningShown;
        private Vector3 _clientWarningPosition;
        private float _clientWarningPulse;
        private bool _tutorialEnemyHintShown;
        private WaveSpec _currentWave;

        public WavePhase Phase { get; private set; } = WavePhase.Finished;
        public int WaveIndex => _waveIndex;
        public int TotalWaves => _endlessWaveFactory != null ? int.MaxValue : (_waves != null ? _waves.Length : 0);
        public int CurrentWaveNumber => _waveIndex + 1;
        public float PreparationRemaining => _preparationRemaining;
        public float WarningRemaining => _warningRemaining;
        public bool WarningActive => _warningActive;
        public bool Finished => Phase == WavePhase.Finished;
        public bool AwaitingUpgrade => Phase == WavePhase.AwaitingUpgrade;
        public bool IsClientSynced => _clientSynced;
        public bool IsEndlessWaveStream => _endlessWaveFactory != null;
        public Vector3 WarningPosition => _pendingPosition;
        public EnemyKind PendingKind => _pendingKind;

        public int RemainingEnemies
        {
            get
            {
                if (_clientSynced)
                    return Mathf.Max(0, _clientRemaining);
                int remaining = _queue.Count - _queueIndex;
                remaining += _arena.AliveEnemyCount;
                return Mathf.Max(0, remaining);
            }
        }

        public int OnFieldEnemies => _arena != null ? _arena.AliveEnemyCount : 0;

        public int PendingReinforcements
        {
            get
            {
                if (_clientSynced)
                    return Mathf.Max(0, _clientRemaining - OnFieldEnemies);
                return Mathf.Max(0, _queue.Count - _queueIndex);
            }
        }

        public WaveManager(ArenaController arena, ArenaLayout layout, WaveSpec[] waves, EnemySpec[] enemySpecs,
            System.Func<int, WaveSpec> endlessWaveFactory = null)
        {
            _arena = arena;
            _layout = layout;
            _waves = waves;
            _enemySpecs = enemySpecs;
            _endlessWaveFactory = endlessWaveFactory;
        }

        public void Start()
        {
            _queue.Clear();
            _queueIndex = 0;
            _waveIndex = -1;
            _tutorialEnemyHintShown = false;
            _currentWave = null;
            Phase = WavePhase.Finished;
            BeginNextWave();
        }

        /// <summary>客户端不运行波次生成，只读取主机快照。</summary>
        public void ConfigureClient()
        {
            _clientSynced = true;
            _queue.Clear();
            _queueIndex = 0;
            _waveIndex = 0;
            _clientRemaining = 0;
            Phase = WavePhase.Preparing;
            _preparationRemaining = 0f;
            _warningActive = false;
            _warningRemaining = 0f;
        }

        public void ApplySnapshot(in LanWaveSnapshot snapshot)
        {
            if (!_clientSynced)
                return;
            _waveIndex = snapshot.WaveIndex;
            Phase = (WavePhase)Mathf.Clamp(
                (int)snapshot.Phase,
                (int)WavePhase.Preparing,
                (int)WavePhase.Finished);
            _preparationRemaining = Mathf.Max(0f, snapshot.PreparationRemaining);
            _warningRemaining = Mathf.Max(0f, snapshot.WarningRemaining);
            _warningActive = snapshot.WarningActive;
            _pendingKind = (EnemyKind)snapshot.WarningKind;
            _pendingPosition = snapshot.WarningPosition;
            _clientRemaining = Mathf.Max(0, snapshot.RemainingEnemies);
            if (_warningActive)
            {
                bool moved = (_pendingPosition - _clientWarningPosition).sqrMagnitude > 0.04f;
                if (!_clientWarningShown || moved || !_warningObject)
                {
                    DestroyWarning();
                    CreateWarning(_pendingPosition);
                    _clientWarningPosition = _pendingPosition;
                    _clientWarningShown = true;
                    _clientWarningPulse = 0f;
                }
            }
            else if (_clientWarningShown)
            {
                DestroyWarning();
                _clientWarningShown = false;
            }
        }

        /// <summary>客户端预警标记的本地脉冲动画，不推进波次或生成。</summary>
        public void TickClientPresentation(float deltaTime)
        {
            if (!_clientSynced || !_warningObject || deltaTime <= 0f)
                return;
            _clientWarningPulse += deltaTime * 12f;
            float pulse = 1f + Mathf.Sin(_clientWarningPulse) * 0.10f;
            _warningObject.transform.localScale = new Vector3(1.8f * pulse, 0.10f, 1.8f * pulse);
        }

        private void BeginNextWave()
        {
            _waveIndex++;
            WaveSpec wave;
            if (_endlessWaveFactory != null)
            {
                wave = _endlessWaveFactory(_waveIndex + 1);
            }
            else
            {
                if (_waves == null || _waveIndex >= _waves.Length)
                {
                    _currentWave = null;
                    Phase = WavePhase.Finished;
                    return;
                }
                wave = _waves[_waveIndex];
            }
            if (wave == null || wave.Entries == null)
            {
                _currentWave = null;
                Phase = WavePhase.Finished;
                return;
            }
            _currentWave = wave;
            _queue.Clear();
            for (int i = 0; i < wave.Entries.Length; i++)
                for (int count = 0; count < wave.Entries[i].Count; count++)
                    _queue.Add(wave.Entries[i].Kind);
            _queueIndex = 0;
            _spawnedThisWave = 0;
            _arena.Game.Stats.WaveReached = Mathf.Max(_arena.Game.Stats.WaveReached, _waveIndex + 1);
            _arena.PrepareWave(_waveIndex, wave);
            _arena.RefreshWaveSupplies(_waveIndex);
            _arena.PrepareWaveBounty(_waveIndex, wave.TotalEnemies);
            _preparationRemaining = wave.PreparationSeconds;
            _warningActive = false;
            _warningRemaining = 0f;
            DestroyWarning();
            Phase = WavePhase.Preparing;
            bool firstStageOpening = _waveIndex == 0 && _arena.CurrentStage != null &&
                                     _arena.CurrentStage.Index == 1;
            string message = "第 " + (_waveIndex + 1) + " 波准备  " + wave.PreparationSeconds.ToString("0") + " 秒";
            if (firstStageOpening)
                message += " · 右键开镜 · 掩体回盾 · 射击发光终端触发装置";
            bool eliteEvent = _endlessWaveFactory != null &&
                              EndlessProgressionRules.IsEliteEventWave(_waveIndex + 1);
            if (eliteEvent)
            {
                EliteAffix affix = EndlessProgressionRules.EliteAffixForWave(_waveIndex + 1);
                message += " · 精英事件：" + EndlessProgressionRules.EliteTitle(affix) + "入场";
            }
            _arena.ShowToast(message, eliteEvent ? 5.2f : firstStageOpening ? 4.5f : 2.8f);
        }

        public void Tick(float deltaTime)
        {
            if (_clientSynced || deltaTime <= 0f || Phase == WavePhase.Finished ||
                Phase == WavePhase.AwaitingUpgrade)
                return;

            WaveSpec wave = _currentWave;
            if (wave == null)
            {
                Phase = WavePhase.Finished;
                return;
            }
            if (Phase == WavePhase.Preparing)
            {
                _preparationRemaining -= deltaTime;
                if (_preparationRemaining <= 0f)
                {
                    _preparationRemaining = 0f;
                    Phase = WavePhase.Spawning;
                }
                return;
            }

            if (_warningActive)
            {
                _warningRemaining -= deltaTime;
                if (_warningObject)
                {
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 12f) * 0.10f;
                    _warningObject.transform.localScale = new Vector3(1.8f * pulse, 0.10f, 1.8f * pulse);
                }
                if (_warningRemaining <= 0f)
                {
                    _warningActive = false;
                    DestroyWarning();
                    EnemyController spawned = _arena.SpawnEnemy(_pendingKind, _pendingPosition);
                    _arena.NotifyWaveEnemySpawned(spawned);
                    _spawnedThisWave++;
                    _queueIndex++;
                }
            }

            int alive = _arena.AliveEnemyCount;
            if (!_warningActive && _queueIndex < _queue.Count && alive < (int)GameRules.MaximumEnemiesOnField &&
                TryChooseSpawnPosition(out Vector3 spawnPosition))
            {
                _pendingKind = _queue[_queueIndex];
                _pendingPosition = spawnPosition;
                _warningActive = true;
                _warningRemaining = wave.WarningSeconds;
                CreateWarning(_pendingPosition);
                if (_waveIndex == 0 && !_tutorialEnemyHintShown && _arena.CurrentStage != null &&
                    _arena.CurrentStage.Index == 1)
                {
                    _tutorialEnemyHintShown = true;
                    _arena.ShowToast("橙色眼罩为敌人 · 走过武器自动装备", 3.2f);
                }
            }

            if (_queueIndex >= _queue.Count && !_warningActive && alive == 0)
            {
                _arena.OnWaveCleared(_waveIndex + 1);
                if (_endlessWaveFactory != null)
                {
                    Phase = WavePhase.AwaitingUpgrade;
                    _arena.BeginEndlessUpgradeSelection(_waveIndex + 1);
                }
                else if (_waves != null && _waveIndex + 1 < _waves.Length)
                    BeginNextWave();
                else
                {
                    Phase = WavePhase.Finished;
                    _arena.OnAllWavesCleared();
                }
            }
            else if (_queueIndex > 0 || alive > 0)
            {
                Phase = WavePhase.Fighting;
            }
        }

        public void ContinueAfterUpgrade()
        {
            if (Phase != WavePhase.AwaitingUpgrade)
                return;
            BeginNextWave();
        }

        private bool TryChooseSpawnPosition(out Vector3 chosen)
        {
            PlayerController player = _arena.Player;
            Vector3 best = default;
            float bestScore = float.NegativeInfinity;
            Vector3 fallback = default;
            float fallbackPenalty = float.PositiveInfinity;
            for (int i = 0; i < _layout.EnemySpawns.Count; i++)
            {
                Vector3 candidate = _layout.EnemySpawns[i];
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                    continue;
                Vector3 sampled = hit.position;
                if (!IsFarEnoughFromPlayers(sampled))
                    continue;
                float frontPenalty = ComputeFrontPenalty(sampled, player);
                Vector3 reference = player ? player.transform.position : Vector3.zero;
                float distance = Vector3.Distance(
                    new Vector3(sampled.x, 0f, sampled.z),
                    new Vector3(reference.x, 0f, reference.z));
                float score = -Mathf.Abs(distance - 24f) - frontPenalty;
                if (IsInFrontArc(sampled, player))
                {
                    if (frontPenalty < fallbackPenalty)
                    {
                        fallbackPenalty = frontPenalty;
                        fallback = sampled;
                    }
                    continue;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = sampled;
                }
            }
            if (float.IsNegativeInfinity(bestScore) && !float.IsPositiveInfinity(fallbackPenalty))
            {
                chosen = fallback;
                return true;
            }
            if (float.IsNegativeInfinity(bestScore))
            {
                chosen = default;
                return false;
            }
            chosen = best;
            return true;
        }

        private static bool IsInFrontArc(Vector3 candidate, PlayerController fallback)
        {
            bool checkedPlayer = false;
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
            {
                PlayerController participant = RuntimeRegistry.Players[i];
                if (!participant || !participant.IsAlive)
                    continue;
                checkedPlayer = true;
                Vector3 delta = candidate - participant.transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude > 0.01f
                    && Vector3.Angle(participant.transform.forward, delta) < 45f)
                    return true;
            }
            if (!checkedPlayer && fallback)
            {
                Vector3 delta = candidate - fallback.transform.position;
                delta.y = 0f;
                return delta.sqrMagnitude > 0.01f
                    && Vector3.Angle(fallback.transform.forward, delta) < 45f;
            }
            return false;
        }

        private bool IsFarEnoughFromPlayers(Vector3 candidate)
        {
            int checkedPlayers = 0;
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
            {
                PlayerController participant = RuntimeRegistry.Players[i];
                if (!participant || !participant.IsAlive)
                    continue;
                checkedPlayers++;
                float dx = candidate.x - participant.transform.position.x;
                float dz = candidate.z - participant.transform.position.z;
                if (dx * dx + dz * dz < GameRules.MinimumSpawnDistance * GameRules.MinimumSpawnDistance)
                    return false;
            }
            if (checkedPlayers == 0 && _arena.Player)
            {
                float dx = candidate.x - _arena.Player.transform.position.x;
                float dz = candidate.z - _arena.Player.transform.position.z;
                if (dx * dx + dz * dz < GameRules.MinimumSpawnDistance * GameRules.MinimumSpawnDistance)
                    return false;
            }
            return true;
        }

        private static float ComputeFrontPenalty(Vector3 candidate, PlayerController fallback)
        {
            float penalty = 0f;
            int counted = 0;
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
            {
                PlayerController participant = RuntimeRegistry.Players[i];
                if (!participant || !participant.IsAlive)
                    continue;
                Vector3 delta = candidate - participant.transform.position;
                delta.y = 0f;
                float angle = Vector3.Angle(participant.transform.forward, delta);
                penalty = Mathf.Max(penalty, Mathf.Max(0f, 1f - angle / 75f) * 14f);
                counted++;
            }
            if (counted == 0 && fallback)
            {
                Vector3 delta = candidate - fallback.transform.position;
                delta.y = 0f;
                float angle = Vector3.Angle(fallback.transform.forward, delta);
                penalty = Mathf.Max(0f, 1f - angle / 75f) * 14f;
            }
            return penalty;
        }

        private void CreateWarning(Vector3 position)
        {
            GameObject root = new GameObject("敌人出生预警");
            root.transform.SetParent(_arena.DynamicRoot, false);
            root.transform.position = new Vector3(position.x, 0.08f, position.z);
            GameObject cylinder = WorldFactory.CreatePrimitive(PrimitiveType.Cylinder, "预警光圈", root.transform,
                Vector3.zero, new Vector3(1.8f, 0.10f, 1.8f), new Color(1f, 0.16f, 0.08f), Layers.TriggerZone, false);
            Object.Destroy(cylinder.GetComponent<Collider>());
            GameObject tower = WorldFactory.Cube("预警光柱", root.transform, new Vector3(0f, 1.2f, 0f),
                new Vector3(0.18f, 2.4f, 0.18f), new Color(1f, 0.24f, 0.08f), Layers.TriggerZone, false);
            Object.Destroy(tower.GetComponent<Collider>());
            _warningObject = root;
        }

        private void DestroyWarning()
        {
            if (_warningObject)
                Object.Destroy(_warningObject);
            _warningObject = null;
        }

        public void Stop()
        {
            Phase = WavePhase.Finished;
            _currentWave = null;
            _warningActive = false;
            _queue.Clear();
            DestroyWarning();
            _clientWarningShown = false;
        }

        /// <summary>无尽换区时替换场地引用；换区发生在波间，此处同步清掉未落地的刷怪预警。</summary>
        public void UpdateLayout(ArenaLayout layout)
        {
            if (layout == null)
                return;
            _layout = layout;
            _warningActive = false;
            _warningRemaining = 0f;
            DestroyWarning();
        }
    }
}
