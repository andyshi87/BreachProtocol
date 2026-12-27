using UnityEngine;
namespace BreachProtocol
{
    public static class VisualEffects
    {
        public static void SpawnTracer(Transform parent, Vector3 from, Vector3 to, Color color,
            float width = 0.035f, float lifetime = 0.07f)
        {
            if (!parent)
                return;
            FxTracerPool pool = parent.GetComponent<FxTracerPool>();
            if (!pool)
                pool = parent.gameObject.AddComponent<FxTracerPool>();
            pool.Spawn(from, to, color, width, lifetime);
        }

        public static void SpawnRing(Transform parent, Vector3 position, float radius, Color color,
            float lifetime = 0.45f, float width = 0.12f, float startScale = 0.3f)
        {
            if (!parent)
                return;
            FxRingPool pool = parent.GetComponent<FxRingPool>();
            if (!pool)
                pool = parent.gameObject.AddComponent<FxRingPool>();
            pool.Spawn(position, radius, color, lifetime, width, startScale);
        }

        public static void SpawnFlash(Transform parent, Vector3 position, Color color, float size,
            float lifetime = 0.14f)
        {
            if (!parent)
                return;
            GetParticlePool(parent).SpawnFlash(position, color, size, lifetime);
        }

        public static void SpawnBurst(Transform parent, Vector3 position, Color color, int count, float speed,
            float size, float lifetime, float gravity = 1f)
        {
            if (!parent)
                return;
            // 粒子系统内置按缩放时间模拟，暂停时会随战场一起冻结。
            GetParticlePool(parent).SpawnBurst(position, color, count, speed, size, lifetime);
        }

        private static FxParticlePool GetParticlePool(Transform parent)
        {
            FxParticlePool pool = parent.GetComponent<FxParticlePool>();
            if (!pool)
                pool = parent.gameObject.AddComponent<FxParticlePool>();
            return pool;
        }

        public static void SpawnImpact(Transform parent, Vector3 position, Vector3 normal, Color color)
        {
            if (!parent)
                return;
            SpawnFlash(parent, position + normal * 0.03f, color, 0.18f, 0.13f);
            SpawnBurst(parent, position + normal * 0.02f, color, 9, 4.6f, 0.065f, 0.36f, 1.2f);
        }

        public static void SpawnGroundSlam(Transform parent, Vector3 position, float radius, Color color)
        {
            if (!parent)
                return;
            Vector3 ground = new Vector3(position.x, position.y + 0.04f, position.z);
            SpawnRing(parent, ground, radius, color, 0.62f, 0.22f, 0.16f);
            SpawnRing(parent, ground + Vector3.up * 0.03f, radius * 0.72f,
                new Color(1f, 1f, 1f, 0.88f), 0.45f, 0.12f, 0.12f);
            SpawnRing(parent, ground + Vector3.up * 0.05f, radius * 0.42f, color,
                0.34f, 0.10f, 0.08f);
            SpawnFlash(parent, ground + Vector3.up * 0.14f, color,
                Mathf.Max(0.75f, radius * 0.28f), 0.22f);
            SpawnBurst(parent, ground + Vector3.up * 0.08f,
                new Color(0.52f, 0.47f, 0.38f, 0.85f), 22, radius * 2.3f, 0.08f, 0.60f, 1.4f);
            SpawnBurst(parent, ground + Vector3.up * 0.05f, color, 12, radius * 1.6f, 0.065f, 0.46f, 1.1f);
        }

        public static void SpawnExplosion(Transform parent, Vector3 position, float radius, Color color)
        {
            if (!parent)
                return;
            Vector3 ground = new Vector3(position.x, Mathf.Max(0.05f, position.y - 0.85f), position.z);
            SpawnRing(parent, ground, radius, color, 0.45f, 0.16f, 0.22f);
            SpawnRing(parent, ground + Vector3.up * 0.02f, radius * 0.72f,
                new Color(1f, 1f, 1f, 0.85f), 0.32f, 0.08f, 0.15f);
            SpawnFlash(parent, position, color, Mathf.Max(0.56f, radius * 0.42f), 0.22f);
            SpawnBurst(parent, position, color, 24, radius * 2.0f, 0.09f, 0.5f, 0.9f);
            SpawnBurst(parent, position + Vector3.up * 0.12f,
                new Color(0.52f, 0.48f, 0.40f, 0.76f), 14, radius * 1.75f, 0.11f, 0.62f, 1.35f);
        }

        public static void SpawnDeathBurst(Transform parent, Vector3 position, Color color)
        {
            if (!parent)
                return;
            SpawnRing(parent, new Vector3(position.x, 0.06f, position.z), 1.1f, color, 0.4f, 0.09f, 0.3f);
            SpawnBurst(parent, position, color, 12, 3.8f, 0.075f, 0.5f, 1.5f);
        }
    }
}
