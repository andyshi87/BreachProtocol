using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public sealed class EnergyWall : MonoBehaviour, IDamageable
    {
        private ArenaController _arena;
        private float _remaining;
        private float _durability;
        private float _maximumDurability;
        private Team _team;
        private Collider _collider;
        private bool _active;
        private Transform _scanLine;
        private float _visualTime;
        private float _height;
        private NavMeshObstacle _navObstacle;

        public Team Team => _team;
        public Collider Collider => _collider;
        public bool IsAlive => _active && _remaining > 0f && _durability > 0f;
        public Transform AimTransform => transform;
        public float Remaining => _remaining;
        public float Durability => _durability;

        public static EnergyWall Create(ArenaController arena, Team team, Vector3 center, Quaternion rotation,
            float width, float height, float duration, float durability)
        {
            // 放置预检：若指定位置与实体墙体重叠，自动沿前方微调，避免墙卡进掩体或包进角色身体。
            center = ResolveClearPlacement(center, rotation, width, height);
            GameObject root = new GameObject(team == Team.PlayerTeam ? "己方能量墙" : "敌方能量墙");
            root.transform.SetParent(arena.DynamicRoot, false);
            root.transform.position = center;
            root.transform.rotation = rotation;
            root.layer = Layers.EnergyWall;
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(width, height, 0.26f);

            // 能量墙必须成为寻路障碍：NavMeshAgent 只沿烘焙网格移动，没有 NavMeshObstacle 会直接穿过墙身。
            NavMeshObstacle navObstacle = root.AddComponent<NavMeshObstacle>();
            navObstacle.shape = NavMeshObstacleShape.Box;
            navObstacle.size = new Vector3(width, height, 0.46f);
            navObstacle.center = Vector3.zero;
            navObstacle.carving = true;
            navObstacle.carveOnlyStationary = false;
            navObstacle.enabled = true;

            Color color = team == Team.PlayerTeam ? new Color(0.30f, 0.72f, 1f, 1f) : new Color(1f, 0.30f, 0.22f, 1f);
            Material panelMaterial = WorldFactory.Transparent(color, 0.09f, 0.55f);
            WorldFactory.VisualCube("能量墙面板", root.transform, Vector3.zero,
                new Vector3(width, height, 0.10f), panelMaterial, false);
            Material frameMaterial = WorldFactory.Glow(Color.Lerp(color, Color.white, 0.35f), 1.7f);
            const float frame = 0.09f;
            WorldFactory.VisualCube("能量墙上框", root.transform, new Vector3(0f, height * 0.5f, 0f),
                new Vector3(width + frame, frame, 0.14f), frameMaterial, false);
            WorldFactory.VisualCube("能量墙下框", root.transform, new Vector3(0f, -height * 0.5f, 0f),
                new Vector3(width + frame, frame, 0.14f), frameMaterial, false);
            WorldFactory.VisualCube("能量墙左框", root.transform, new Vector3(-width * 0.5f, 0f, 0f),
                new Vector3(frame, height, 0.14f), frameMaterial, false);
            WorldFactory.VisualCube("能量墙右框", root.transform, new Vector3(width * 0.5f, 0f, 0f),
                new Vector3(frame, height, 0.14f), frameMaterial, false);
            Material scanMaterial = WorldFactory.Glow(Color.Lerp(color, Color.white, 0.65f), 2.0f);
            GameObject scan = WorldFactory.VisualCube("能量墙扫描线", root.transform, new Vector3(0f, 0f, -0.01f),
                new Vector3(width * 0.94f, 0.05f, 0.13f), scanMaterial, false);

            EnergyWall wall = root.AddComponent<EnergyWall>();
            wall._arena = arena;
            wall._team = team;
            wall._collider = collider;
            wall._remaining = duration;
            wall._durability = durability;
            wall._maximumDurability = Mathf.Max(1f, durability);
            wall._active = true;
            wall._scanLine = scan.transform;
            wall._height = height;
            wall._navObstacle = navObstacle;
            arena.RegisterWall(wall);
            return wall;
        }

        /// <summary>
        /// 能量墙移动后的碰撞清扫：只允许 NavMeshAgent 沿挖洞后的路径走还不够（agent 更新间隙可能擦过薄墙），
        /// 由外部在敌人 Tick 时对横向位移做能量墙线段扫掠拦截。
        /// </summary>
        public static Vector3 ClampHorizontalDisplacement(Vector3 from, Vector3 to, float agentRadius)
        {
            Vector3 delta = new Vector3(to.x - from.x, 0f, to.z - from.z);
            float distance = delta.magnitude;
            if (distance < 1e-5f)
                return to;
            Vector3 direction = delta / distance;
            if (Physics.SphereCast(from + Vector3.up * 0.9f, Mathf.Clamp(agentRadius, 0.12f, 0.42f),
                    direction, out RaycastHit hit, distance + 0.12f,
                    1 << Layers.EnergyWall, QueryTriggerInteraction.Ignore))
            {
                EnergyWall wall = hit.collider.GetComponentInParent<EnergyWall>();
                if (wall && wall.IsAlive)
                {
                    float safe = Mathf.Max(0f, hit.distance - 0.16f);
                    Vector3 clamped = from + direction * safe;
                    clamped.y = to.y;
                    return clamped;
                }
            }
            return to;
        }

        private static Vector3 ResolveClearPlacement(Vector3 center, Quaternion rotation, float width, float height)
        {
            Vector3 forward = rotation * Vector3.forward;
            // 仅对非世界掩体（如角色身体）做横向退避；若落点嵌进 World 掩体，在 ±2.5m 内尝试前后挪开。
            Vector3 extents = new Vector3(Mathf.Max(0.5f, width * 0.5f - 0.1f), Mathf.Max(0.3f, height * 0.5f - 0.15f), 0.35f);
            int mask = Layers.GroundMask;
            if (!Physics.CheckBox(center, extents, rotation, mask, QueryTriggerInteraction.Ignore))
                return center;
            float[] nudges = { -0.8f, 0.8f, -1.4f, 1.4f, -2.2f, 2.2f };
            for (int i = 0; i < nudges.Length; i++)
            {
                Vector3 candidate = center + forward * nudges[i];
                if (!Physics.CheckBox(candidate, extents, rotation, mask, QueryTriggerInteraction.Ignore))
                    return candidate;
            }
            return center;
        }

        public void Tick(float deltaTime)
        {
            if (!_active)
                return;
            _remaining -= Mathf.Max(0f, deltaTime);
            if (_scanLine && deltaTime > 0f)
            {
                _visualTime += deltaTime;
                _scanLine.localPosition = new Vector3(0f, Mathf.Sin(_visualTime * 2.6f) * (_height * 0.40f), -0.01f);
            }
            if (_remaining <= 0f || _durability <= 0f)
                Expire();
        }

        public float ReceiveDamage(in DamageInfo info)
        {
            if (!IsAlive)
                return 0f;
            float applied = Mathf.Min(info.Amount, _durability);
            _durability -= applied;
            if (_durability <= 0f)
                Expire();
            return applied;
        }

        public void Expire()
        {
            if (!_active)
                return;
            _active = false;
            if (_arena)
                _arena.UnregisterWall(this);
            Destroy(gameObject);
        }

        public float DurabilityNormalized => _maximumDurability <= 0f ? 0f : _durability / _maximumDurability;
    }
}
