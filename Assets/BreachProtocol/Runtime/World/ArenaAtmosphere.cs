using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreachProtocol
{
    /// <summary>为训练场提供轻量氛围：空气浮尘和管线蒸汽。</summary>
    public sealed class ArenaAtmosphere : MonoBehaviour
    {
        private Texture2D _softParticle;
        private Material _particleMaterial;

        private IEnumerator Start()
        {
            GraphicsQualityProfile quality = GraphicsQualityProfile.Current;
            _softParticle = Resources.Load<Texture2D>("Art/Fx/SoftParticle");
            CreateParticleMaterial();
            CreateDust(quality);
            CreateSteamJets(quality);

            yield return null;
            yield return new WaitForEndOfFrame();
        }

        private void OnDestroy()
        {
            if (_particleMaterial)
                Destroy(_particleMaterial);
            _particleMaterial = null;
        }

        private void CreateParticleMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (!shader)
                shader = Shader.Find("Particles/Standard Unlit");
            if (!shader)
                return;
            _particleMaterial = new Material(shader)
            {
                color = Color.white,
                mainTexture = _softParticle
            };
            _particleMaterial.renderQueue = (int)RenderQueue.Transparent + 25;
        }

        private void CreateDust(GraphicsQualityProfile quality)
        {
            GameObject go = new GameObject("环境浮尘");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 4.0f, 0f);
            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            float scale = Mathf.Clamp(quality.ParticleScale, 0.45f, 1f);

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(11f, 22f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.10f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.055f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.62f, 0.78f, 1f, 0.24f),
                new Color(1f, 0.80f, 0.58f, 0.18f));
            main.maxParticles = Mathf.Max(18, Mathf.RoundToInt(150f * scale));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            main.playOnAwake = false;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(9.5f * scale);

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36.5f, 7.4f, 32.5f);

            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.16f;
            noise.frequency = 0.14f;
            noise.scrollSpeed = 0.04f;
            noise.damping = true;

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(CreateFadeGradient(0f, 0.16f, 0.82f, 0f));

            ConfigureRenderer(particles, 0.075f);
            particles.Play();
        }

        private void CreateSteamJets(GraphicsQualityProfile quality)
        {
            float scale = Mathf.Clamp(quality.ParticleScale, 0.45f, 1f);
            CreateSteam(
                "西侧管线泄压蒸汽",
                new Vector3(-18.55f, 5.05f, -8.4f),
                Quaternion.Euler(0f, 90f, 0f),
                new Color(0.70f, 0.80f, 0.88f, 0.085f),
                scale);
            CreateSteam(
                "东侧管线泄压蒸汽",
                new Vector3(18.55f, 5.00f, 8.4f),
                Quaternion.Euler(0f, -90f, 0f),
                new Color(0.78f, 0.74f, 0.66f, 0.075f),
                scale);
            CreateSteam(
                "北侧管线泄压蒸汽",
                new Vector3(7.6f, 5.15f, 17.10f),
                Quaternion.Euler(0f, 180f, 0f),
                new Color(0.68f, 0.80f, 0.86f, 0.075f),
                scale);
            CreateSteam(
                "南侧管线泄压蒸汽",
                new Vector3(-7.6f, 5.15f, -17.10f),
                Quaternion.identity,
                new Color(0.80f, 0.72f, 0.62f, 0.07f),
                scale);
        }

        private void CreateSteam(string name, Vector3 localPosition, Quaternion localRotation, Color color,
            float scale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            ParticleSystem particles = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 4.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
            main.startColor = color;
            main.maxParticles = Mathf.Max(8, Mathf.RoundToInt(24f * scale));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.018f;
            main.playOnAwake = false;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(2.4f * scale);

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.08f;

            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, 0.68f),
                    new Keyframe(0.35f, 1.15f),
                    new Keyframe(1f, 2.10f)));

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(CreateFadeGradient(0f, 0.12f, 0.55f, 0f));

            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.22f;
            noise.frequency = 0.30f;
            noise.scrollSpeed = 0.12f;
            noise.damping = true;

            ConfigureRenderer(particles, 0.11f);
            particles.Play();
        }

        private void ConfigureRenderer(ParticleSystem particles, float maxParticleSize)
        {
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            if (!renderer)
                return;
            renderer.sharedMaterial = _particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.maxParticleSize = maxParticleSize;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = 2f;
        }

        private static Gradient CreateFadeGradient(float startAlpha, float inPoint, float outPoint, float endAlpha)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(startAlpha, 0f),
                    new GradientAlphaKey(1f, inPoint),
                    new GradientAlphaKey(1f, outPoint),
                    new GradientAlphaKey(endAlpha, 1f)
                });
            return gradient;
        }

    }
}
