using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public enum ProjectileKind
    {
        FlameGrenade,
        ShockGrenade,
        FragmentGrenade
    }

    public sealed class Projectile : MonoBehaviour, IProjectileOwner
    {
        private static readonly Collider[] OverlapHits = new Collider[32];
        private readonly HashSet<EnemyController> _affected = new HashSet<EnemyController>();

        private ArenaController _arena;
        private Rigidbody _body;
        private SphereCollider _collider;
        private Team _team;
        private PlayerController _playerSource;
        private ProjectileKind _kind;
        private Vector3 _direction;
        private float _speed;
        private float _remainingFuse;
        private float _radius;
        private float _centerDamage;
        private float _midDamage;
        private float _edgeDamage;
        private float _slowFraction;
        private float _slowDuration;
        private bool _exploded;
        private bool _impactPending;
        private float _impactDelayRemaining;
        private Vector3 _impactPoint;

        public Team Team => _team;
        public Collider ProjectileCollider => _collider;
        public float BlastRadius => _radius;
        public float CenterDamage => _centerDamage;

        public static Projectile Create(ArenaController arena, PlayerController source, ProjectileKind kind,
            Vector3 origin, Vector3 direction, AbilitySpec ability)
        {
            GameObject root = new GameObject(kind == ProjectileKind.FlameGrenade ? "爆燃弹" :
                kind == ProjectileKind.ShockGrenade ? "震荡雷" : "破片手榴弹");
            root.transform.SetParent(arena.DynamicRoot, false);
            root.transform.position = origin;
            root.layer = Layers.Projectile;

            SphereCollider collider = root.AddComponent<SphereCollider>();
            collider.radius = 0.17f;
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = 0.6f;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotation;

            Color color = kind == ProjectileKind.FlameGrenade
                ? new Color(1f, 0.34f, 0.08f)
                : kind == ProjectileKind.ShockGrenade
                    ? new Color(0.18f, 0.82f, 1f)
                    : new Color(1f, 0.66f, 0.20f);
            WorldFactory.Visual(PrimitiveType.Sphere, "弹体外观", root.transform, Vector3.zero,
                Vector3.one * 0.40f, WorldFactory.Glow(color, 1.9f), false, null, Layers.Projectile);
            TrailRenderer trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.startWidth = 0.26f;
            trail.endWidth = 0.02f;
            trail.sharedMaterial = WorldFactory.Unlit();
            trail.startColor = new Color(color.r, color.g, color.b, 0.85f);
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.minVertexDistance = 0.08f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            Light light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 4.5f;
            light.intensity = 1.6f;
            light.color = color;
            light.shadows = LightShadows.None;

            Projectile projectile = root.AddComponent<Projectile>();
            projectile._arena = arena;
            projectile._body = body;
            projectile._collider = collider;
            projectile._team = source.Team;
            projectile._playerSource = source;
            projectile._kind = kind;
            projectile._direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            projectile._speed = ability.Speed;
            projectile._remainingFuse = ability.FuseDuration;
            float radiusMultiplier = kind == ProjectileKind.FragmentGrenade && source
                ? source.FragmentGrenadeRadiusMultiplier
                : 1f;
            float damageMultiplier = kind == ProjectileKind.FragmentGrenade && source
                ? source.FragmentGrenadeDamageMultiplier
                : 1f;
            projectile._radius = ability.Radius * radiusMultiplier;
            if (kind == ProjectileKind.FlameGrenade || kind == ProjectileKind.FragmentGrenade)
            {
                projectile._centerDamage = ability.Amount * damageMultiplier;
                projectile._midDamage = ability.SecondaryAmount * damageMultiplier;
                projectile._edgeDamage = ability.TertiaryAmount * damageMultiplier;
            }
            else
            {
                projectile._slowFraction = ability.SlowFraction;
                projectile._slowDuration = ability.SecondaryDuration;
            }
            if (source && source.Controller && collider)
                Physics.IgnoreCollision(collider, source.Controller, true);
            arena.RegisterProjectile(projectile);
            return projectile;
        }

        private void FixedUpdate()
        {
            if (_exploded || !_body || _body.isKinematic)
                return;
            _body.velocity = _direction * _speed;
        }

        public void Tick(float deltaTime)
        {
            if (_exploded || deltaTime <= 0f)
                return;
            if (_impactPending)
            {
                _impactDelayRemaining -= deltaTime;
                if (_impactDelayRemaining <= 0f)
                    Explode(_impactPoint);
                return;
            }
            _remainingFuse -= deltaTime;
            if (_remainingFuse <= 0f)
                Explode(transform.position);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_exploded || !collision.collider)
                return;
            int layer = collision.collider.gameObject.layer;
            if (layer == Layers.Projectile || layer == Layers.Pickup)
                return;
            EnergyWall wall = collision.collider.GetComponentInParent<EnergyWall>();
            if (wall && wall.Team == _team)
                return;
            if (_impactPending)
                return;
            // 碰触后留出极短延迟，避免贴着掩体或敌人时同一帧无声爆开，也让接触点更稳定。
            _impactPending = true;
            _impactDelayRemaining = 0.08f;
            _impactPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            if (_body)
            {
                _body.velocity = Vector3.zero;
                _body.isKinematic = true;
            }
        }

        private void Explode(Vector3 position)
        {
            if (_exploded)
                return;
            _exploded = true;
            _affected.Clear();
            int count = Physics.OverlapSphereNonAlloc(position, _radius, OverlapHits, Layers.EnemyMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider col = OverlapHits[i];
                if (!col)
                    continue;
                EnemyController enemy = col.GetComponentInParent<EnemyController>();
                HitZone hitZone = col.GetComponent<HitZone>();
                if (!enemy && hitZone)
                    enemy = hitZone.Owner;
                if (!enemy || !enemy.IsAlive || !_affected.Add(enemy))
                    continue;
                Vector3 aimPoint = enemy.AimTransform ? enemy.AimTransform.position : enemy.transform.position + Vector3.up * 1.0f;
                if (Mathf.Abs((enemy.transform.position.y + 1.0f) - position.y) > 3f)
                    continue;
                if (!HasBlastLineOfSight(position, aimPoint))
                    continue;

                if (_kind == ProjectileKind.FlameGrenade || _kind == ProjectileKind.FragmentGrenade)
                {
                    float damage = EvaluateFlameDamage(Vector3.Distance(position, aimPoint));
                    if (damage > 0f)
                    {
                        DamageInfo info = new DamageInfo
                        {
                            SourceTeam = _team,
                            PlayerSource = _playerSource,
                            Amount = damage,
                            Point = aimPoint,
                            Direction = (aimPoint - position).normalized,
                            HitZone = HitZoneType.Torso,
                            SourceName = _kind == ProjectileKind.FragmentGrenade ? "破片手榴弹" : "爆燃弹",
                            FromAbility = true
                        };
                        DamageSystem.Apply(enemy, in info);
                    }
                }
                else
                {
                    enemy.ApplySlow(_slowFraction, _slowDuration, "震荡雷");
                    enemy.InterruptAttack();
                }
            }
            if (_arena)
                _arena.SpawnExplosionEffect(position, _radius, _kind == ProjectileKind.FlameGrenade
                    ? new Color(1f, 0.32f, 0.06f, 0.7f)
                    : _kind == ProjectileKind.ShockGrenade
                        ? new Color(0.18f, 0.78f, 1f, 0.7f)
                        : new Color(1f, 0.62f, 0.18f, 0.76f));
            if (_arena)
                _arena.UnregisterProjectile(this);
            Destroy(gameObject);
        }

        private static bool HasBlastLineOfSight(Vector3 origin, Vector3 target)
        {
            Vector3 from = origin + Vector3.up * 0.2f;
            return !Physics.Linecast(from, target, Layers.GroundMask | (1 << Layers.EnergyWall), QueryTriggerInteraction.Ignore);
        }

        private float EvaluateFlameDamage(float distance)
        {
            if (distance <= 2f)
                return Mathf.Lerp(_centerDamage, _midDamage, Mathf.Clamp01(distance / 2f));
            if (distance <= _radius)
                return Mathf.Lerp(_midDamage, _edgeDamage, Mathf.Clamp01((distance - 2f) / Mathf.Max(0.01f, _radius - 2f)));
            return 0f;
        }
    }

    public interface IProjectileOwner
    {
    }
}
