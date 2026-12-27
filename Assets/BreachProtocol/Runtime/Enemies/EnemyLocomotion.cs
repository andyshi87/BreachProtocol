using System;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public sealed class EnemyLocomotion : MonoBehaviour
    {
        private const float GuardRadius = 0.30f;
        private const float GuardBottomCenter = 1.28f;
        private const float GuardTopCenter = 1.50f;
        private const float GuardSkin = 0.04f;
        private const int GuardMask = (1 << Layers.World) | (1 << Layers.EnergyWall);

        private NavMeshAgent _agent;
        private EnemySpec _spec;
        private float _repathTimer;
        private Vector3 _lastDestination;
        private bool _hasDestination;
        private float _stuckTime;
        private float _stuckSampleTimer;
        private Vector3 _stuckSamplePosition;
        private NavMeshPath _path;
        private float _isolatedTimer;
        private Vector3 _lastSafePosition;
        private bool _hasSafePosition;

        public event Action Stuck;
        public bool HasArrived => _agent && _agent.enabled && _agent.isOnNavMesh && !_agent.pathPending &&
                                  _agent.remainingDistance <= Mathf.Max(_agent.stoppingDistance + 0.25f, 0.45f);
        public bool IsOnNavMesh => _agent && _agent.enabled && _agent.isOnNavMesh;
        public bool LastPathComplete { get; private set; } = true;
        public Vector3 CurrentDestination => _agent && _agent.enabled && _hasDestination
            ? _lastDestination
            : transform.position;

        public void Initialize(EnemySpec spec, Vector3 requestedSpawn)
        {
            _spec = spec;
            Vector3 spawn = ResolveClearGroundSpawn(requestedSpawn);
            transform.position = spawn;
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _path = new NavMeshPath();
            _agent.radius = 0.42f;
            _agent.height = 1.9f;
            _agent.speed = spec.MoveSpeed;
            _agent.acceleration = 18f;
            _agent.angularSpeed = 420f;
            _agent.stoppingDistance = 0.55f;
            _agent.autoBraking = true;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            _agent.avoidancePriority = 40 + GetInstanceID() % 30;
            _agent.enabled = true;
            if (_agent.isOnNavMesh)
                _agent.Warp(spawn);
            _lastSafePosition = transform.position;
            _hasSafePosition = true;
            _stuckSamplePosition = transform.position;
            _repathTimer = UnityEngine.Random.Range(0.2f, 0.35f);
            _stuckSampleTimer = 1f;
        }

        /// <summary>找一个真正在地面层且周围净空的落点，避免被掩体顶部的孤立导航网格吸上去。</summary>
        private static Vector3 ResolveClearGroundSpawn(Vector3 requested)
        {
            Vector3[] rings =
            {
                Vector3.zero,
                Vector3.right * 1.6f, Vector3.left * 1.6f, Vector3.forward * 1.6f, Vector3.back * 1.6f,
                new Vector3(1.6f, 0f, 1.6f), new Vector3(-1.6f, 0f, 1.6f),
                new Vector3(1.6f, 0f, -1.6f), new Vector3(-1.6f, 0f, -1.6f),
                Vector3.right * 3.2f, Vector3.left * 3.2f, Vector3.forward * 3.2f, Vector3.back * 3.2f
            };
            for (int i = 0; i < rings.Length; i++)
            {
                Vector3 probe = new Vector3(requested.x, 0.35f, requested.z) + rings[i];
                if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, 0.75f, NavMesh.AllAreas))
                    continue;
                if (hit.position.y > 0.75f)
                    continue;
                Vector3 feet = hit.position + Vector3.up * 0.45f;
                bool blocked = Physics.CheckCapsule(feet, feet + Vector3.up * 1.25f, 0.36f,
                    Layers.GroundMask, QueryTriggerInteraction.Ignore);
                if (!blocked)
                    return hit.position;
            }
            // 兜底也要落在地面层的有效导航点上，不能把请求高度留在半空。
            Vector3 flat = new Vector3(requested.x, 0f, requested.z);
            if (NavMesh.SamplePosition(flat, out NavMeshHit fallbackHit, 8f, NavMesh.AllAreas) &&
                fallbackHit.position.y < 0.75f)
                return fallbackHit.position;
            return new Vector3(requested.x, 0f, requested.z);
        }

        public void Tick(float deltaTime, Vector3 destination, bool hasDestination, float speedMultiplier)
        {
            if (!_agent || !_agent.enabled || !_agent.isOnNavMesh)
                return;
            TickIslandRescue(deltaTime, destination);
            ResolveEnergyWallPenetration();
            _agent.speed = _spec.MoveSpeed * Mathf.Clamp(speedMultiplier, 0.1f, 2f);
            if (!hasDestination)
            {
                _agent.isStopped = true;
                return;
            }
            _agent.isStopped = false;

            _repathTimer -= deltaTime;
            float moved = Vector3.Distance(destination, _lastDestination);
            if (!_hasDestination || _repathTimer <= 0f || moved > 2f)
            {
                if (TrySetCompleteDestination(destination, out Vector3 resolved))
                {
                    _agent.SetDestination(resolved);
                    _lastDestination = resolved;
                    _hasDestination = true;
                    LastPathComplete = true;
                }
                else
                {
                    _hasDestination = false;
                    LastPathComplete = false;
                    Stuck?.Invoke();
                }
                _repathTimer = Mathf.Clamp(0.35f + (GetInstanceID() & 7) * 0.015f, 0.2f, 0.5f);
            }

            _stuckSampleTimer -= deltaTime;
            if (_stuckSampleTimer <= 0f)
            {
                float displacement = Vector3.Distance(transform.position, _stuckSamplePosition);
                if (_agent.remainingDistance > _agent.stoppingDistance + 0.3f && displacement < 0.18f)
                    _stuckTime += 0.5f;
                else
                    _stuckTime = 0f;
                _stuckSamplePosition = transform.position;
                _stuckSampleTimer = 0.5f;
                if (_stuckTime >= 2f)
                {
                    _stuckTime = 0f;
                    _hasDestination = false;
                    _repathTimer = 0f;
                    Stuck?.Invoke();
                }
            }
        }

        private static readonly Collider[] OverlapBuffer = new Collider[16];
        private static readonly RaycastHit[] GuardCastHits = new RaycastHit[24];
        private static readonly Collider[] GuardOverlapBuffer = new Collider[24];

        /// <summary>
        /// NavMeshAgent 的内部位移发生在 Update 与 LateUpdate 之间，普通世界墙又不一定进入烘焙网格。
        /// 这里在每次显示帧结束前核对实际位移，沿身体胶囊扫掠把越过墙面的那一段退回去。
        /// </summary>
        private void LateUpdate()
        {
            if (!_hasSafePosition || !_agent || !_agent.enabled || !_agent.isOnNavMesh)
                return;
            ConstrainWorldPenetration();
        }

        private void ConstrainWorldPenetration()
        {
            Vector3 current = transform.position;
            if (IsBodyBlocked(current))
            {
                Vector3 recovered = FindClearRecovery(current);
                if ((recovered - current).sqrMagnitude > 0.000001f)
                    WarpToSafe(recovered, true);
                return;
            }
            if (IsBodyBlocked(_lastSafePosition))
            {
                _lastSafePosition = current;
                return;
            }

            Vector3 allowed = ResolveMovementSegment(_lastSafePosition, current);
            if ((allowed - current).sqrMagnitude > 0.000001f)
                WarpToSafe(allowed, true);
            else
                _lastSafePosition = current;
        }

        private Vector3 ResolveMovementSegment(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance <= 0.0001f)
                return to;

            Vector3 direction = delta / distance;
            Vector3 bottom = from + Vector3.up * GuardBottomCenter;
            Vector3 top = from + Vector3.up * GuardTopCenter;
            int hitCount = Physics.CapsuleCastNonAlloc(bottom, top, GuardRadius, direction,
                GuardCastHits, distance, GuardMask, QueryTriggerInteraction.Ignore);
            float nearest = distance;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = GuardCastHits[i];
                if (!hit.collider || IsIgnoredGuardHit(hit))
                    continue;
                if (hit.distance < nearest)
                    nearest = hit.distance;
            }

            if (nearest >= distance)
                return IsBodyBlocked(to) ? from : to;

            float safeDistance = Mathf.Max(0f, nearest - GuardSkin);
            Vector3 candidate = from + direction * safeDistance;
            return IsBodyBlocked(candidate) ? from : candidate;
        }

        private static bool IsIgnoredGuardHit(RaycastHit hit)
        {
            // 坡道和台阶顶面法线朝上，属于可行走地面；竖直墙面和低顶棚才拦截。
            if (hit.normal.y > 0.55f)
                return true;
            if (hit.collider.gameObject.layer != Layers.EnergyWall)
                return false;
            EnergyWall wall = hit.collider.GetComponentInParent<EnergyWall>();
            return !wall || !wall.IsAlive;
        }

        private static bool IsBodyBlocked(Vector3 position)
        {
            Vector3 bottom = position + Vector3.up * GuardBottomCenter;
            Vector3 top = position + Vector3.up * GuardTopCenter;
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, GuardRadius, GuardOverlapBuffer,
                GuardMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = GuardOverlapBuffer[i];
                if (!collider)
                    continue;
                if (collider.gameObject.layer == Layers.EnergyWall)
                {
                    EnergyWall wall = collider.GetComponentInParent<EnergyWall>();
                    if (!wall || !wall.IsAlive)
                        continue;
                }
                return true;
            }
            return false;
        }

        private Vector3 FindClearRecovery(Vector3 blockedPosition)
        {
            if (_hasSafePosition && !IsBodyBlocked(_lastSafePosition) &&
                NavMesh.SamplePosition(_lastSafePosition, out NavMeshHit previousHit, 0.45f,
                    NavMesh.AllAreas) && Mathf.Abs(previousHit.position.y - _lastSafePosition.y) < 0.75f)
                return previousHit.position;

            for (float radius = 0.55f; radius <= 3.0f; radius += 0.45f)
            {
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI * 2f / 12f;
                    Vector3 probe = blockedPosition +
                                    new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, 0.45f, NavMesh.AllAreas))
                        continue;
                    if (Mathf.Abs(hit.position.y - blockedPosition.y) > 1.2f)
                        continue;
                    if (IsBodyBlocked(hit.position))
                        continue;
                    return hit.position;
                }
            }
            return blockedPosition;
        }

        private bool WarpToSafe(Vector3 position, bool repath)
        {
            if (!_agent || !_agent.enabled || !_agent.Warp(position))
                return false;
            _lastSafePosition = transform.position;
            _hasSafePosition = true;
            if (repath)
                ForceRepath();
            return true;
        }

        /// <summary>供近战突进调用：先做身体胶囊扫掠和导航网格边缘检查，再交给 NavMeshAgent 落点。</summary>
        public bool TryLunge(Vector3 direction, float distance, out Vector3 finalPosition)
        {
            finalPosition = transform.position;
            if (!_agent || !_agent.enabled || !_agent.isOnNavMesh || distance <= 0.05f)
                return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                return false;
            direction.Normalize();

            Vector3 origin = transform.position;
            Vector3 requested = origin + direction * distance;
            requested.x = Mathf.Clamp(requested.x, -GameRules.PlayableHalfExtentX, GameRules.PlayableHalfExtentX);
            requested.z = Mathf.Clamp(requested.z, -GameRules.PlayableHalfExtentZ, GameRules.PlayableHalfExtentZ);
            Vector3 allowed = ResolveMovementSegment(origin, requested);

            if (NavMesh.Raycast(origin, allowed, out NavMeshHit edgeHit, NavMesh.AllAreas))
                allowed = edgeHit.position - direction * GuardSkin;
            if (!NavMesh.SamplePosition(allowed, out NavMeshHit navHit, 0.35f, NavMesh.AllAreas) ||
                Mathf.Abs(navHit.position.y - origin.y) > 1.25f)
                return false;

            Vector3 destination = navHit.position;
            if (IsBodyBlocked(destination))
                destination = ResolveMovementSegment(origin, destination);
            if (Vector3.Dot(destination - origin, direction) <= 0.05f)
                return false;
            if (NavMesh.Raycast(origin, destination, out _, NavMesh.AllAreas) || IsBodyBlocked(destination))
                return false;
            if (!_agent.Warp(destination))
                return false;

            _lastSafePosition = transform.position;
            _hasSafePosition = true;
            ForceRepath();
            finalPosition = _lastSafePosition;
            return true;
        }

        /// <summary>
        /// 敌人由 NavMeshAgent 直接驱动坐标，绕过 PhysX 刚体碰撞；若因能量墙刚放下或跨层目标而压进能量墙，
        /// 把它沿墙外法线推出墙外，避免敌人身体站在墙里隔盾攻击。
        /// </summary>
        private void ResolveEnergyWallPenetration()
        {
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            int count = Physics.OverlapSphereNonAlloc(origin, 1.25f, OverlapBuffer,
                1 << Layers.EnergyWall, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider col = OverlapBuffer[i];
                if (!col)
                    continue;
                EnergyWall wall = col.GetComponentInParent<EnergyWall>();
                if (!wall || !wall.IsAlive)
                    continue;
                Vector3 localPoint = col.transform.InverseTransformPoint(transform.position);
                Vector3 localHalf = col is BoxCollider box
                    ? Vector3.Scale(box.size * 0.5f, col.transform.localScale)
                    : new Vector3(0.15f, 0f, 0.15f);
                float dx = Mathf.Abs(localPoint.x) - (localHalf.x + _agent.radius);
                float dz = Mathf.Abs(localPoint.z) - (localHalf.z + _agent.radius);
                if (dx >= 0f || dz >= 0f)
                    continue; // 未进入扩张后的墙盒内部
                Vector3 localPush;
                if (dx > dz)
                    localPush = new Vector3(localPoint.x >= 0f ? -dx : dx, 0f, 0f);
                else
                    localPush = new Vector3(0f, 0f, localPoint.z >= 0f ? -dz : dz);
                Vector3 worldPush = col.transform.TransformDirection(localPush);
                worldPush.y = 0f;
                Vector3 candidate = transform.position + worldPush;
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.0f, NavMesh.AllAreas))
                    WarpToSafe(hit.position, true);
            }
        }

        public void ForceRepath()
        {
            _repathTimer = 0f;
            _hasDestination = false;
        }

        /// <summary>敌人若被放上孤立掩体顶，长时间走不出去时拉回附近连通地面。</summary>
        private void TickIslandRescue(float deltaTime, Vector3 destination)
        {
            if (transform.position.y <= 0.75f)
            {
                _isolatedTimer = Mathf.Max(0f, _isolatedTimer - deltaTime * 2f);
                return;
            }
            // 若敌人站在正常的甲板上（落点高度与导航高度吻合），只在明确没有完整路径且持续卡死时才处理。
            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit current, 0.6f, NavMesh.AllAreas) ||
                Mathf.Abs(current.position.y - transform.position.y) > 0.35f)
                return;
            if (LastPathComplete)
            {
                _isolatedTimer = 0f;
                return;
            }
            _isolatedTimer += deltaTime;
            if (_isolatedTimer < 3f)
                return;
            _isolatedTimer = 0f;

            Vector3 flatDir = new Vector3(destination.x - transform.position.x, 0f,
                destination.z - transform.position.z);
            if (flatDir.sqrMagnitude < 0.01f)
                flatDir = transform.forward;
            flatDir.Normalize();
            Vector3 groundBelow = new Vector3(transform.position.x, 0f, transform.position.z);
            for (float radius = 2.2f; radius <= 7.5f; radius += 1.3f)
            {
                Vector3 candidate = groundBelow + flatDir * radius + Vector3.up * 0.35f;
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.4f, NavMesh.AllAreas) ||
                    hit.position.y > 0.75f)
                    continue;
                Vector3 feet = hit.position + Vector3.up * 0.45f;
                if (Physics.CheckCapsule(feet, feet + Vector3.up * 1.25f, 0.36f,
                        Layers.GroundMask, QueryTriggerInteraction.Ignore))
                    continue;
                if (WarpToSafe(hit.position, true))
                    return;
            }
        }

        /// <summary>为目标所在层寻找可达的导航点。跨层追击时不允许吸附回地面充数。</summary>
        public bool TryResolveLayerDestination(Vector3 requested, float verticalTolerance, out Vector3 resolved)
        {
            resolved = requested;
            if (!_agent || !_agent.enabled || !_agent.isOnNavMesh)
                return false;
            Vector3[] offsets =
            {
                Vector3.zero,
                new Vector3(0.7f, 0f, 0f),
                new Vector3(-0.7f, 0f, 0f),
                new Vector3(0f, 0f, 0.7f),
                new Vector3(0f, 0f, -0.7f),
                new Vector3(1.15f, 0f, 0.8f),
                new Vector3(-1.15f, 0f, 0.8f),
                new Vector3(1.15f, 0f, -0.8f),
                new Vector3(-1.15f, 0f, -0.8f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 candidate = requested + offsets[i];
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.6f, NavMesh.AllAreas))
                    continue;
                if (Mathf.Abs(hit.position.y - requested.y) > verticalTolerance)
                    continue;
                if (!HasCompletePath(hit.position))
                    continue;
                resolved = hit.position;
                return true;
            }
            return false;
        }

        private bool TrySetCompleteDestination(Vector3 requested, out Vector3 resolved)
        {
            resolved = requested;
            if (_path == null)
                _path = new NavMeshPath();
            if (HasCompletePath(resolved))
                return true;
            if (NavMesh.SamplePosition(requested, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                resolved = hit.position;
                if (HasCompletePath(resolved))
                    return true;
            }
            return false;
        }

        private bool HasCompletePath(Vector3 destination)
        {
            return _agent && _agent.isOnNavMesh &&
                   NavMesh.CalculatePath(_agent.nextPosition, destination, NavMesh.AllAreas, _path) &&
                   _path.status == NavMeshPathStatus.PathComplete;
        }

        public void StopAndDisable()
        {
            if (!_agent)
                return;
            if (_agent.isOnNavMesh)
                _agent.isStopped = true;
            _agent.enabled = false;
        }

        private void OnDestroy()
        {
            Stuck = null;
        }
    }
}
