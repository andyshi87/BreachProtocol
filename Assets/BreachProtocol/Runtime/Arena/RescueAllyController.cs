using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public enum RescueAllyCommand
    {
        Follow = 0,
        Hold = 1,
        Return = 2
    }

    /// <summary>呼叫来的临时支援干员：跟随玩家、优先处理靠近玩家的可见敌人，并在持续时间结束后撤离。</summary>
    public sealed class RescueAllyController : MonoBehaviour
    {
        public const float ShotDamage = 22f;
        public const float FireInterval = 0.26f;
        public const float AttackRange = 28f;
        private const float TargetRefreshInterval = 0.3f;
        private const float FollowDistance = 2.4f;
        private const float HoldMinRange = 5.5f;
        private const float HoldMaxRange = 13f;
        private const float DestinationRefreshInterval = 0.25f;
        private const float DestinationChangeThreshold = 0.55f;
        private const float StuckSampleInterval = 0.45f;
        private const float StuckMoveThreshold = 0.14f;
        private const float StuckRepathTime = 0.9f;
        private const float EmergencyRelocationTime = 2.25f;

        private ArenaController _arena;
        private PlayerController _owner;
        private NavMeshAgent _agent;
        private EnemyController _target;
        private Transform _marker;
        private Transform _muzzle;
        private Animation[] _animations = new Animation[0];
        private Color _accent;
        private bool _active;
        private bool _targetVisible;
        private float _remaining;
        private float _fireRemaining;
        private float _firePoseRemaining;
        private float _targetRefreshRemaining;
        private float _destinationRefreshRemaining;
        private float _stuckSampleRemaining;
        private float _stuckDuration;
        private float _relocationCooldownRemaining;
        private int _recoveryAttempts;
        private bool _hasNavigationGoal;
        private bool _hasReachableDestination;
        private bool _shouldMove;
        private bool _navigationFailed;
        private Vector3 _requestedDestination;
        private Vector3 _appliedDestination;
        private Vector3 _stuckSamplePosition;
        private NavMeshPath _navigationPath;
        private string _activeClip = string.Empty;
        private RescueAllyCommand _command = RescueAllyCommand.Follow;
        private Vector3 _holdPosition;
        private string _noFireReason = "等待接敌";

        public bool IsActive => _active;
        public float Remaining => Mathf.Max(0f, _remaining);
        public float Duration { get; private set; }
        public int ShotsFired { get; private set; }
        public int Kills { get; private set; }
        public float DamageDealt { get; private set; }
        public EnemyController Target => _target;
        public bool TargetVisible => _targetVisible;
        public bool IsNavigating => _shouldMove && _hasReachableDestination;
        public bool HasReachableDestination => _hasReachableDestination;
        public Vector3 NavigationDestination => _appliedDestination;
        public int NavigationRecoveries { get; private set; }
        public int EmergencyRelocations { get; private set; }
        public RescueAllyCommand Command => _command;
        public Vector3 HoldPosition => _holdPosition;
        public string NoFireReason => _noFireReason;
        public string StatusText
        {
            get
            {
                string command = _command == RescueAllyCommand.Hold ? "驻守" :
                    _command == RescueAllyCommand.Return ? "撤回" : "跟随";
                string target = _target && _target.Spec != null ? "目标 " + _target.Spec.DisplayName : "无目标";
                if (_navigationFailed || _stuckDuration > 0.5f)
                    return command + " · 导航受阻，正在恢复 · " + target;
                if (_command == RescueAllyCommand.Return)
                    return command + " · 返回玩家身边";
                return command + " · " + target + " · " + _noFireReason;
            }
        }

        public static RescueAllyController Spawn(ArenaController arena, PlayerController owner, Vector3 position,
            float duration)
        {
            if (!arena || !arena.DynamicRoot || !owner || duration <= 0f)
                return null;
            GameObject root = new GameObject("救援队友");
            root.transform.SetParent(arena.DynamicRoot, false);
            root.transform.position = position;
            RescueAllyController ally = root.AddComponent<RescueAllyController>();
            ally.Initialize(arena, owner, duration);
            return ally;
        }

        private void Initialize(ArenaController arena, PlayerController owner, float duration)
        {
            _arena = arena;
            _owner = owner;
            Duration = duration;
            _remaining = duration;
            _active = true;
            _command = RescueAllyCommand.Follow;
            _holdPosition = transform.position;
            _accent = arena.Game && arena.Game.Config
                ? arena.Game.Config.GetAccentColor(Mathf.Clamp(owner.HeroIndex, 0, 3))
                : new Color(0.30f, 0.86f, 1f);
            BuildVisual();
            BuildAgent();
            _arena.ShowToast("救援队友已到场，自动迎击附近敌人 " + Mathf.RoundToInt(duration) + " 秒", 3.2f);
            VisualEffects.SpawnRing(_arena.DynamicRoot, transform.position + Vector3.up * 0.06f, 2.6f, _accent,
                0.55f, 0.18f, 0.2f);
            VisualEffects.SpawnFlash(_arena.DynamicRoot, transform.position + Vector3.up * 1.2f, _accent, 0.7f, 0.24f);
            if (_arena.Game && _arena.Game.Audio)
                _arena.Game.Audio.PlayAt(Sfx.Ability, transform.position + Vector3.up * 1.1f, 0.9f, 1.16f);
        }

        public void SetCommand(RescueAllyCommand command)
        {
            if (!_active)
                return;
            _command = command;
            if (command == RescueAllyCommand.Hold)
            {
                _holdPosition = transform.position;
                _target = null;
                _targetVisible = false;
                StopNavigation();
                if (_arena)
                    _arena.ShowToast("救援队友：驻守当前位置", 2.2f);
            }
            else if (command == RescueAllyCommand.Return)
            {
                _target = null;
                _targetVisible = false;
                _destinationRefreshRemaining = 0f;
                if (_arena)
                    _arena.ShowToast("救援队友：撤回玩家身边", 2.2f);
            }
            else if (_arena)
            {
                _destinationRefreshRemaining = 0f;
                _arena.ShowToast("救援队友：恢复跟随", 2.2f);
            }
        }

        private void BuildVisual()
        {
            ModelTheme theme = ModelTheme.PlayerWeapon();
            theme.Accent = _accent;
            theme.Lamp = new Color(0.28f, 0.9f, 1f);
            GameObject model = ModelLibrary.Spawn("Models/mw67_enemy_assault", transform, "救援队友 MW67 干员",
                Vector3.zero, Quaternion.identity, Vector3.one * 0.95f, Layers.TriggerZone, theme, false);
            if (!model)
                RemoteAvatar.Build(transform, _owner.HeroIndex, _accent);
            else
                _animations = model.GetComponentsInChildren<Animation>(true);

            for (int i = 0; i < _animations.Length; i++)
            {
                Animation animation = _animations[i];
                if (!animation)
                    continue;
                foreach (AnimationState state in animation)
                    state.wrapMode = WrapMode.Loop;
            }

            GameObject markerObject = new GameObject("救援队友识别标记");
            markerObject.layer = Layers.TriggerZone;
            _marker = markerObject.transform;
            _marker.SetParent(transform, false);
            _marker.localPosition = new Vector3(0f, 2.28f, 0f);
            Material glow = WorldFactory.Glow(new Color(_accent.r, _accent.g, _accent.b, 1f), 2.15f);
            WorldFactory.VisualCube("救援定位灯", _marker, Vector3.zero, new Vector3(0.10f, 0.28f, 0.10f), glow);
            WorldFactory.VisualCube("救援横标", _marker, new Vector3(0f, 0.08f, 0f),
                new Vector3(0.38f, 0.055f, 0.055f), glow);

            GameObject muzzleObject = new GameObject("救援队友枪口");
            muzzleObject.layer = Layers.TriggerZone;
            _muzzle = muzzleObject.transform;
            _muzzle.SetParent(transform, false);
            _muzzle.localPosition = new Vector3(0.25f, 1.24f, 0.60f);
        }

        private void BuildAgent()
        {
            _navigationPath = new NavMeshPath();
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = 0.38f;
            _agent.height = 1.8f;
            _agent.speed = 5.3f;
            _agent.acceleration = 24f;
            _agent.angularSpeed = 540f;
            _agent.stoppingDistance = 0.65f;
            _agent.autoBraking = true;
            _agent.updateRotation = false;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            _agent.avoidancePriority = 28;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 1.4f, NavMesh.AllAreas))
                _agent.Warp(hit.position);
            _stuckSamplePosition = transform.position;
            _stuckSampleRemaining = StuckSampleInterval;
            _destinationRefreshRemaining = 0f;
        }

        private void Update()
        {
            if (_active && Time.deltaTime > 0f)
                Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (!_active || deltaTime <= 0f)
                return;
            if (!_arena || !_owner)
            {
                Expire(false);
                return;
            }

            _remaining -= deltaTime;
            _fireRemaining -= deltaTime;
            _firePoseRemaining = Mathf.Max(0f, _firePoseRemaining - deltaTime);
            _targetRefreshRemaining -= deltaTime;
            _destinationRefreshRemaining = Mathf.Max(0f, _destinationRefreshRemaining - deltaTime);
            _stuckSampleRemaining = Mathf.Max(0f, _stuckSampleRemaining - deltaTime);
            _relocationCooldownRemaining = Mathf.Max(0f, _relocationCooldownRemaining - deltaTime);
            if (_remaining <= 0f)
            {
                Expire(true);
                return;
            }
            if (_command == RescueAllyCommand.Return &&
                PlanarDistance(transform.position, _owner.transform.position) <= FollowDistance + 1.1f)
            {
                _command = RescueAllyCommand.Follow;
                if (_arena)
                    _arena.ShowToast("救援队友已归队，恢复跟随", 1.8f);
            }
            if (_targetRefreshRemaining <= 0f)
            {
                _targetRefreshRemaining = TargetRefreshInterval;
                if (_command == RescueAllyCommand.Return)
                {
                    _target = null;
                    _targetVisible = false;
                }
                else
                    AcquireTarget();
            }
            if (_target && (!_target.IsAlive || !_target.gameObject.activeInHierarchy))
                _target = null;
            _targetVisible = _target && HasLineOfSight(_target);
            UpdateMovement(deltaTime);
            UpdateCombat();
            UpdateVisual(deltaTime);
        }

        private void AcquireTarget()
        {
            EnemyController best = null;
            float bestScore = float.MaxValue;
            Vector3 playerPosition = _owner.transform.position;
            Vector3 myPosition = transform.position;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive || enemy.IsRemoteView)
                    continue;
                float playerDistance = PlanarDistance(playerPosition, enemy.transform.position);
                float allyDistance = PlanarDistance(myPosition, enemy.transform.position);
                if (playerDistance > 32f && allyDistance > 25f)
                    continue;
                if (_command == RescueAllyCommand.Hold &&
                    PlanarDistance(_holdPosition, enemy.transform.position) > AttackRange)
                    continue;
                if (!HasLineOfSight(enemy))
                    continue;
                float engagementDistance = Vector3.Distance(EyePosition(), enemy.TargetPoint);
                if (engagementDistance > AttackRange + 2f &&
                    !TryResolveReachableDestination(enemy.transform.position,
                        enemy.transform.position.y, out _))
                    continue;
                float score = playerDistance * 0.72f + allyDistance * 0.28f;
                if (enemy.Spec != null)
                {
                    if (enemy.Spec.IsElite)
                        score -= 1.2f;
                    if (enemy.Spec.IsBoss)
                        score -= 2f;
                }
                if (score >= bestScore)
                    continue;
                bestScore = score;
                best = enemy;
            }
            _target = best;
        }

        private bool HasLineOfSight(EnemyController enemy)
        {
            if (!enemy || !enemy.IsAlive)
                return false;
            Vector3 origin = EyePosition();
            Vector3 delta = enemy.TargetPoint - origin;
            float distance = delta.magnitude;
            if (distance <= 0.15f)
                return true;
            if (!CombatQueries.RaycastForTeam(Team.PlayerTeam, new Ray(origin, delta / distance), distance + 0.4f,
                    out RaycastHit hit))
                return false;
            HitZone zone = hit.collider.GetComponent<HitZone>();
            EnemyController hitEnemy = zone ? zone.Owner : hit.collider.GetComponentInParent<EnemyController>();
            return hitEnemy == enemy;
        }

        private void UpdateMovement(float deltaTime)
        {
            Vector3 lookDirection = Vector3.zero;
            if (!_agent || !_agent.enabled)
                return;
            if (!_agent.isOnNavMesh && !TryRestoreAgentOnNavMesh())
            {
                StopNavigation();
                UpdateStuckRecovery();
                return;
            }

            if (_command == RescueAllyCommand.Hold)
            {
                UpdateHoldMovement(deltaTime);
                return;
            }
            if (_command == RescueAllyCommand.Return)
            {
                UpdateReturnMovement(deltaTime);
                return;
            }

            bool followOwner = true;
            if (_target && _target.IsAlive && _targetVisible)
            {
                followOwner = false;
                float distance = PlanarDistance(transform.position, _target.transform.position);
                Vector3 targetDirection = _target.TargetPoint - transform.position;
                if (distance > HoldMaxRange)
                {
                    if (RequestNavigation(_target.transform.position, _target.transform.position.y, false))
                    {
                        lookDirection = targetDirection;
                    }
                    else
                    {
                        if (Vector3.Distance(EyePosition(), _target.TargetPoint) <= AttackRange)
                        {
                            lookDirection = targetDirection;
                        }
                        else
                        {
                            _target = null;
                            _targetVisible = false;
                            followOwner = true;
                        }
                    }
                }
                else if (distance < HoldMinRange)
                {
                    Vector3 away = transform.position - _target.transform.position;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.05f)
                        away = -_owner.transform.forward;
                    away.Normalize();
                    RequestNavigation(transform.position + away * 4.5f, transform.position.y, false);
                    lookDirection = targetDirection;
                }
                else
                {
                    StopNavigation();
                    lookDirection = targetDirection;
                }
            }

            if (followOwner)
            {
                Vector3 forward = Vector3.ProjectOnPlane(_owner.AimRotation * Vector3.forward, Vector3.up);
                if (forward.sqrMagnitude < 0.01f)
                    forward = _owner.transform.forward;
                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                Vector3 followPoint = _owner.transform.position - forward * FollowDistance + right * 1.55f;
                if (RequestNavigation(followPoint, _owner.transform.position.y, true))
                    lookDirection = _agent.desiredVelocity;
                else
                    lookDirection = _owner.AimRotation * Vector3.forward;
            }

            UpdateStuckRecovery();
            if (lookDirection.sqrMagnitude < 0.02f && _target)
                lookDirection = _target.TargetPoint - transform.position;
            lookDirection.y = 0f;
            if (lookDirection.sqrMagnitude > 0.02f)
            {
                Quaternion desired = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, 540f * deltaTime);
            }
        }

        private void UpdateHoldMovement(float deltaTime)
        {
            Vector3 lookDirection = _target && _targetVisible
                ? _target.TargetPoint - transform.position
                : transform.forward;
            if (PlanarDistance(transform.position, _holdPosition) > 1.15f)
                RequestNavigation(_holdPosition, _holdPosition.y, false);
            else
                StopNavigation();
            UpdateStuckRecovery();
            RotateToward(lookDirection, deltaTime);
        }

        private void UpdateReturnMovement(float deltaTime)
        {
            Vector3 ownerPosition = _owner.transform.position;
            Vector3 lookDirection = ownerPosition - transform.position;
            if (PlanarDistance(transform.position, ownerPosition) > FollowDistance)
                RequestNavigation(ownerPosition, ownerPosition.y, true);
            else
                StopNavigation();
            UpdateStuckRecovery();
            RotateToward(lookDirection, deltaTime);
        }

        private void RotateToward(Vector3 direction, float deltaTime)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.02f)
                return;
            Quaternion desired = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, 540f * deltaTime);
        }

        private bool RequestNavigation(Vector3 requested, float anchorY, bool allowOwnerFallback)
        {
            requested = ClampPlayable(requested);
            bool destinationChanged =
                (_requestedDestination - requested).sqrMagnitude >
                DestinationChangeThreshold * DestinationChangeThreshold;
            if (_destinationRefreshRemaining > 0f && !destinationChanged)
                return _hasReachableDestination;

            _requestedDestination = requested;
            _destinationRefreshRemaining = DestinationRefreshInterval;
            Vector3 resolved;
            bool found = TryResolveReachableDestination(requested, anchorY, out resolved);
            if (!found && allowOwnerFallback)
                found = TryResolveReachableDestination(_owner.transform.position, anchorY, out resolved);
            if (!found)
            {
                StopNavigation(true);
                return false;
            }

            _appliedDestination = resolved;
            _hasNavigationGoal = true;
            _hasReachableDestination = true;
            _shouldMove = true;
            _navigationFailed = false;
            _agent.isStopped = false;
            if (!_agent.SetDestination(resolved))
            {
                StopNavigation(true);
                return false;
            }
            if (_stuckDuration <= 0f)
                _stuckSamplePosition = transform.position;
            return true;
        }

        private bool TryResolveReachableDestination(Vector3 requested, float anchorY, out Vector3 resolved)
        {
            resolved = requested;
            if (!_agent || !_agent.enabled || !_agent.isOnNavMesh)
                return false;
            requested = ClampPlayable(requested);
            for (int ring = 0; ring < 4; ring++)
            {
                float radius = ring == 0 ? 0f : ring * 0.85f;
                int count = ring == 0 ? 1 : 8;
                for (int i = 0; i < count; i++)
                {
                    float angle = i * Mathf.PI * 2f / count;
                    Vector3 probe = requested +
                                    new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    float sampleRadius = ring == 0 ? 1.6f : 0.9f;
                    if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, sampleRadius, NavMesh.AllAreas))
                        continue;
                    if (Mathf.Abs(hit.position.y - anchorY) > 1.35f)
                        continue;
                    if (!HasCompletePath(hit.position))
                        continue;
                    resolved = hit.position;
                    return true;
                }
            }
            return false;
        }

        private bool HasCompletePath(Vector3 destination)
        {
            if (!_agent || !_agent.enabled || !_agent.isOnNavMesh)
                return false;
            return NavMesh.CalculatePath(_agent.nextPosition, destination, NavMesh.AllAreas, _navigationPath) &&
                   _navigationPath.status == NavMeshPathStatus.PathComplete;
        }

        private void StopNavigation(bool navigationFailed = false)
        {
            if (_agent && _agent.enabled)
            {
                if (!_agent.isStopped)
                    _agent.isStopped = true;
                if (_hasNavigationGoal || _hasReachableDestination || _shouldMove)
                    _agent.ResetPath();
            }
            _hasNavigationGoal = false;
            _hasReachableDestination = false;
            _shouldMove = false;
            _navigationFailed = navigationFailed;
            if (!navigationFailed)
            {
                _stuckDuration = 0f;
                _recoveryAttempts = 0;
            }
        }

        private void UpdateStuckRecovery()
        {
            if (_navigationFailed)
            {
                if (_agent && _agent.enabled && !_agent.isOnNavMesh && TryRestoreAgentOnNavMesh())
                {
                    _navigationFailed = false;
                    _destinationRefreshRemaining = 0f;
                    _stuckDuration = 0f;
                    _recoveryAttempts = 0;
                    return;
                }
                if (_stuckSampleRemaining > 0f)
                    return;
                _stuckSampleRemaining = StuckSampleInterval;
                _stuckDuration += StuckSampleInterval;
                if (_stuckDuration >= EmergencyRelocationTime && EmergencyRelocateNearOwner())
                {
                    _navigationFailed = false;
                    _hasNavigationGoal = false;
                    _hasReachableDestination = false;
                    _shouldMove = false;
                    _destinationRefreshRemaining = 0f;
                    _stuckDuration = 0f;
                    _recoveryAttempts = 0;
                    _stuckSamplePosition = transform.position;
                    _stuckSampleRemaining = StuckSampleInterval;
                }
                return;
            }
            if (!_shouldMove || !_hasReachableDestination || !_agent || !_agent.enabled)
            {
                _stuckDuration = 0f;
                _recoveryAttempts = 0;
                return;
            }
            if (!_agent.isOnNavMesh)
            {
                if (TryRestoreAgentOnNavMesh())
                {
                    _hasNavigationGoal = false;
                    _hasReachableDestination = false;
                    _shouldMove = false;
                    _destinationRefreshRemaining = 0f;
                    _stuckDuration = 0f;
                    _recoveryAttempts = 0;
                }
                return;
            }
            if (_agent.pathPending)
                return;
            if (_agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                if (_destinationRefreshRemaining <= 0f)
                {
                    _hasNavigationGoal = false;
                    _hasReachableDestination = false;
                    _shouldMove = false;
                    _navigationFailed = true;
                    _agent.isStopped = true;
                    _agent.ResetPath();
                }
                return;
            }
            if (_agent.remainingDistance <= _agent.stoppingDistance + 0.35f)
            {
                _stuckDuration = 0f;
                _recoveryAttempts = 0;
                _navigationFailed = false;
                _stuckSamplePosition = transform.position;
                return;
            }
            if (_stuckSampleRemaining > 0f)
                return;

            _stuckSampleRemaining = StuckSampleInterval;
            float moved = Vector3.Distance(transform.position, _stuckSamplePosition);
            _stuckSamplePosition = transform.position;
            if (moved >= StuckMoveThreshold || _agent.velocity.sqrMagnitude > 0.12f)
            {
                _stuckDuration = 0f;
                _recoveryAttempts = 0;
                _navigationFailed = false;
                return;
            }

            _stuckDuration += StuckSampleInterval;
            if (_stuckDuration >= EmergencyRelocationTime)
            {
                if (EmergencyRelocateNearOwner())
                {
                    _hasNavigationGoal = false;
                    _hasReachableDestination = false;
                    _shouldMove = false;
                    _destinationRefreshRemaining = 0f;
                    _stuckDuration = 0f;
                    _recoveryAttempts = 0;
                    _navigationFailed = false;
                    _stuckSamplePosition = transform.position;
                    _stuckSampleRemaining = StuckSampleInterval;
                }
                return;
            }

            float nextRepath = StuckRepathTime * (_recoveryAttempts + 1);
            if (_stuckDuration >= nextRepath && _recoveryAttempts < 2)
            {
                _recoveryAttempts++;
                NavigationRecoveries++;
                _agent.ResetPath();
                _hasNavigationGoal = false;
                _hasReachableDestination = false;
                _shouldMove = false;
                _destinationRefreshRemaining = 0f;
                _stuckSampleRemaining = 0f;
            }
        }

        private bool TryRestoreAgentOnNavMesh()
        {
            if (!_agent || !_agent.enabled)
                return false;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2.2f, NavMesh.AllAreas) &&
                Mathf.Abs(hit.position.y - transform.position.y) < 1.5f &&
                _agent.Warp(hit.position))
            {
                _stuckSamplePosition = transform.position;
                _stuckSampleRemaining = StuckSampleInterval;
                return true;
            }
            EmergencyRelocateNearOwner();
            return _agent.isOnNavMesh;
        }

        private bool EmergencyRelocateNearOwner()
        {
            if (_relocationCooldownRemaining > 0f || !_agent || !_agent.enabled || !_owner)
                return false;
            _relocationCooldownRemaining = 0.8f;
            if (!TryFindSafeNavPointNearOwner(out Vector3 position))
                return false;
            if (!_agent.Warp(position))
                return false;
            _agent.ResetPath();
            _agent.isStopped = false;
            EmergencyRelocations++;
            if (_arena && _arena.DynamicRoot)
                VisualEffects.SpawnRing(_arena.DynamicRoot, position + Vector3.up * 0.06f, 1.8f, _accent,
                    0.35f, 0.12f, 0.18f);
            return true;
        }

        private bool TryFindSafeNavPointNearOwner(out Vector3 position)
        {
            position = Vector3.zero;
            if (!_owner)
                return false;
            Vector3 origin = _owner.transform.position;
            position = origin;
            Vector3 forward = Vector3.ProjectOnPlane(_owner.AimRotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f)
                forward = _owner.transform.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3[] candidates =
            {
                origin - forward * 2.2f + right * 1.2f,
                origin - forward * 2.2f - right * 1.2f,
                origin - forward * 2.4f,
                origin + right * 2.1f,
                origin - right * 2.1f,
                origin + forward * 2.0f,
                origin
            };
            int mask = Layers.GroundMask | (1 << Layers.EnergyWall);
            for (int i = 0; i < candidates.Length; i++)
            {
                Vector3 candidate = ClampPlayable(candidates[i]);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.1f, NavMesh.AllAreas))
                    continue;
                if (Mathf.Abs(hit.position.y - origin.y) > 1.35f)
                    continue;
                if (Physics.CheckCapsule(hit.position + Vector3.up * 0.45f,
                        hit.position + Vector3.up * 1.55f, 0.34f, mask, QueryTriggerInteraction.Ignore))
                    continue;
                position = hit.position;
                return true;
            }
            return false;
        }

        private void UpdateCombat()
        {
            if (_target == null || !_target.IsAlive)
            {
                _noFireReason = "无可视目标";
                return;
            }
            if (!_targetVisible)
            {
                _noFireReason = "目标被掩体遮挡";
                return;
            }
            if (_fireRemaining > 0f)
            {
                _noFireReason = "射击间隔";
                return;
            }
            if (_command == RescueAllyCommand.Return)
            {
                _noFireReason = "正在撤回，暂停射击";
                return;
            }
            Vector3 origin = _muzzle ? _muzzle.position : EyePosition();
            float distance = Vector3.Distance(origin, _target.TargetPoint);
            if (distance > AttackRange)
            {
                _noFireReason = "目标超出射程";
                return;
            }
            _noFireReason = "开火中";
            _fireRemaining = FireInterval;
            _firePoseRemaining = 0.32f;
            FireAt(_target, origin);
        }

        private void FireAt(EnemyController enemy, Vector3 origin)
        {
            Vector3 delta = enemy.TargetPoint - origin;
            float distance = delta.magnitude;
            if (distance < 0.1f)
                return;
            Vector3 direction = delta / distance;
            ShotsFired++;
            Vector3 end = origin + direction * AttackRange;
            if (CombatQueries.RaycastForTeam(Team.PlayerTeam, new Ray(origin, direction), AttackRange,
                    out RaycastHit hit))
            {
                end = hit.point;
                HitZone zone = hit.collider.GetComponent<HitZone>();
                EnemyController hitEnemy = zone ? zone.Owner : hit.collider.GetComponentInParent<EnemyController>();
                if (hitEnemy && hitEnemy.IsAlive)
                {
                    bool wasAlive = hitEnemy.IsAlive;
                    DamageInfo info = new DamageInfo
                    {
                        SourceTeam = Team.PlayerTeam,
                        PlayerSource = _owner,
                        Amount = ShotDamage,
                        Point = hit.point,
                        Direction = direction,
                        HitZone = zone ? zone.Zone : HitZoneType.Torso,
                        SourceName = "救援队友支援射击",
                        FromAbility = true
                    };
                    float applied = DamageSystem.Apply(hitEnemy, in info);
                    DamageDealt += applied;
                    if (wasAlive && !hitEnemy.IsAlive)
                        Kills++;
                    VisualEffects.SpawnFlash(_arena.DynamicRoot, hit.point, _accent, 0.18f, 0.1f);
                }
                else if (hit.collider.gameObject.layer == Layers.World)
                {
                    VisualEffects.SpawnImpact(_arena.DynamicRoot, hit.point, hit.normal, _accent);
                }
            }
            VisualEffects.SpawnTracer(_arena.DynamicRoot, origin, end, _accent, 0.036f, 0.09f);
            VisualEffects.SpawnFlash(_arena.DynamicRoot, origin, _accent, 0.13f, 0.07f);
            if (_arena.Game && _arena.Game.Audio)
                _arena.Game.Audio.PlayAt(Sfx.RifleShot, origin, 0.34f, 1.18f);
        }

        private void UpdateVisual(float deltaTime)
        {
            if (_marker)
            {
                Vector3 local = _marker.localPosition;
                local.y = 2.28f + Mathf.Sin(Time.time * 4.2f) * 0.055f;
                _marker.localPosition = local;
                _marker.Rotate(0f, 90f * deltaTime, 0f, Space.World);
            }
            bool moving = _agent && _agent.enabled && _agent.isOnNavMesh &&
                          _agent.velocity.sqrMagnitude > 0.25f;
            PlayClip(_firePoseRemaining > 0f ? "Fire" : moving ? "Run" : "Idle");
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _animations.Length; i++)
            {
                Animation animation = _animations[i];
                if (animation)
                    EnemyController.ApplyLeftHandGripIk(animation.transform);
            }
        }

        private void PlayClip(string requested)
        {
            if (_activeClip == requested || _animations.Length == 0)
                return;
            bool played = false;
            for (int i = 0; i < _animations.Length; i++)
            {
                Animation animation = _animations[i];
                if (!animation)
                    continue;
                AnimationState state = FindState(animation, requested);
                if (!state)
                    continue;
                animation.CrossFade(state.name, 0.14f);
                played = true;
            }
            if (played)
                _activeClip = requested;
        }

        private static AnimationState FindState(Animation animation, string requested)
        {
            foreach (AnimationState state in animation)
                if (state.name.Equals(requested, System.StringComparison.OrdinalIgnoreCase))
                    return state;
            foreach (AnimationState state in animation)
                if (state.name.IndexOf(requested, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return state;
            return null;
        }

        private void Expire(bool announce)
        {
            if (!_active)
                return;
            _active = false;
            if (_arena && _arena.DynamicRoot)
            {
                VisualEffects.SpawnRing(_arena.DynamicRoot, transform.position + Vector3.up * 0.06f, 2.2f,
                    _accent, 0.42f, 0.14f, 0.25f);
                if (announce && _arena.Game && _arena.Game.Audio)
                    _arena.Game.Audio.PlayAt(Sfx.Ability, transform.position + Vector3.up, 0.7f, 0.84f);
            }
            if (announce && _arena)
                _arena.ShowToast("救援队友任务结束，已撤离", 2.6f);
            Destroy(gameObject);
        }

        private Vector3 EyePosition()
        {
            return transform.position + Vector3.up * 1.38f;
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private static Vector3 ClampPlayable(Vector3 position)
        {
            position.x = Mathf.Clamp(position.x, -GameRules.PlayableHalfExtentX, GameRules.PlayableHalfExtentX);
            position.z = Mathf.Clamp(position.z, -GameRules.PlayableHalfExtentZ, GameRules.PlayableHalfExtentZ);
            return position;
        }
    }
}
