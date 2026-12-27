using UnityEngine;
using UnityEngine.Rendering;

namespace BreachProtocol
{
    /// <summary>复用两个粒子系统生成闪光与火星，避免每次命中创建一组不透明几何体。</summary>
    [DisallowMultipleComponent]
    public sealed class FxParticlePool : MonoBehaviour
    {
        private ParticleSystem _flash;
        private ParticleSystem _spark;
        private bool _initialized;

        public void SpawnFlash(Vector3 position, Color color, float size, float lifetime)
        {
            EnsureInitialized();
            if (!_flash)
                return;
            ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = Vector3.zero,
                startLifetime = Mathf.Max(0.02f, lifetime),
                startSize = Mathf.Max(0.05f, size * 2f),
                startColor = new Color(color.r, color.g, color.b, 0.90f),
                rotation = 0f
            };
            _flash.Emit(emit, 1);
        }

        public void SpawnBurst(Vector3 position, Color color, int count, float speed, float size, float lifetime)
        {
            EnsureInitialized();
            if (!_spark)
                return;
            float scale = GraphicsQualityProfile.Current.ParticleScale;
            int total = Mathf.Max(1, Mathf.RoundToInt(count * scale));
            for (int i = 0; i < total; i++)
            {
                Vector3 direction = Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y) * 0.85f + 0.15f;
                direction.Normalize();
                ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
                {
                    position = position + direction * 0.05f,
                    velocity = direction * Random.Range(speed * 0.35f, speed),
                    startLifetime = Mathf.Max(0.05f, lifetime * Random.Range(0.55f, 1f)),
                    startSize = Random.Range(size * 0.5f, size) * 2.2f,
                    startColor = new Color(color.r, color.g, color.b, 0.85f),
                    rotation = Random.Range(0f, 360f),
                    angularVelocity = Random.Range(-360f, 360f)
                };
                _spark.Emit(emit, 1);
            }
        }

        private void EnsureInitialized()
        {
            if (_initialized)
                return;
            _initialized = true;
            Material material = WorldFactory.SoftParticle();
            _flash = CreateSystem("闪光粒子", 0f, material);
            _spark = CreateSystem("火花粒子", 1f, material);
        }

        private ParticleSystem CreateSystem(string name, float gravityModifier, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startSpeed = 0f;
            main.startLifetime = 1f;
            main.startSize = 0.1f;
            main.startColor = Color.white;
            main.gravityModifier = gravityModifier;
            main.maxParticles = 512;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            if (gravityModifier > 0f)
            {
                ParticleSystem.CollisionModule collision = ps.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.World;
                collision.mode = ParticleSystemCollisionMode.Collision3D;
                collision.collidesWith = Layers.GroundMask;
                collision.bounce = 0.35f;
                collision.dampen = 0.4f;
                collision.lifetimeLoss = 0.15f;
            }

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            if (!renderer)
                renderer = go.AddComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Play();
            return ps;
        }
    }
}
