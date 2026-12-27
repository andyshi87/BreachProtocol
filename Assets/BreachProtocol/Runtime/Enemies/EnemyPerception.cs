using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public sealed class EnemyPerception : MonoBehaviour
    {
        private EnemyController _owner;
        private PlayerController _target;
        private PlayerController _fallbackTarget;
        private EnemySpec _spec;
        private AiDifficultyProfile _profile;
        private float _checkTimer;
        private Transform _eye;
        private float _contactRemaining;
        private float _noiseRemaining;
        private float _allyAlertCooldown;
        private Vector3 _investigationPosition;

        public bool Visible { get; private set; }
        public PlayerController Target { get; private set; }
        public Vector3 LastKnownPosition { get; set; }
        public float TimeSinceSeen { get; private set; }
        public bool HasInvestigation => _noiseRemaining > 0f || _contactRemaining > 0f;
        public Vector3 InvestigationPosition => _investigationPosition;

        public void Initialize(EnemyController owner, PlayerController target, EnemySpec spec, Transform eye,
            AiDifficultyProfile profile)
        {
            _owner = owner;
            _target = target;
            _fallbackTarget = target;
            _spec = spec;
            _eye = eye;
            _profile = profile ?? AiTactics.ProfileFor(1f);
            // 未真正看见玩家前只沿出生朝向搜索，不把玩家的实时位置写进搜索目标。
            LastKnownPosition = owner.transform.position + owner.transform.forward * 8f;
            _investigationPosition = LastKnownPosition;
            TimeSinceSeen = 99f;
        }

        public void Tick(float deltaTime)
        {
            TimeSinceSeen += deltaTime;
            _noiseRemaining = Mathf.Max(0f, _noiseRemaining - deltaTime);
            _contactRemaining = Mathf.Max(0f, _contactRemaining - deltaTime);
            _allyAlertCooldown = Mathf.Max(0f, _allyAlertCooldown - deltaTime);
            _checkTimer -= deltaTime;
            if (_checkTimer > 0f)
                return;
            _checkTimer = GameRules.EnemyVisionInterval;
            Sense();
        }

        private void Sense()
        {
            Target = null;
            Visible = false;
            if (!_owner.IsAlive)
                return;

            Vector3 eyePosition = _eye ? _eye.position : transform.position + Vector3.up * 1.55f;
            Vector3 planarForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            float bestSqr = float.MaxValue;
            PlayerController best = null;
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
            {
                PlayerController candidate = RuntimeRegistry.Players[i];
                if (!candidate || !candidate.IsAlive)
                    continue;
                if (!TrySensePlayer(candidate, eyePosition, planarForward, out float sqrDistance))
                    continue;
                if (sqrDistance < bestSqr)
                {
                    bestSqr = sqrDistance;
                    best = candidate;
                }
            }

            if (best == null && _fallbackTarget && RuntimeRegistry.Players.Count == 0)
            {
                if (TrySensePlayer(_fallbackTarget, eyePosition, planarForward, out bestSqr))
                    best = _fallbackTarget;
            }

            if (best == null)
                return;
            Target = best;
            Visible = true;
            LastKnownPosition = best.transform.position;
            TimeSinceSeen = 0f;
            if (_allyAlertCooldown <= 0f && _owner && _profile.AlertRadius > 0f)
            {
                _allyAlertCooldown = 1.2f;
                _owner.AlertAllies(best.transform.position, _profile.AlertRadius);
            }
        }

        public void HearGunshot(Vector3 position, float loudness)
        {
            if (!_owner || !_owner.IsAlive)
                return;
            float range = AiTactics.HearingRange(_spec.Kind, _profile.HearingMultiplier) *
                          Mathf.Clamp(loudness, 0.5f, 1.6f);
            float distance = Vector3.ProjectOnPlane(position - transform.position, Vector3.up).magnitude;
            if (distance > range)
                return;
            _investigationPosition = position;
            LastKnownPosition = position;
            _noiseRemaining = Mathf.Max(_noiseRemaining, 5f);
        }

        public void ShareContact(Vector3 position, float duration)
        {
            if (!_owner || !_owner.IsAlive)
                return;
            _investigationPosition = position;
            LastKnownPosition = position;
            _contactRemaining = Mathf.Max(_contactRemaining, duration);
        }

        private bool TrySensePlayer(PlayerController candidate, Vector3 eyePosition, Vector3 planarForward,
            out float sqrDistance)
        {
            sqrDistance = float.MaxValue;
            Vector3 chest = candidate.TargetPoint;
            Vector3 toChest = chest - eyePosition;
            float distance = toChest.magnitude;
            float visionRange = Mathf.Max(6f, _spec.VisionRange + _profile.VisionBonus);
            if (distance > visionRange)
                return false;

            Vector3 planarToTarget = Vector3.ProjectOnPlane(toChest, Vector3.up).normalized;
            bool closeRange = distance <= 3.2f;
            if (!closeRange && planarForward.sqrMagnitude > 0.01f && planarToTarget.sqrMagnitude > 0.01f &&
                Vector3.Angle(planarForward, planarToTarget) > _spec.VisionHalfAngle)
                return false;

            Vector3 head = candidate.HeadPoint;
            bool sawChest = RayTouchesPlayer(eyePosition, chest, distance + 0.25f, candidate);
            bool sawHead = sawChest || RayTouchesPlayer(eyePosition, head,
                Vector3.Distance(eyePosition, head) + 0.25f, candidate);
            if (!sawChest && !sawHead)
                return false;
            sqrDistance = distance * distance;
            return true;
        }

        private static bool RayTouchesPlayer(Vector3 origin, Vector3 destination, float maxDistance,
            PlayerController candidate)
        {
            Vector3 direction = (destination - origin).normalized;
            if (!CombatQueries.RaycastForTeam(Team.EnemyTeam, new Ray(origin, direction), maxDistance, out RaycastHit hit))
                return false;
            return hit.collider.GetComponentInParent<PlayerController>() == candidate;
        }
    }
}
