using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BreachProtocol
{
    /// <summary>把画质档位换算成渲染和特效预算，界面与运行时共用同一套参数。</summary>
    public sealed class GraphicsQualityProfile
    {
        public GraphicsPreset Preset;
        public bool BloomEnabled;
        public float BloomIntensity;
        public int BloomDivisor;
        public int BloomIterations;
        public float BloomThreshold;
        public bool AoEnabled;
        public float AoStrength;
        public float AoRadius;
        public float Vignette;
        public float VignetteWidth;
        public float RenderScale;
        public float ParticleScale;
        public int ShadowDistance;
        public int PixelLightCount;

        // 三个档位都是固定配置，预先建好，避免每帧或每次取样都分配新对象。
        private static readonly GraphicsQualityProfile LowProfile = new GraphicsQualityProfile
        {
            Preset = GraphicsPreset.Low,
            BloomEnabled = false,
            BloomIntensity = 0f,
            BloomDivisor = 3,
            BloomIterations = 0,
            BloomThreshold = 1.04f,
            AoEnabled = false,
            AoStrength = 0f,
            AoRadius = 0f,
            Vignette = 0.16f,
            VignetteWidth = 0.82f,
            RenderScale = 0.85f,
            ParticleScale = 0.55f,
            ShadowDistance = 44,
            PixelLightCount = 4
        };

        private static readonly GraphicsQualityProfile MediumProfile = new GraphicsQualityProfile
        {
            Preset = GraphicsPreset.Medium,
            BloomEnabled = true,
            BloomIntensity = 0.16f,
            BloomDivisor = 4,
            BloomIterations = 1,
            BloomThreshold = 1.01f,
            AoEnabled = true,
            AoStrength = 0.30f,
            AoRadius = 2.1f,
            Vignette = 0.21f,
            VignetteWidth = 0.82f,
            RenderScale = 1f,
            ParticleScale = 0.78f,
            ShadowDistance = 60,
            PixelLightCount = 5
        };

        private static readonly GraphicsQualityProfile HighProfile = new GraphicsQualityProfile
        {
            Preset = GraphicsPreset.High,
            BloomEnabled = true,
            BloomIntensity = 0.26f,
            BloomDivisor = 3,
            BloomIterations = 2,
            BloomThreshold = 0.96f,
            AoEnabled = true,
            AoStrength = 0.54f,
            AoRadius = 2.6f,
            Vignette = 0.25f,
            VignetteWidth = 0.82f,
            RenderScale = 1.15f,
            ParticleScale = 1f,
            ShadowDistance = 76,
            PixelLightCount = 6
        };

        private struct EnvironmentBaseline
        {
            public bool Captured;
            public float ShadowDistance;
            public int MsaaSampleCount;
            public float RenderScale;
            public int MaxAdditionalLights;
            public bool AoActive;
            public float AoIntensity;
        }

        private static EnvironmentBaseline _baseline;

        public static GraphicsQualityProfile For(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low:
                    return LowProfile;
                case GraphicsPreset.Medium:
                    return MediumProfile;
                default:
                    return HighProfile;
            }
        }

        public static GraphicsPreset ResolveCurrent()
        {
            BreachGame game = BreachGame.Instance;
            return game != null && game.Settings != null ? game.Settings.GraphicsQuality : GraphicsPreset.High;
        }

        public static GraphicsQualityProfile Current => For(ResolveCurrent());

        public static void ApplyEnvironment(GraphicsPreset preset)
        {
            GraphicsQualityProfile profile = For(preset);
            QualitySettings.pixelLightCount = profile.PixelLightCount;
            QualitySettings.shadowDistance = profile.ShadowDistance;
            UniversalRenderPipelineAsset urp = ResolveUrpAsset();
            if (urp)
            {
                CaptureBaseline(urp);
                urp.shadowDistance = profile.ShadowDistance;
                // 相机固定使用 SMAA，URP 的 MSAA 保持为 1，避免两套抗锯齿叠加。
                urp.msaaSampleCount = 1;
                urp.renderScale = profile.RenderScale;
                // URP 14 不读取 QualitySettings.pixelLightCount，必须同步管线资产的逐对象点光上限。
                urp.maxAdditionalLightsCount = profile.PixelLightCount;
                ApplyAmbientOcclusion(urp, profile);
            }
        }

        /// <summary>恢复首次应用画质前记录下来的 URP 资产参数，避免编辑器运行时把共享资产改脏。</summary>
        public static void RestoreEnvironmentBaseline()
        {
            if (!_baseline.Captured)
                return;
            UniversalRenderPipelineAsset urp = ResolveUrpAsset();
            if (!urp)
                return;
            urp.shadowDistance = _baseline.ShadowDistance;
            urp.msaaSampleCount = _baseline.MsaaSampleCount;
            urp.renderScale = _baseline.RenderScale;
            urp.maxAdditionalLightsCount = _baseline.MaxAdditionalLights;
            if (TryGetAmbientOcclusionFeature(urp, out ScriptableRendererFeature feature))
            {
                feature.SetActive(_baseline.AoActive);
                WriteAoIntensity(feature, _baseline.AoIntensity);
            }
            _baseline.Captured = false;
        }

        private static UniversalRenderPipelineAsset ResolveUrpAsset()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            if (!pipeline)
                pipeline = GraphicsSettings.defaultRenderPipeline;
            return pipeline as UniversalRenderPipelineAsset;
        }

        private static void CaptureBaseline(UniversalRenderPipelineAsset urp)
        {
            if (_baseline.Captured)
                return;
            _baseline.Captured = true;
            _baseline.ShadowDistance = urp.shadowDistance;
            _baseline.MsaaSampleCount = urp.msaaSampleCount;
            _baseline.RenderScale = urp.renderScale;
            _baseline.MaxAdditionalLights = urp.maxAdditionalLightsCount;
            if (TryGetAmbientOcclusionFeature(urp, out ScriptableRendererFeature feature))
            {
                _baseline.AoActive = feature.isActive;
                _baseline.AoIntensity = ReadAoIntensity(feature);
            }
        }

        private static void ApplyAmbientOcclusion(UniversalRenderPipelineAsset urp, GraphicsQualityProfile profile)
        {
            if (!TryGetAmbientOcclusionFeature(urp, out ScriptableRendererFeature feature))
                return;
            feature.SetActive(profile.AoEnabled);
            if (!profile.AoEnabled)
                return;
            // 降低暗角式遮蔽，保留接触阴影但不把墙角和柱后压成死黑。
            float intensity = Mathf.Lerp(0.62f, 1.02f, Mathf.InverseLerp(0.30f, 0.54f, profile.AoStrength));
            WriteAoIntensity(feature, intensity);
        }

        private static bool TryGetAmbientOcclusionFeature(UniversalRenderPipelineAsset urp,
            out ScriptableRendererFeature feature)
        {
            feature = null;
            if (!urp)
                return false;
            FieldInfo listField = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (listField == null || !(listField.GetValue(urp) is ScriptableRendererData[] dataList))
                return false;
            for (int i = 0; i < dataList.Length; i++)
            {
                ScriptableRendererData data = dataList[i];
                if (!data)
                    continue;
                List<ScriptableRendererFeature> features = data.rendererFeatures;
                if (features == null)
                    continue;
                for (int j = 0; j < features.Count; j++)
                {
                    ScriptableRendererFeature candidate = features[j];
                    if (candidate && candidate.GetType().Name == "ScreenSpaceAmbientOcclusion")
                    {
                        feature = candidate;
                        return true;
                    }
                }
            }
            return false;
        }

        private static float ReadAoIntensity(ScriptableRendererFeature feature)
        {
            if (!feature)
                return 0f;
            FieldInfo settingsField = feature.GetType().GetField("m_Settings",
                BindingFlags.Instance | BindingFlags.NonPublic);
            object settings = settingsField != null ? settingsField.GetValue(feature) : null;
            if (settings == null)
                return 0f;
            FieldInfo intensityField = settings.GetType().GetField("Intensity",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return intensityField != null && intensityField.GetValue(settings) is float value ? value : 0f;
        }

        private static void WriteAoIntensity(ScriptableRendererFeature feature, float intensity)
        {
            if (!feature)
                return;
            FieldInfo settingsField = feature.GetType().GetField("m_Settings",
                BindingFlags.Instance | BindingFlags.NonPublic);
            object settings = settingsField != null ? settingsField.GetValue(feature) : null;
            if (settings == null)
                return;
            FieldInfo intensityField = settings.GetType().GetField("Intensity",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (intensityField != null)
                intensityField.SetValue(settings, intensity);
        }
    }
}
