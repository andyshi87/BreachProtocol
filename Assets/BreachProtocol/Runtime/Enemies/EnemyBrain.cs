using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public enum EnemyState
    {
        Spawn,
        Engage,
        Reposition,
        PursueUpper,
        Controlled,
        Dead
    }

    public sealed class EnemyBrain : MonoBehaviour
    {
        private EnemyController _owner;
        private EnemySpec _spec;
        private AiDifficultyProfile _profile;
        private EnemyPerception _perception;
        private float _stateTime;
        private float _searchTime;
        private float _strafeTimer;
        private float _flankSign = 1f;
        private Vector3 _lastKnown;
        private float _pursueRepathTimer;
        private Vector3 _pursueGoal;
        private Vector3 _pursueTarget;
        private bool _hasPursueGoal;

        public EnemyState State { get; private set; } = EnemyState.Spawn;
        public Vector3 Destination { get; private set; }
        public bool HasDestination { get; private set; }
        public bool IsPursuingUpper => State == EnemyState.PursueUpper;

        private const float UpperPursuitHeight = 1.15f;
        private const float SameLayerHeight = 0.85f;

        public void Initialize(EnemyController owner, EnemySpec spec, EnemyPerception perception,
            AiDifficultyProfile profile)
        {
            _owner = owner;
            _spec = spec;
            _perception = perception;
            _profile = profile ?? AiTactics.ProfileFor(1f);
            _lastKnown = perception.LastKnownPosition;
            _flankSign = Random.value < 0.5f ? -1f : 1f;
            _strafeTimer = _profile.StrafePeriod * Random.Range(0.65f, 1f);
            SetState(EnemyState.Spawn);
        }

        public void Tick(float deltaTime)
        {
            if (State == EnemyState.Dead)
                return;
            _stateTime += deltaTime;
            _strafeTimer -= deltaTime;
            if (_strafeTimer <= 0f)
            {
                _flankSign = -_flankSign;
                _strafeTimer = _profile.StrafePeriod;
            }

            if (_owner.SlowRemaining > 0f)
            {
                if (State != EnemyState.Controlled)
                    SetState(EnemyState.Controlled);
                Destination = _perception.Visible ? _perception.LastKnownPosition : _lastKnown;
                HasDestination = true;
                _lastKnown = Destination;
                return;
            }

            if (State == EnemyState.Controlled)
                ChangeAfterControl();

            if (ShouldPursueUpper(_perception.LastKnownPosition))
            {
                if (State != EnemyState.PursueUpper)
                    SetState(EnemyState.PursueUpper);
                TickPursueUpper(deltaTime, _perception.LastKnownPosition);
                return;
            }
            if (State == EnemyState.PursueUpper)
            {
                _hasPursueGoal = false;
                _pursueRepathTimer = 0f;
                SetState(_perception.Visible ? EnemyState.Engage : EnemyState.Reposition);
            }

            switch (State)
            {
                case EnemyState.Spawn:
                    HasDestination = false;
                    if (_stateTime >= 0.25f)
                        TransitionFromVisibility();
                    break;

                case EnemyState.Engage:
                    if (!_perception.Visible)
                    {
                        SetState(EnemyState.Reposition);
                        Destination = _lastKnown;
                        HasDestination = TryResolveFloorOrLayer(_lastKnown, out Vector3 hiddenGoal);
                        if (HasDestination)
                            Destination = hiddenGoal;
                        break;
                    }
                    _lastKnown = _perception.LastKnownPosition;
                    if (IsOnUpperDeck(_lastKnown))
                    {
                        if (TryResolveSameLayer(BuildBridgeEngagementPoint(_lastKnown), out Vector3 bridgeGoal))
                        {
                            Destination = bridgeGoal;
                            HasDestination = true;
                        }
                        else
                        {
                            SetState(EnemyState.PursueUpper);
                            TickPursueUpper(deltaTime, _lastKnown);
                        }
                    }
                    else
                    {
                        Destination = BuildEngagementPoint(_lastKnown);
                        HasDestination = true;
                    }
                    break;

                case EnemyState.Reposition:
                    if (_perception.Visible)
                    {
                        SetState(EnemyState.Engage);
                        break;
                    }
                    if (_perception.HasInvestigation)
                    {
                        _lastKnown = _perception.InvestigationPosition;
                        HasDestination = TryResolveFloorOrLayer(_lastKnown, out Vector3 investigateGoal);
                        if (HasDestination)
                            Destination = investigateGoal;
                        _searchTime = 0f;
                        break;
                    }
                    _searchTime += deltaTime;
                    if (_searchTime >= 2f || _owner.Locomotion.HasArrived)
                    {
                        Vector3 flank = BuildFlankSearchPoint(_lastKnown);
                        Vector3 resolvedFlank;
                        HasDestination = IsOnUpperDeck(_lastKnown)
                            ? TryResolveSameLayer(flank, out resolvedFlank)
                            : TryResolveFloorOrLayer(flank, out resolvedFlank);
                        Destination = resolvedFlank;
                        if (!HasDestination)
                            Destination = _lastKnown;
                        _searchTime = 0f;
                        _flankSign = -_flankSign;
                    }
                    else if (!HasDestination)
                    {
                        Vector3 resolvedGoal;
                        HasDestination = TryResolveFloorOrLayer(_lastKnown, out resolvedGoal);
                        Destination = resolvedGoal;
                    }
                    break;
            }
        }

        private bool ShouldPursueUpper(Vector3 target)
        {
            // 首领保留地面火力压制，普通兵和悬赏目标都会沿坡道追上层。
            if (_spec.IsBoss)
                return false;
            if (State == EnemyState.Dead || State == EnemyState.Controlled)
                return false;
            bool hasLead = _perception.Visible || _perception.HasInvestigation ||
                           _perception.TimeSinceSeen < 6f;
            if (!hasLead)
                return false;
            float heightDelta = target.y - transform.position.y;
            if (heightDelta > UpperPursuitHeight)
                return true;
            // 已经走上桥后，玩家在桥端移动时保持在追击状态直到抵达附近，避免半路切回地面环绕。
            return State == EnemyState.PursueUpper && heightDelta > 0.55f;
        }

        private void TickPursueUpper(float deltaTime, Vector3 target)
        {
            _lastKnown = target;
            _pursueRepathTimer -= deltaTime;
            if (_owner.Locomotion.IsOnNavMesh)
            {
                float y = transform.position.y;
                Vector3 planarFrom = transform.position - target;
                planarFrom.y = 0f;
                if (planarFrom.magnitude < 2.2f && Mathf.Abs(target.y - y) < SameLayerHeight)
                {
                    _hasPursueGoal = false;
                    SetState(_perception.Visible ? EnemyState.Engage : EnemyState.Reposition);
                    Vector3 bridgePoint = BuildBridgeEngagementPoint(target);
                    Vector3 bridgeResolved;
                    HasDestination = TryResolveSameLayer(bridgePoint, out bridgeResolved);
                    Destination = bridgeResolved;
                    return;
                }
            }

            if (!_hasPursueGoal || _pursueRepathTimer <= 0f ||
                Vector3.ProjectOnPlane(target - _pursueTarget, Vector3.up).magnitude > 1.1f ||
                Mathf.Abs(target.y - _pursueTarget.y) > 0.6f)
            {
                if (_owner.Locomotion.TryResolveLayerDestination(target, SameLayerHeight, out Vector3 resolved))
                {
                    _pursueGoal = resolved;
                    _pursueTarget = target;
                    _hasPursueGoal = true;
                    _pursueRepathTimer = Mathf.Clamp(0.28f + (GetInstanceID() & 7) * 0.02f, 0.28f, 0.42f);
                }
                else
                {
                    _pursueRepathTimer = 0.55f;
                }
            }

            if (_hasPursueGoal)
            {
                Destination = _pursueGoal;
                HasDestination = true;
            }
            else
            {
                Vector3 resolvedGoal;
                HasDestination = TryResolveFloorOrLayer(target, out resolvedGoal);
                Destination = resolvedGoal;
            }
        }

        private bool IsOnUpperDeck(Vector3 point)
        {
            return point.y > 1.35f;
        }

        private bool TryResolveSameLayer(Vector3 requested, out Vector3 resolved)
        {
            return _owner.Locomotion.TryResolveLayerDestination(requested, 0.65f, out resolved);
        }

        private bool TryResolveFloorOrLayer(Vector3 requested, out Vector3 resolved)
        {
            if (TryResolveSameLayer(requested, out resolved))
                return true;
            Vector3 groundRequest = new Vector3(requested.x, 0f, requested.z);
            return _owner.Locomotion.TryResolveLayerDestination(groundRequest, 1.2f, out resolved);
        }

        private Vector3 BuildBridgeEngagementPoint(Vector3 target)
        {
            Vector3 position = transform.position;
            Vector3 fromTarget = Vector3.ProjectOnPlane(position - target, Vector3.up);
            float distance = fromTarget.magnitude;
            Vector3 radial = distance > 0.1f ? fromTarget / distance :
                new Vector3(-transform.forward.x, 0f, -transform.forward.z).normalized;
            if (radial.sqrMagnitude < 0.01f)
                radial = Vector3.forward;
            Vector3 tangent = new Vector3(-radial.z, 0f, radial.x) * _flankSign;
            float desiredRange = Mathf.Clamp(distance, 1.8f, 4.2f);
            return target + radial * desiredRange + tangent * 0.75f;
        }

        private void ChangeAfterControl()
        {
            _stateTime = 0f;
            if (_perception.Visible)
            {
                State = EnemyState.Engage;
                _lastKnown = _perception.LastKnownPosition;
            }
            else
            {
                State = EnemyState.Reposition;
                Destination = _lastKnown;
                HasDestination = true;
                _searchTime = 0f;
            }
        }

        private void TransitionFromVisibility()
        {
            _stateTime = 0f;
            if (_perception.Visible)
            {
                State = EnemyState.Engage;
                _lastKnown = _perception.LastKnownPosition;
            }
            else
            {
                State = EnemyState.Reposition;
                Destination = _lastKnown;
                HasDestination = true;
                _searchTime = 0f;
            }
        }

        private Vector3 BuildEngagementPoint(Vector3 target)
        {
            Vector3 position = transform.position;
            Vector3 fromTarget = Vector3.ProjectOnPlane(position - target, Vector3.up);
            float distance = fromTarget.magnitude;
            Vector3 radial = distance > 0.1f ? fromTarget / distance : -transform.forward;
            if (_spec.IsMelee)
            {
                // 近战兵必须贴身，不能像远程兵那样退回 PreferredMinRange 原地打转。
                Vector3 tangentDir = new Vector3(-radial.z, 0f, radial.x) * _flankSign;
                float orbitRadius = Mathf.Min(1.65f, _spec.MeleeRange * 0.62f);
                float stepBias = distance > _spec.MeleeRange * 0.85f ? 0.4f : orbitRadius;
                Vector3 meleeGoal = target + radial * stepBias + tangentDir * (distance > _spec.MeleeRange ? 0.6f : 0.85f);
                return meleeGoal;
            }
            if (distance > _spec.PreferredMaxRange - 1f)
                return target + radial * _spec.PreferredMaxRange;
            if (distance < _spec.PreferredMinRange + 1f)
                return target + radial * (_spec.PreferredMinRange + 2f);
            Vector3 tangent = new Vector3(-radial.z, 0f, radial.x) * _flankSign;
            float desiredRange = Mathf.Clamp(distance, _spec.PreferredMinRange, _spec.PreferredMaxRange);
            if (!_spec.IsBoss && _owner.HealthNormalized <= 0.35f)
                desiredRange = Mathf.Min(_spec.PreferredMaxRange + 2f, desiredRange + 3.5f);
            return target + radial * desiredRange + tangent * _profile.FlankDistance;
        }

        private Vector3 BuildFlankSearchPoint(Vector3 target)
        {
            Vector3 radial = Vector3.ProjectOnPlane(transform.position - target, Vector3.up);
            if (radial.sqrMagnitude < 0.01f)
                radial = -transform.forward;
            radial.Normalize();
            if (_spec.IsMelee)
                return target + radial * 3f + new Vector3(-radial.z, 0f, radial.x) * (_flankSign * 2f);
            Vector3 tangent = new Vector3(-radial.z, 0f, radial.x) * _flankSign;
            return target + radial * Mathf.Clamp(_spec.PreferredMinRange + 2f, 3f, 30f) +
                   tangent * Mathf.Max(5.5f, _profile.FlankDistance + 2.5f);
        }

        public void NotifyStuck()
        {
            if (State == EnemyState.Dead)
                return;
            _hasPursueGoal = false;
            _pursueRepathTimer = 0.5f;
            if (State == EnemyState.PursueUpper)
            {
                if (_owner.Locomotion.TryResolveLayerDestination(_lastKnown, SameLayerHeight,
                        out Vector3 upperRetry))
                {
                    _pursueGoal = upperRetry;
                    _hasPursueGoal = true;
                    Destination = upperRetry;
                    HasDestination = true;
                }
                _flankSign = -_flankSign;
                return;
            }
            Vector3 flank = BuildFlankSearchPoint(_lastKnown);
            Vector3 resolvedFlank;
            HasDestination = IsOnUpperDeck(_lastKnown)
                ? TryResolveSameLayer(flank, out resolvedFlank)
                : TryResolveFloorOrLayer(flank, out resolvedFlank);
            Destination = resolvedFlank;
            if (!HasDestination)
            {
                Destination = _lastKnown;
                HasDestination = true;
            }
            _flankSign = -_flankSign;
            _searchTime = 0f;
        }

        public void SetDead()
        {
            State = EnemyState.Dead;
            HasDestination = false;
        }

        private void SetState(EnemyState state)
        {
            State = state;
            _stateTime = 0f;
            if (state == EnemyState.Reposition)
                _searchTime = 0f;
        }
    }
}
