using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BreachProtocol.EditorTools
{
    /// <summary>创建并绑定项目使用的 URP 管线资产，保证编辑器与构建使用同一套渲染配置。</summary>
    public static class BreachUrpSetup
    {
        private const string SettingsFolder = "Assets/Settings";
        private const string PipelinePath = SettingsFolder + "/BreachURP.asset";
        private const string RendererPath = SettingsFolder + "/BreachURP_Renderer.asset";
        private const string LitMaterialFolder = "Assets/Resources/Rendering";
        private const string LitMaterialPath = LitMaterialFolder + "/UrpLit.mat";

        [MenuItem("破阵协议/渲染/创建并绑定 URP 管线")]
        public static void CreateAndAssign()
        {
            Directory.CreateDirectory(SettingsFolder);
            Directory.CreateDirectory(LitMaterialFolder);

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (!pipeline)
            {
                pipeline = UniversalRenderPipelineAsset.Create();
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
                pipeline.LoadBuiltinRendererData();

                const string temporaryRenderer = "Assets/UniversalRenderer.asset";
                if (File.Exists(temporaryRenderer))
                    AssetDatabase.MoveAsset(temporaryRenderer, RendererPath);
            }

            if (!pipeline)
                throw new InvalidOperationException("无法创建 URP 管线资产");

            pipeline.supportsCameraDepthTexture = true;
            pipeline.supportsCameraOpaqueTexture = true;
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            pipeline.renderScale = 1f;
            pipeline.shadowDistance = 76f;
            pipeline.shadowCascadeCount = 4;
            pipeline.maxAdditionalLightsCount = 6;
            pipeline.colorGradingMode = ColorGradingMode.HighDynamicRange;
            pipeline.colorGradingLutSize = 32;
            pipeline.useSRPBatcher = true;
            pipeline.supportsDynamicBatching = false;
            SerializedObject serializedPipeline = new SerializedObject(pipeline);
            SetSerializedBool(serializedPipeline, "m_SoftShadowsSupported", true);
            SetSerializedBool(serializedPipeline, "m_ReflectionProbeBlending", true);
            SetSerializedBool(serializedPipeline, "m_ReflectionProbeBoxProjection", true);
            SetSerializedBool(serializedPipeline, "m_MixedLightingSupported", true);
            SetSerializedBool(serializedPipeline, "m_SupportsLightCookies", true);
            serializedPipeline.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData)
            {
                EnsureAmbientOcclusion(rendererData);
                EditorUtility.SetDirty(rendererData);
            }

            EnsureUrpLitMaterial();
            AssignPipeline(pipeline);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("URP 管线已创建并绑定：" + PipelinePath);
        }

        private static void AssignPipeline(RenderPipelineAsset pipeline)
        {
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        private static void EnsureUrpLitMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath))
                return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                throw new InvalidOperationException("找不到 URP Lit 着色器，请确认 URP 包已导入");
            Material material = new Material(shader) { name = "URP Lit 构建保留材质" };
            AssetDatabase.CreateAsset(material, LitMaterialPath);
        }

        private static void EnsureAmbientOcclusion(UniversalRendererData rendererData)
        {
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                ScriptableRendererFeature existing = rendererData.rendererFeatures[i];
                if (existing && existing.GetType().Name == "ScreenSpaceAmbientOcclusion")
                    return;
            }

            Type featureType = typeof(UniversalRendererData).Assembly.GetType(
                "UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (featureType == null)
                return;

            ScriptableRendererFeature feature =
                ScriptableObject.CreateInstance(featureType) as ScriptableRendererFeature;
            if (!feature)
                return;
            feature.name = "屏幕空间环境遮蔽";
            feature.Create();

            FieldInfo settingsField = featureType.GetField("m_Settings",
                BindingFlags.Instance | BindingFlags.NonPublic);
            object settings = settingsField != null ? settingsField.GetValue(feature) : null;
            if (settings != null)
            {
                SetField(settings, "Intensity", 1.55f);
                SetField(settings, "DirectLightingStrength", 0.18f);
                SetField(settings, "Radius", 0.32f);
                SetField(settings, "Falloff", 55f);
                SetField(settings, "Downsample", true);
                SetField(settings, "AfterOpaque", false);
                SetEnumField(settings, "Source", "DepthNormals");
                SetEnumField(settings, "NormalSamples", "Medium");
                SetEnumField(settings, "Samples", "Medium");
                SetEnumField(settings, "BlurQuality", "High");
            }

            AssetDatabase.AddObjectToAsset(feature, rendererData);
            rendererData.rendererFeatures.Add(feature);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
                field.SetValue(target, value);
        }

        private static void SetSerializedBool(SerializedObject serializedObject, string name, bool value)
        {
            SerializedProperty property = serializedObject.FindProperty(name);
            if (property != null)
                property.boolValue = value;
        }

        private static void SetEnumField(object target, string name, string value)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null && field.FieldType.IsEnum)
                field.SetValue(target, Enum.Parse(field.FieldType, value));
        }
    }
}
