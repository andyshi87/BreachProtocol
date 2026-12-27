using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    /// <summary>独立于五把枪械的快速近战，使用平底锅并保留现有武器槽与联机协议。</summary>
    public sealed class MeleeController : MonoBehaviour
    {
        public const float Damage = 95f;
        public const float HeadMultiplier = 1.6f;
        public const float Range = 2.35f;
        public const float HalfAngle = 52f;
        public const float CooldownDuration = 0.72f;
        private const int MaxTargetsPerSwing = 3;
        private const int MaxTrackedTargets = 12;
        private const float SwingDuration = 0.34f;

        private static readonly Collider[] OverlapBuffer = new Collider[32];
        private static readonly Vector3 RestPosition = new Vector3(0.34f, -0.32f, 0.58f);
        private static readonly Vector3 WindupPosition = new Vector3(0.29f, -0.17f, 0.52f);
        private static readonly Vector3 FollowPosition = new Vector3(-0.16f, -0.07f, 0.48f);
        private static readonly Quaternion RestRotation = Quaternion.Euler(12f, -24f, -18f);
        private static readonly Quaternion WindupRotation = Quaternion.Euler(4f, -28f, 18f);
        private static readonly Quaternion FollowRotation = Quaternion.Euler(-8f, 58f, 52f);

        private PlayerController _player;
        private ArenaController _arena;
        private BreachInput _input;
        private Transform _viewRoot;
        private bool _isProxy;
        private bool _clientPrediction;
        private float _cooldownRemaining;
        private float _swingElapsed = SwingDuration;
        private bool _swinging;
        private readonly int[] _seenEnemyIds = new int[MaxTrackedTargets];
        private readonly int[] _seenTargetIds = new int[MaxTrackedTargets];
        private int _seenEnemyCount;
        private int _seenTargetCount;

        public float CooldownRemaining => _cooldownRemaining;
        public float CooldownNormalized =>
            CooldownDuration <= 0f ? 0f : Mathf.Clamp01(_cooldownRemaining / CooldownDuration);
        public bool IsSwinging => _swinging;
        public bool IsAvailable => !_isProxy && !_clientPrediction;
        public bool IsReady => IsAvailable && _player && _player.IsAlive && _cooldownRemaining <= 0f;
        public int AttackCount { get; private set; }
        public int LastHitCount { get; private set; }
        public float LastDamage { get; private set; }
        public bool LastHitHeadshot { get; private set; }
        public bool LastHitKilled { get; private set; }

        public void Initialize(PlayerController player, ArenaController arena, bool createPresentation,
            bool proxy, bool clientPrediction)
        {
            _player = player;
            _arena = arena;
            _input = arena && arena.Game ? arena.Game.Input : null;
            _isProxy = proxy;
            _clientPrediction = clientPrediction;
            _cooldownRemaining = 0f;
            _swinging = false;
            _swingElapsed = SwingDuration;
            AttackCount = 0;
            LastHitCount = 0;
            LastDamage = 0f;
            LastHitHeadshot = false;
            LastHitKilled = false;
            if (createPresentation && player && player.PlayerCamera)
                BuildPresentation(player.PlayerCamera.transform);
        }

        public void Tick(float deltaTime, BreachInput input)
        {
            if (deltaTime <= 0f)
                return;
            _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - deltaTime);
            if (_swinging)
            {
                _swingElapsed += deltaTime;
                if (_swingElapsed >= SwingDuration)
                {
                    _swinging = false;
                    _swingElapsed = SwingDuration;
                    if (_viewRoot)
                        _viewRoot.gameObject.SetActive(false);
                }
                else
                {
                    ApplySwingPose(_swingElapsed);
                }
            }
            if (_isProxy || _clientPrediction || !_player || !_player.IsAlive)
                return;
            if (input != null && input.MeleePressedThisFrame)
                TryAttack();
        }

        public bool TryAttack()
        {
            if (!_player || !_player.IsAlive || _clientPrediction || _cooldownRemaining > 0f)
                return false;
            _cooldownRemaining = CooldownDuration;
            AttackCount++;
            LastHitCount = 0;
            LastDamage = 0f;
            LastHitHeadshot = false;
            LastHitKilled = false;

            Vector3 forward = _player.AimRotation * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f)
                forward = transform.forward;
            forward.Normalize();
            Vector3 playerPosition = _player.transform.position;
            Vector3 origin = playerPosition + Vector3.up * 1.05f;
            Vector3 eye = _player.AimOrigin;
            int overlapCount = Physics.OverlapSphereNonAlloc(origin, Range + 0.55f, OverlapBuffer,
                Layers.EnemyMask, QueryTriggerInteraction.Ignore);
            _seenEnemyCount = 0;
            _seenTargetCount = 0;
            int hits = 0;
            float totalDamage = 0f;
            bool anyHeadshot = false;
            bool anyKill = false;
            Vector3 hitPoint = origin + forward * Range;
            for (int i = 0; i < overlapCount && hits < MaxTargetsPerSwing; i++)
            {
                Collider col = OverlapBuffer[i];
                if (!col)
                    continue;
                HitZone zone = col.GetComponent<HitZone>();
                EnemyController enemy = zone ? zone.Owner : col.GetComponentInParent<EnemyController>();
                TrainingTarget trainingTarget = zone ? zone.Target : col.GetComponentInParent<TrainingTarget>();
                if (enemy)
                {
                    if (!enemy.IsAlive || AlreadySeenEnemy(enemy.GetInstanceID()))
                        continue;
                    if (!TryAimAtTarget(playerPosition, eye, forward, enemy.transform.position,
                            enemy.TargetPoint, enemy.HeadPoint, out bool headshot, out Vector3 point))
                        continue;
                    float damage = Damage * (headshot ? HeadMultiplier : 1f) *
                                   Mathf.Max(0f, _player.DamageDealtMultiplier);
                    bool wasAlive = enemy.IsAlive;
                    DamageInfo info = new DamageInfo
                    {
                        SourceTeam = Team.PlayerTeam,
                        PlayerSource = _player,
                        Amount = damage,
                        Point = point,
                        Direction = forward,
                        HitZone = headshot ? HitZoneType.Head : HitZoneType.Torso,
                        SourceName = "平底锅"
                    };
                    float applied = DamageSystem.Apply(enemy, in info);
                    if (applied <= 0f)
                        continue;
                    hits++;
                    totalDamage += applied;
                    anyHeadshot |= headshot;
                    anyKill |= wasAlive && !enemy.IsAlive;
                    hitPoint = point;
                    SpawnHitEffects(point, headshot);
                }
                else if (trainingTarget)
                {
                    if (!trainingTarget.IsAlive || AlreadySeenTarget(trainingTarget.GetInstanceID()))
                        continue;
                    Vector3 head = trainingTarget.AimTransform.position;
                    if (!TryAimAtTarget(playerPosition, eye, forward, trainingTarget.transform.position,
                            head, head, out bool headshot, out Vector3 point))
                        continue;
                    float damage = Damage * (headshot ? HeadMultiplier : 1f) *
                                   Mathf.Max(0f, _player.DamageDealtMultiplier);
                    DamageInfo info = new DamageInfo
                    {
                        SourceTeam = Team.PlayerTeam,
                        PlayerSource = _player,
                        Amount = damage,
                        Point = point,
                        Direction = forward,
                        HitZone = headshot ? HitZoneType.Head : HitZoneType.Torso,
                        SourceName = "平底锅"
                    };
                    float applied = DamageSystem.Apply(trainingTarget, in info);
                    if (applied <= 0f)
                        continue;
                    hits++;
                    totalDamage += applied;
                    anyHeadshot |= headshot;
                    hitPoint = point;
                    SpawnHitEffects(point, headshot);
                }
            }

            LastHitCount = hits;
            LastDamage = totalDamage;
            LastHitHeadshot = anyHeadshot;
            LastHitKilled = anyKill;
            SpawnSlash(eye, forward, hitPoint);
            if (_arena)
            {
                if (hits > 0)
                {
                    _arena.NotifyHit(anyHeadshot, anyKill, totalDamage);
                    if (_arena.Game && _arena.Game.Audio)
                        _arena.Game.Audio.Play(anyHeadshot ? Sfx.Headshot : Sfx.Hit, 0.78f,
                            Random.Range(0.96f, 1.05f));
                }
                else
                {
                    _arena.NotifyMiss();
                }
                if (_arena.Game && _arena.Game.Audio)
                    _arena.Game.Audio.Play(Sfx.ShotgunShot, 0.20f, 1.62f);
            }
            BeginSwing();
            return true;
        }

        public void ResetForCleanup()
        {
            _cooldownRemaining = 0f;
            _swinging = false;
            _swingElapsed = SwingDuration;
            if (_viewRoot)
                _viewRoot.gameObject.SetActive(false);
        }

        private bool TryAimAtTarget(Vector3 playerPosition, Vector3 eye, Vector3 forward, Vector3 targetRoot,
            Vector3 chestPoint, Vector3 headPoint, out bool headshot, out Vector3 point)
        {
            headshot = false;
            point = chestPoint;
            Vector3 planar = targetRoot - playerPosition;
            planar.y = 0f;
            if (planar.sqrMagnitude < 0.01f || planar.magnitude > Range + 0.25f)
                return false;
            if (Vector3.Angle(forward, planar) > HalfAngle)
                return false;
            if (Mathf.Abs(chestPoint.y - (playerPosition.y + 1.05f)) > 1.75f)
                return false;
            int mask = Layers.GroundMask | (1 << Layers.EnergyWall);
            if (Physics.Linecast(eye, chestPoint, mask, QueryTriggerInteraction.Ignore))
                return false;
            Vector3 toHead = headPoint - eye;
            Vector3 planarHead = new Vector3(toHead.x, 0f, toHead.z);
            headshot = planarHead.sqrMagnitude > 0.01f && Vector3.Angle(forward, planarHead) <= 20f &&
                       !Physics.Linecast(eye, headPoint, mask, QueryTriggerInteraction.Ignore);
            point = headshot ? headPoint : chestPoint;
            return true;
        }

        private bool AlreadySeenEnemy(int id)
        {
            for (int i = 0; i < _seenEnemyCount; i++)
                if (_seenEnemyIds[i] == id)
                    return true;
            if (_seenEnemyCount < _seenEnemyIds.Length)
                _seenEnemyIds[_seenEnemyCount++] = id;
            return false;
        }

        private bool AlreadySeenTarget(int id)
        {
            for (int i = 0; i < _seenTargetCount; i++)
                if (_seenTargetIds[i] == id)
                    return true;
            if (_seenTargetCount < _seenTargetIds.Length)
                _seenTargetIds[_seenTargetCount++] = id;
            return false;
        }

        private void SpawnSlash(Vector3 eye, Vector3 forward, Vector3 hitPoint)
        {
            if (!_arena || !_arena.DynamicRoot)
                return;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Color slash = new Color(0.46f, 0.86f, 1f, 0.88f);
            Vector3 start = eye + forward * 1.05f - right * 0.62f - Vector3.up * 0.20f;
            Vector3 mid = eye + forward * 1.32f + Vector3.up * 0.08f;
            Vector3 end = eye + forward * 1.08f + right * 0.68f + Vector3.up * 0.34f;
            VisualEffects.SpawnTracer(_arena.DynamicRoot, start, mid, slash, 0.055f, 0.14f);
            VisualEffects.SpawnTracer(_arena.DynamicRoot, mid, end, slash, 0.055f, 0.14f);
            if (LastHitCount <= 0)
                VisualEffects.SpawnTracer(_arena.DynamicRoot, mid, hitPoint, slash, 0.035f, 0.10f);
        }

        private void SpawnHitEffects(Vector3 point, bool headshot)
        {
            if (!_arena || !_arena.DynamicRoot)
                return;
            Color color = headshot
                ? new Color(1f, 0.78f, 0.28f, 0.95f)
                : new Color(0.48f, 0.86f, 1f, 0.92f);
            VisualEffects.SpawnBurst(_arena.DynamicRoot, point, color, headshot ? 14 : 9, 4.6f,
                0.075f, 0.34f, 0.8f);
            VisualEffects.SpawnFlash(_arena.DynamicRoot, point, color, 0.22f, 0.14f);
        }

        private void BuildPresentation(Transform cameraTransform)
        {
            _viewRoot = new GameObject("第一人称近战武器").transform;
            _viewRoot.SetParent(cameraTransform, false);
            _viewRoot.localPosition = RestPosition;
            _viewRoot.localRotation = RestRotation;
            BuildFryingPan(_viewRoot);
            _viewRoot.gameObject.SetActive(false);
        }

        private static void BuildFryingPan(Transform parent)
        {
            GameObject root = new GameObject("平底锅 MW67 近战武器");
            root.layer = Layers.TriggerZone;
            root.transform.SetParent(parent, false);

            Material nonstick = WorldFactory.Material(new Color(0.035f, 0.040f, 0.048f), 0.26f, 0.28f);
            Material basePlate = WorldFactory.Material(new Color(0.11f, 0.13f, 0.16f), 0.55f, 0.38f);
            Material rim = WorldFactory.Material(new Color(0.34f, 0.39f, 0.45f), 0.88f, 0.62f);
            Material stem = WorldFactory.Material(new Color(0.12f, 0.14f, 0.17f), 0.68f, 0.46f);
            Material grip = WorldFactory.Material(new Color(0.16f, 0.105f, 0.07f), 0.06f, 0.26f);
            Material accent = WorldFactory.Material(new Color(0.90f, 0.34f, 0.10f), 0.20f, 0.34f);
            Quaternion facingCamera = Quaternion.Euler(90f, 0f, 0f);

            WorldFactory.FacetedCylinder("平底锅锅体", root.transform, new Vector3(0f, 0.09f, 0.320f),
                new Vector3(0.36f, 0.014f, 0.36f), nonstick, false, facingCamera);
            WorldFactory.FacetedCylinder("平底锅锅沿", root.transform, new Vector3(0f, 0.09f, 0.332f),
                new Vector3(0.40f, 0.011f, 0.40f), rim, false, facingCamera);
            WorldFactory.FacetedCylinder("平底锅锅底", root.transform, new Vector3(0f, 0.09f, 0.303f),
                new Vector3(0.28f, 0.004f, 0.28f), basePlate, false, facingCamera);
            WorldFactory.BeveledBox("平底锅长柄", root.transform, new Vector3(0f, -0.22f, 0.320f),
                new Vector3(0.055f, 0.29f, 0.040f), stem);
            WorldFactory.BeveledBox("平底锅握把", root.transform, new Vector3(0f, -0.29f, 0.294f),
                new Vector3(0.062f, 0.16f, 0.028f), grip);
            WorldFactory.BeveledBox("平底锅识别带", root.transform, new Vector3(0f, -0.195f, 0.296f),
                new Vector3(0.060f, 0.018f, 0.032f), accent);
            WorldFactory.BeveledBox("平底锅挂孔座", root.transform, new Vector3(0f, -0.395f, 0.320f),
                new Vector3(0.075f, 0.050f, 0.035f), rim);
            WorldFactory.BeveledBox("平底锅挂孔", root.transform, new Vector3(0f, -0.395f, 0.295f),
                new Vector3(0.040f, 0.024f, 0.012f), nonstick);
            WorldFactory.FacetedCylinder("平底锅铆钉", root.transform, new Vector3(0f, -0.085f, 0.298f),
                new Vector3(0.036f, 0.006f, 0.036f), rim, false, facingCamera);
        }

        private void BeginSwing()
        {
            _swinging = true;
            _swingElapsed = 0f;
            if (_viewRoot)
            {
                _viewRoot.gameObject.SetActive(true);
                ApplySwingPose(0f);
            }
        }

        private void ApplySwingPose(float elapsed)
        {
            if (!_viewRoot)
                return;
            float t = Mathf.Clamp01(elapsed / SwingDuration);
            Vector3 position;
            Quaternion rotation;
            if (t < 0.20f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.20f);
                position = Vector3.Lerp(RestPosition, WindupPosition, k);
                rotation = Quaternion.Slerp(RestRotation, WindupRotation, k);
            }
            else if (t < 0.56f)
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - 0.20f) / 0.36f);
                position = Vector3.Lerp(WindupPosition, FollowPosition, k);
                rotation = Quaternion.Slerp(WindupRotation, FollowRotation, k);
            }
            else
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - 0.56f) / 0.44f);
                position = Vector3.Lerp(FollowPosition, RestPosition, k);
                rotation = Quaternion.Slerp(FollowRotation, RestRotation, k);
            }
            _viewRoot.localPosition = position;
            _viewRoot.localRotation = rotation;
        }
    }
}
