using UnityEngine;

namespace BreachProtocol
{
    public sealed class HealBeacon : MonoBehaviour
    {
        private ArenaController _arena;
        private Team _team;
        private float _remaining;
        private float _radius;
        private float _healPerSecond;
        private bool _active;
        private Transform _ringA;
        private Transform _ringB;

        public bool IsAlive => _active && _remaining > 0f;
        public float Remaining => _remaining;
        public Team Team => _team;

        public static HealBeacon Create(ArenaController arena, Team team, Vector3 position, float duration,
            float radius, float healPerSecond)
        {
            GameObject root = new GameObject(team == Team.PlayerTeam ? "己方治疗信标" : "敌方治疗信标");
            root.transform.SetParent(arena.DynamicRoot, false);
            root.transform.position = position;
            root.layer = Layers.TriggerZone;
            Color baseColor = new Color(0.18f, 0.92f, 0.56f);
            Color coreColor = new Color(0.45f, 1f, 0.68f);
            WorldFactory.Visual(PrimitiveType.Cylinder, "信标底座", root.transform, new Vector3(0f, 0.08f, 0f),
                new Vector3(0.75f, 0.08f, 0.75f), WorldFactory.Glow(baseColor, 0.9f));
            WorldFactory.Visual(PrimitiveType.Sphere, "信标核心", root.transform, new Vector3(0f, 0.72f, 0f),
                new Vector3(0.42f, 0.64f, 0.42f), WorldFactory.Glow(coreColor, 1.8f));
            WorldFactory.Visual(PrimitiveType.Cylinder, "信标光柱", root.transform, new Vector3(0f, 1.6f, 0f),
                new Vector3(0.9f, 1.6f, 0.9f), WorldFactory.Transparent(coreColor, 0.10f, 0.8f));
            GameObject ringA = WorldFactory.Visual(PrimitiveType.Cylinder, "信标光环甲", root.transform,
                new Vector3(0f, 0.86f, 0f), new Vector3(1.05f, 0.022f, 1.05f),
                WorldFactory.Glow(coreColor, 1.3f));
            GameObject ringB = WorldFactory.Visual(PrimitiveType.Cylinder, "信标光环乙", root.transform,
                new Vector3(0f, 1.34f, 0f), new Vector3(0.72f, 0.02f, 0.72f),
                WorldFactory.Glow(baseColor, 1.1f));
            BuildRangeRing(root.transform, radius, baseColor);
            Light light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = radius;
            light.intensity = 1.5f;
            light.color = new Color(0.32f, 1f, 0.58f);
            light.shadows = LightShadows.None;

            HealBeacon beacon = root.AddComponent<HealBeacon>();
            beacon._arena = arena;
            beacon._team = team;
            beacon._remaining = duration;
            beacon._radius = radius;
            beacon._healPerSecond = healPerSecond;
            beacon._active = true;
            beacon._ringA = ringA.transform;
            beacon._ringB = ringB.transform;
            arena.RegisterBeacon(beacon);
            return beacon;
        }

        private static void BuildRangeRing(Transform root, float radius, Color color)
        {
            const int segments = 48;
            GameObject ringObject = new GameObject("治疗范围圈");
            ringObject.transform.SetParent(root, false);
            ringObject.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            LineRenderer line = ringObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = segments;
            line.widthMultiplier = 0.09f;
            line.sharedMaterial = WorldFactory.Unlit();
            line.startColor = new Color(color.r, color.g, color.b, 0.65f);
            line.endColor = new Color(color.r, color.g, color.b, 0.25f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
        }

        public void Tick(float deltaTime)
        {
            if (!_active || deltaTime <= 0f)
                return;
            _remaining -= deltaTime;
            if (_ringA)
                _ringA.Rotate(0f, 70f * deltaTime, 0f, Space.Self);
            if (_ringB)
                _ringB.Rotate(0f, -95f * deltaTime, 0f, Space.Self);
            float amount = _healPerSecond * deltaTime;
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
            {
                PlayerController player = RuntimeRegistry.Players[i];
                if (!player || player.Team != _team || !player.IsAlive)
                    continue;
                Vector3 delta = player.transform.position - transform.position;
                delta.y *= 0.5f;
                if (delta.sqrMagnitude <= _radius * _radius)
                    player.ReceiveHealing(amount);
            }
            if (_remaining <= 0f)
                Expire();
        }

        public void Expire()
        {
            if (!_active)
                return;
            _active = false;
            if (_arena)
                _arena.UnregisterBeacon(this);
            Destroy(gameObject);
        }
    }
}
