using System.Linq;
using NUnit.Framework;
using BreachProtocol.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class GraphicsQualityEditModeTests
    {
        [Test]
        public void 画质档位默认高画质并校正非法值()
        {
            GameSettings settings = new GameSettings();
            Assert.That(settings.GraphicsQuality, Is.EqualTo(GraphicsPreset.High));

            settings.GraphicsQuality = (GraphicsPreset)99;
            settings.Sanitize();
            Assert.That(settings.GraphicsQuality, Is.EqualTo(GraphicsPreset.High));

            settings.GraphicsQuality = (GraphicsPreset)(-3);
            settings.Sanitize();
            Assert.That(settings.GraphicsQuality, Is.EqualTo(GraphicsPreset.High));
        }

        [Test]
        public void 三档画质在泛光遮蔽粒子和阴影上形成可感知差异()
        {
            GraphicsQualityProfile low = GraphicsQualityProfile.For(GraphicsPreset.Low);
            GraphicsQualityProfile medium = GraphicsQualityProfile.For(GraphicsPreset.Medium);
            GraphicsQualityProfile high = GraphicsQualityProfile.For(GraphicsPreset.High);

            Assert.That(low.BloomEnabled, Is.False);
            Assert.That(low.AoEnabled, Is.False);
            Assert.That(medium.BloomEnabled, Is.True);
            Assert.That(medium.AoEnabled, Is.True);
            Assert.That(high.BloomEnabled, Is.True);
            Assert.That(high.AoEnabled, Is.True);
            Assert.That(low.ParticleScale, Is.LessThan(medium.ParticleScale));
            Assert.That(medium.ParticleScale, Is.LessThan(high.ParticleScale));
            Assert.That(low.ShadowDistance, Is.LessThan(medium.ShadowDistance));
            Assert.That(medium.ShadowDistance, Is.LessThan(high.ShadowDistance));
            Assert.That(low.PixelLightCount, Is.LessThan(high.PixelLightCount));
            Assert.That(low.BloomIntensity, Is.EqualTo(0f));
            Assert.That(high.BloomIntensity, Is.GreaterThan(medium.BloomIntensity));
            Assert.That(high.AoStrength, Is.GreaterThan(medium.AoStrength));
            Assert.That(low.RenderScale, Is.LessThan(medium.RenderScale));
            Assert.That(medium.RenderScale, Is.LessThan(high.RenderScale));
        }

        [Test]
        public void 画质档位标签说明和循环顺序完整()
        {
            Assert.That(GameSettings.GraphicsQualityLabel(GraphicsPreset.Low), Does.Contain("低"));
            Assert.That(GameSettings.GraphicsQualityLabel(GraphicsPreset.Medium), Does.Contain("中"));
            Assert.That(GameSettings.GraphicsQualityLabel(GraphicsPreset.High), Does.Contain("高"));
            Assert.That(GameSettings.GraphicsQualitySummary(GraphicsPreset.Low), Does.Contain("帧率"));
            Assert.That(GameSettings.GraphicsQualitySummary(GraphicsPreset.Medium), Does.Contain("兼顾"));
            Assert.That(GameSettings.GraphicsQualitySummary(GraphicsPreset.High), Does.Contain("画面"));
            Assert.That(GameSettings.NextGraphicsQuality(GraphicsPreset.Low), Is.EqualTo(GraphicsPreset.Medium));
            Assert.That(GameSettings.NextGraphicsQuality(GraphicsPreset.Medium), Is.EqualTo(GraphicsPreset.High));
            Assert.That(GameSettings.NextGraphicsQuality(GraphicsPreset.High), Is.EqualTo(GraphicsPreset.Low));
        }

        [Test]
        public void 画质设置可以保存并重新读取()
        {
            const string qualityKey = "bp.graphicsQuality";
            const string sensitivityKey = "bp.mouseSensitivity";
            const string fovKey = "bp.horizontalFov";
            const string volumeKey = "bp.masterVolume";
            const string shakeKey = "bp.cameraShake";
            const string widthKey = "bp.resolutionWidth";
            const string heightKey = "bp.resolutionHeight";
            float sensitivity = PlayerPrefs.GetFloat(sensitivityKey, 0.12f);
            float fov = PlayerPrefs.GetFloat(fovKey, GameRules.BaseHorizontalFov);
            float volume = PlayerPrefs.GetFloat(volumeKey, 1f);
            int shake = PlayerPrefs.GetInt(shakeKey, 1);
            int width = PlayerPrefs.GetInt(widthKey, 1920);
            int height = PlayerPrefs.GetInt(heightKey, 1080);
            int quality = PlayerPrefs.GetInt(qualityKey, (int)GraphicsPreset.High);
            bool hasSensitivity = PlayerPrefs.HasKey(sensitivityKey);
            bool hasFov = PlayerPrefs.HasKey(fovKey);
            bool hasVolume = PlayerPrefs.HasKey(volumeKey);
            bool hasShake = PlayerPrefs.HasKey(shakeKey);
            bool hasWidth = PlayerPrefs.HasKey(widthKey);
            bool hasHeight = PlayerPrefs.HasKey(heightKey);
            bool hasQuality = PlayerPrefs.HasKey(qualityKey);
            try
            {
                PlayerPrefs.DeleteKey(qualityKey);
                GameSettings saved = new GameSettings { GraphicsQuality = GraphicsPreset.Medium };
                saved.Save();
                GameSettings loaded = GameSettings.Load();
                Assert.That(loaded.GraphicsQuality, Is.EqualTo(GraphicsPreset.Medium));
            }
            finally
            {
                恢复浮点设置(sensitivityKey, sensitivity, hasSensitivity);
                恢复浮点设置(fovKey, fov, hasFov);
                恢复浮点设置(volumeKey, volume, hasVolume);
                恢复整数设置(shakeKey, shake, hasShake);
                恢复整数设置(widthKey, width, hasWidth);
                恢复整数设置(heightKey, height, hasHeight);
                恢复整数设置(qualityKey, quality, hasQuality);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void 画质档位应用会改变阴影与像素灯光预算()
        {
            int previousLights = QualitySettings.pixelLightCount;
            float previousShadowDistance = QualitySettings.shadowDistance;
            try
            {
                GraphicsQualityProfile.ApplyEnvironment(GraphicsPreset.Low);
                Assert.That(QualitySettings.pixelLightCount, Is.EqualTo(4));
                Assert.That(QualitySettings.shadowDistance, Is.EqualTo(44f).Within(0.01f));

                GraphicsQualityProfile.ApplyEnvironment(GraphicsPreset.High);
                Assert.That(QualitySettings.pixelLightCount, Is.EqualTo(6));
                Assert.That(QualitySettings.shadowDistance, Is.EqualTo(76f).Within(0.01f));
            }
            finally
            {
                GraphicsQualityProfile.RestoreEnvironmentBaseline();
                QualitySettings.pixelLightCount = previousLights;
                QualitySettings.shadowDistance = previousShadowDistance;
            }
        }

        [Test]
        public void 画质配置复用且低高画质真实切换遮蔽渲染比例与点光上限()
        {
            Assert.That(ReferenceEquals(GraphicsQualityProfile.For(GraphicsPreset.High),
                GraphicsQualityProfile.For(GraphicsPreset.High)), Is.True, "每帧查询不应重复分配配置对象");
            UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Assert.That(urp, Is.Not.Null, "当前渲染管线应为 URP");
            UniversalRendererData rendererData =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/BreachURP_Renderer.asset");
            Assert.That(rendererData, Is.Not.Null);
            ScriptableRendererFeature ao = rendererData.rendererFeatures.FirstOrDefault(
                feature => feature && feature.GetType().Name == "ScreenSpaceAmbientOcclusion");
            Assert.That(ao, Is.Not.Null, "URP 渲染器应包含 SSAO");
            int previousLights = QualitySettings.pixelLightCount;
            float previousShadowDistance = QualitySettings.shadowDistance;
            try
            {
                GraphicsQualityProfile.RestoreEnvironmentBaseline();
                GraphicsQualityProfile.ApplyEnvironment(GraphicsPreset.Low);
                Assert.That(urp.msaaSampleCount, Is.EqualTo(1), "相机固定 SMAA，不应叠加 MSAA");
                Assert.That(urp.renderScale, Is.EqualTo(0.85f).Within(0.001f));
                Assert.That(urp.maxAdditionalLightsCount, Is.EqualTo(4));
                Assert.That(ao.isActive, Is.False, "低画质应关闭 SSAO");

                GraphicsQualityProfile.ApplyEnvironment(GraphicsPreset.High);
                Assert.That(urp.renderScale, Is.EqualTo(1.15f).Within(0.001f));
                Assert.That(urp.maxAdditionalLightsCount, Is.EqualTo(6));
                Assert.That(ao.isActive, Is.True, "高画质应启用 SSAO");
            }
            finally
            {
                GraphicsQualityProfile.RestoreEnvironmentBaseline();
                QualitySettings.pixelLightCount = previousLights;
                QualitySettings.shadowDistance = previousShadowDistance;
            }
        }

        private static void 恢复浮点设置(string key, float value, bool existed)
        {
            if (existed)
                PlayerPrefs.SetFloat(key, value);
            else
                PlayerPrefs.DeleteKey(key);
        }

        private static void 恢复整数设置(string key, int value, bool existed)
        {
            if (existed)
                PlayerPrefs.SetInt(key, value);
            else
                PlayerPrefs.DeleteKey(key);
        }
    }
}
