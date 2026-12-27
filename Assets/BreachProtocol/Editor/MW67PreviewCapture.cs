using System;
using System.IO;
using BreachProtocol;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreachProtocol.EditorTools
{
    /// <summary>用游戏运行时同一套材质映射生成 MW67 模型验收截图，不进入正式构建。</summary>
    public static class MW67PreviewCapture
    {
        private const string OutputRoot = "ArtSource/MW67Candidates/Adapted/previews";

        public static void Capture()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.48f, 0.51f, 0.58f);
            Camera camera = CreateCamera();
            CreateLight("主光", new Vector3(42f, -32f, 0f), 1.75f, new Color(1f, 0.94f, 0.86f));
            CreateLight("补光", new Vector3(18f, 142f, 0f), 0.90f, new Color(0.62f, 0.74f, 1f));
            string outputDirectory = Path.Combine(Directory.GetCurrentDirectory(), OutputRoot);
            Directory.CreateDirectory(outputDirectory);
            ModelTheme ember = Theme(0.52f, 0.16f, 0.07f, 1f, 0.46f, 0.08f, 0.15f, 0.055f, 0.035f);
            ModelTheme heavy = Theme(0.32f, 0.12f, 0.14f, 1f, 0.14f, 0.10f, 0.11f, 0.055f, 0.065f);
            ModelTheme frost = Theme(0.16f, 0.36f, 0.48f, 0.34f, 0.88f, 1f, 0.05f, 0.12f, 0.18f);
            ModelTheme shock = Theme(0.28f, 0.17f, 0.48f, 0.68f, 0.46f, 1f, 0.09f, 0.06f, 0.18f);
            ModelTheme boss = Theme(0.26f, 0.10f, 0.13f, 1f, 0.56f, 0.12f, 0.085f, 0.045f, 0.06f);
            ModelTheme breacher = Theme(0.30f, 0.11f, 0.11f, 1f, 0.58f, 0.14f, 0.085f, 0.048f, 0.052f);
            ModelTheme molten = Theme(0.34f, 0.075f, 0.055f, 1f, 0.24f, 0.055f, 0.10f, 0.032f, 0.020f);
            ModelTheme storm = Theme(0.20f, 0.24f, 0.32f, 0.42f, 0.86f, 1f, 0.07f, 0.10f, 0.15f);
            ModelTheme eclipse = Theme(0.15f, 0.09f, 0.30f, 0.62f, 0.42f, 1f, 0.045f, 0.035f, 0.10f);
            (string file, string resource, string name, ModelTheme theme)[] idleCases =
            {
                ("unity_assault_idle.png", "Models/mw67_enemy_assault", "MW67 突击兵", boss),
                ("unity_rifleman_idle.png", "Models/mw67_enemy_rifleman", "MW67 步枪兵", boss),
                ("unity_heavy_idle.png", "Models/mw67_enemy_heavy", "MW67 重装兵", heavy),
                ("unity_flame_idle.png", "Models/mw67_enemy_melee_flame", "MW67 炽刃", ember),
                ("unity_frost_idle.png", "Models/mw67_enemy_melee_frost", "MW67 霜甲重卫", frost),
                ("unity_shock_idle.png", "Models/mw67_enemy_melee_shock", "MW67 雷影双刃", shock),
                ("unity_standard_idle.png", "Models/mw67_boss_standard", "MW67 标准首领", boss),
                ("unity_breacher_idle.png", "Models/mw67_boss_breacher", "MW67 破城者", breacher),
                ("unity_molten_idle.png", "Models/mw67_boss_molten_overlord", "MW67 熔核主宰", molten),
                ("unity_storm_idle.png", "Models/mw67_boss_storm_marshal", "MW67 天穹执政官", storm),
                ("unity_eclipse_idle.png", "Models/mw67_boss_eclipse_warden", "MW67 星蚀典狱长", eclipse)
            };
            for (int i = 0; i < idleCases.Length; i++)
                CaptureOne(camera, outputDirectory, idleCases[i].file, idleCases[i].resource,
                    idleCases[i].name, idleCases[i].theme, "Idle", 0.5f);
            (string file, string resource, string name, ModelTheme theme)[] gripCases =
            {
                ("unity_assault_grip.png", "Models/mw67_enemy_assault", "MW67 突击兵握持", boss),
                ("unity_rifleman_grip.png", "Models/mw67_enemy_rifleman", "MW67 步枪兵握持", boss),
                ("unity_heavy_grip.png", "Models/mw67_enemy_heavy", "MW67 重装兵握持", heavy),
                ("unity_standard_grip.png", "Models/mw67_boss_standard", "MW67 标准首领握持", boss),
                ("unity_breacher_grip.png", "Models/mw67_boss_breacher", "MW67 破城者握持", breacher)
            };
            for (int i = 0; i < gripCases.Length; i++)
                CaptureGripCloseup(camera, outputDirectory, gripCases[i].file, gripCases[i].resource,
                    gripCases[i].name, gripCases[i].theme);

            (string key, string resource, string name, ModelTheme theme)[] meleeCases =
            {
                ("flame", "Models/mw67_enemy_melee_flame", "MW67 炽刃", ember),
                ("frost", "Models/mw67_enemy_melee_frost", "MW67 霜甲重卫", frost),
                ("shock", "Models/mw67_enemy_melee_shock", "MW67 雷影双刃", shock)
            };
            for (int i = 0; i < meleeCases.Length; i++)
            {
                CaptureOne(camera, outputDirectory, "unity_" + meleeCases[i].key + "_fire.png",
                    meleeCases[i].resource, meleeCases[i].name, meleeCases[i].theme, "Fire", 0.48f);
                CaptureOne(camera, outputDirectory, "unity_" + meleeCases[i].key + "_slash.png",
                    meleeCases[i].resource, meleeCases[i].name, meleeCases[i].theme, "Fire", 0.96f);
            }
        }

        /// <summary>同步验收所有远程与首领模型的近景、远景左手握持，不依赖播放循环。</summary>
        public static void ValidateGripReach()
        {
            (string resource, string name)[] cases =
            {
                ("Models/mw67_enemy_assault", "突击兵近景"),
                ("Models/mw67_enemy_assault_lod1", "突击兵远景"),
                ("Models/mw67_enemy_rifleman", "步枪兵近景"),
                ("Models/mw67_enemy_rifleman_lod1", "步枪兵远景"),
                ("Models/mw67_enemy_heavy", "重装兵近景"),
                ("Models/mw67_enemy_heavy_lod1", "重装兵远景"),
                ("Models/mw67_boss_standard", "标准首领近景"),
                ("Models/mw67_boss_standard_lod1", "标准首领远景"),
                ("Models/mw67_boss_breacher", "破城者近景"),
                ("Models/mw67_boss_breacher_lod1", "破城者远景"),
                ("Models/mw67_boss_molten_overlord", "熔核主宰近景"),
                ("Models/mw67_boss_molten_overlord_lod1", "熔核主宰远景"),
                ("Models/mw67_boss_storm_marshal", "天穹执政官近景"),
                ("Models/mw67_boss_storm_marshal_lod1", "天穹执政官远景"),
                ("Models/mw67_boss_eclipse_warden", "星蚀典狱长近景"),
                ("Models/mw67_boss_eclipse_warden_lod1", "星蚀典狱长远景")
            };
            ModelTheme theme = Theme(0.26f, 0.10f, 0.13f, 1f, 0.56f, 0.12f, 0.085f, 0.045f, 0.06f);
            (string clip, float time)[] samples =
            {
                ("Idle", 0.5f),
                ("Run", 0.25f),
                ("Run", 0.55f),
                ("Fire", 0.12f),
                ("Fire", 0.55f)
            };
            float worstDistance = 0f;
            float worstRatio = 0f;
            string worstDistanceLabel = string.Empty;
            string worstRatioLabel = string.Empty;
            for (int c = 0; c < cases.Length; c++)
            {
                GameObject instance = ModelLibrary.Spawn(cases[c].resource, null, cases[c].name,
                    Vector3.zero, Quaternion.identity, Vector3.one, 0, theme, true);
                if (!instance)
                    throw new InvalidOperationException("无法加载握持验收模型：" + cases[c].resource);
                Animation[] animations = instance.GetComponentsInChildren<Animation>(true);
                if (animations.Length == 0)
                    throw new InvalidOperationException(cases[c].name + " 缺少动画组件");
                float caseWorst = 0f;
                float caseRatio = 0f;
                for (int a = 0; a < animations.Length; a++)
                {
                    for (int s = 0; s < samples.Length; s++)
                    {
                        if (!SampleClip(new[] { animations[a] }, samples[s].clip, samples[s].time))
                            continue;
                        EnemyController.ApplyLeftHandGripIk(animations[a].transform);
                        Transform upper = FindDeepChild(animations[a].transform, "LeftArm");
                        Transform forearm = FindDeepChild(animations[a].transform, "LeftForeArm");
                        Transform hand = FindDeepChild(animations[a].transform, "LeftHand");
                        Transform grip = FindDeepChild(animations[a].transform, "Weapon_LeftHand_Grip_Joint");
                        if (!upper || !forearm || !hand || !grip)
                            throw new InvalidOperationException(cases[c].name + " 缺少左手握持骨骼");
                        float distance = Vector3.Distance(hand.position, grip.position);
                        float reach = Vector3.Distance(upper.position, forearm.position) +
                                      Vector3.Distance(forearm.position, hand.position);
                        float ratio = Vector3.Distance(upper.position, grip.position) /
                                      Mathf.Max(0.0001f, reach);
                        caseWorst = Mathf.Max(caseWorst, distance);
                        caseRatio = Mathf.Max(caseRatio, ratio);
                    }
                }
                Debug.Log("MW67_UNITY_GRIP " + cases[c].name + " 最大手部误差 " +
                          caseWorst.ToString("0.000") + " 米，最大可达比例 " + caseRatio.ToString("0.000"));
                if (caseWorst > worstDistance)
                {
                    worstDistance = caseWorst;
                    worstDistanceLabel = cases[c].name;
                }
                if (caseRatio > worstRatio)
                {
                    worstRatio = caseRatio;
                    worstRatioLabel = cases[c].name;
                }
                UnityEngine.Object.DestroyImmediate(instance);
            }
            Debug.Log("MW67_UNITY_GRIP_SUMMARY 最大手部误差 " + worstDistance.ToString("0.000") +
                      " 米（" + worstDistanceLabel + "），最大可达比例 " + worstRatio.ToString("0.000") +
                      "（" + worstRatioLabel + "）");
            if (worstDistance > 0.04f)
                throw new InvalidOperationException("左手没有贴到逐枪握点：" + worstDistanceLabel);
            if (worstRatio > 0.98f)
                throw new InvalidOperationException("左手握点超出可达范围：" + worstRatioLabel);
        }

        private static ModelTheme Theme(float armorR, float armorG, float armorB, float accentR,
            float accentG, float accentB, float fabricR, float fabricG, float fabricB)
        {
            return ModelTheme.Enemy(new Color(armorR, armorG, armorB), new Color(accentR, accentG, accentB),
                new Color(fabricR, fabricG, fabricB));
        }

        private static Camera CreateCamera()
        {
            GameObject cameraObject = new GameObject("MW67 验收相机");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.065f, 0.085f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 30f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            return camera;
        }

        private static void CreateLight(string name, Vector3 euler, float intensity, Color color)
        {
            GameObject lightObject = new GameObject(name);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(euler);
        }

        private static void CaptureOne(Camera camera, string outputDirectory, string fileName, string resourcePath,
            string objectName, ModelTheme theme, string clipName, float time)
        {
            GameObject instance = ModelLibrary.Spawn(resourcePath, null, objectName, Vector3.zero,
                Quaternion.identity, Vector3.one, 0, theme, true);
            if (!instance)
                throw new InvalidOperationException("无法加载 MW67 验收模型：" + resourcePath);
            Animation[] animations = instance.GetComponentsInChildren<Animation>(true);
            if (!SampleClip(animations, clipName, time))
                throw new InvalidOperationException(resourcePath + " 没有可采样动作：" + clipName);
            for (int i = 0; i < animations.Length; i++)
                EnemyController.ApplyLeftHandGripIk(animations[i].transform);
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException(resourcePath + " 没有可渲染网格");
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            Vector3 direction = new Vector3(1.9f, 0.55f, 4.5f).normalized;
            camera.transform.position = bounds.center + direction * (Mathf.Max(bounds.size.y, 1.5f) * 4.2f);
            camera.transform.LookAt(bounds.center + Vector3.up * 0.02f);
            camera.orthographicSize = bounds.extents.y * 1.22f + 0.12f;

            const int size = 768;
            RenderTexture renderTexture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32)
            {
                name = "MW67 验收渲染",
                antiAliasing = 4
            };
            camera.targetTexture = renderTexture;
            camera.Render();
            RenderTexture.active = renderTexture;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            texture.Apply();
            string path = Path.Combine(outputDirectory, fileName);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(instance);
            Debug.Log("MW67_UNITY_PREVIEW " + path);
        }

        private static void CaptureGripCloseup(Camera camera, string outputDirectory, string fileName,
            string resourcePath, string objectName, ModelTheme theme)
        {
            GameObject instance = ModelLibrary.Spawn(resourcePath, null, objectName, Vector3.zero,
                Quaternion.identity, Vector3.one, 0, theme, true);
            if (!instance)
                throw new InvalidOperationException("无法加载 MW67 握持验收模型：" + resourcePath);
            Animation[] animations = instance.GetComponentsInChildren<Animation>(true);
            if (!SampleClip(animations, "Idle", 0.5f))
                throw new InvalidOperationException(resourcePath + " 没有可采样的待机动作");
            for (int i = 0; i < animations.Length; i++)
                EnemyController.ApplyLeftHandGripIk(animations[i].transform);
            Transform gun = FindDeepChild(instance.transform, "MW67_Gun");
            Transform hand = FindDeepChild(instance.transform, "LeftHand");
            Transform forearm = FindDeepChild(instance.transform, "LeftForeArm");
            Transform grip = FindDeepChild(instance.transform, "Weapon_LeftHand_Grip_Joint");
            if (!gun || !hand || !forearm || !grip)
                throw new InvalidOperationException(resourcePath + " 缺少握持验收骨骼或枪械");
            Renderer[] gunRenderers = gun.GetComponentsInChildren<Renderer>(true);
            if (gunRenderers.Length == 0)
                throw new InvalidOperationException(resourcePath + " 的枪械没有渲染器");
            Bounds bounds = gunRenderers[0].bounds;
            for (int i = 1; i < gunRenderers.Length; i++)
                bounds.Encapsulate(gunRenderers[i].bounds);
            bounds.Encapsulate(hand.position);
            bounds.Encapsulate(forearm.position);
            bounds.Encapsulate(grip.position);
            Vector3 direction = new Vector3(1.55f, 0.35f, 3.8f).normalized;
            float distance = Mathf.Max(1.15f, bounds.size.magnitude * 2.25f);
            camera.transform.position = bounds.center + direction * distance;
            camera.transform.LookAt(bounds.center);
            camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x * 0.78f) * 1.45f + 0.10f;

            const int size = 768;
            RenderTexture renderTexture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32)
            {
                name = "MW67 握持验收渲染",
                antiAliasing = 4
            };
            camera.targetTexture = renderTexture;
            camera.Render();
            RenderTexture.active = renderTexture;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            texture.Apply();
            string path = Path.Combine(outputDirectory, fileName);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(instance);
            Debug.Log("MW67_UNITY_GRIP_PREVIEW " + path);
        }

        private static bool SampleClip(Animation[] animations, string clipName, float time)
        {
            for (int i = 0; i < animations.Length; i++)
            {
                foreach (AnimationState state in animations[i])
                {
                    if (state.name.IndexOf(clipName, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    state.clip.SampleAnimation(animations[i].gameObject, time);
                    return true;
                }
            }
            return false;
        }

        private static Transform FindDeepChild(Transform root, string childName)
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
                if (children[i].name == childName)
                    return children[i];
            return null;
        }
    }
}
