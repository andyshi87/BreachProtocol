using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreachProtocol
{
    public static class WorldFactory
    {
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<PrimitiveType, Mesh> Meshes = new Dictionary<PrimitiveType, Mesh>();

        public static Material Material(Color color, float metallic = 0f, float smoothness = 0.2f)
        {
            string key = "solid_" + color.r.ToString("F2") + "_" + color.g.ToString("F2") + "_" + color.b.ToString("F2") + "_" +
                         metallic.ToString("F2") + "_" + smoothness.ToString("F2");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Shader shader = FindLitShader();
            Material material = new Material(shader);
            material.enableInstancing = true;
            ConfigureOpaqueLit(material, color, metallic, smoothness);
            // 只有明显超过 1 的高亮色才视为发光色。亮色金属保持普通受光，不再自动开启自发光。
            if (color.maxColorComponent > 1.1f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 0.45f);
            }
            Materials[key] = material;
            return material;
        }

        public static Material Glow(Color color, float intensity = 1.6f)
        {
            string key = "glow_" + color.r.ToString("F2") + "_" + color.g.ToString("F2") + "_" + color.b.ToString("F2") + "_" +
                         intensity.ToString("F2");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Material material = new Material(FindLitShader());
            material.enableInstancing = true;
            ConfigureOpaqueLit(material, color, 0.1f, 0.55f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
            Materials[key] = material;
            return material;
        }

        public static Material Industrial(string textureResourcePath, Color color, float tiling, float metallic,
            float smoothness, float detailStrength = 0.9f, Color? emission = null, float emissionDetail = 0f,
            float normalStrength = 0.55f)
        {
            Color emissionColor = emission ?? Color.black;
            string key = "industrial_" + textureResourcePath + "_" + color.r.ToString("F2") + "_" +
                         color.g.ToString("F2") + "_" + color.b.ToString("F2") + "_" + tiling.ToString("F3") + "_" +
                         metallic.ToString("F2") + "_" + smoothness.ToString("F2") + "_" + detailStrength.ToString("F2") +
                         "_" + emissionColor.r.ToString("F2") + "_" + emissionColor.g.ToString("F2") + "_" +
                         emissionColor.b.ToString("F2") + "_" + emissionDetail.ToString("F2") + "_" +
                         normalStrength.ToString("F2");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Shader shader = Resources.Load<Shader>("Shaders/BreachSurface");
            if (!shader)
                shader = FindLitShader();
            Material material = new Material(shader) { color = color };
            material.enableInstancing = true;
            Texture2D texture = Resources.Load<Texture2D>(textureResourcePath);
            if (texture)
                material.mainTexture = texture;
            Texture2D normalTexture = Resources.Load<Texture2D>(textureResourcePath + "_Normal");
            if (normalTexture && material.HasProperty("_NormalMap"))
            {
                material.SetTexture("_NormalMap", normalTexture);
                material.SetFloat("_NormalStrength", normalTexture ? normalStrength : 0f);
            }
            else if (material.HasProperty("_NormalStrength"))
            {
                material.SetFloat("_NormalStrength", 0f);
            }
            material.SetColor("_Color", color);
            material.SetFloat("_Tiling", tiling);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_DetailStrength", detailStrength);
            material.SetColor("_EmissionColor", emissionColor);
            material.SetFloat("_EmissionDetail", emissionDetail);
            if (emissionColor.maxColorComponent > 0.001f)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            Materials[key] = material;
            return material;
        }

        public static Material Textured(string textureResourcePath, Color color, float metallic = 0.3f,
            float smoothness = 0.4f, float textureScale = 1f, float normalStrength = 0.55f)
        {
            string key = "textured_" + textureResourcePath + "_" + color.r.ToString("F2") + "_" +
                         color.g.ToString("F2") + "_" + color.b.ToString("F2") + "_" + metallic.ToString("F2") +
                         "_" + smoothness.ToString("F2") + "_" + textureScale.ToString("F2") + "_" +
                         normalStrength.ToString("F2");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Material material = new Material(FindLitShader());
            material.enableInstancing = true;
            ConfigureOpaqueLit(material, color, metallic, smoothness);
            Texture2D texture = Resources.Load<Texture2D>(textureResourcePath);
            if (texture)
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", new Vector2(textureScale, textureScale));
            }
            Texture2D normalTexture = Resources.Load<Texture2D>(textureResourcePath + "_Normal");
            if (normalTexture && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normalTexture);
                material.SetFloat("_BumpScale", normalStrength);
                material.EnableKeyword("_NORMALMAP");
            }
            Materials[key] = material;
            return material;
        }

        public static Material TexturedPbr(string textureResourcePath, Color tint, float metallic, float smoothness,
            float normalStrength, bool useMra)
        {
            string key = "pbr_" + textureResourcePath + "_" + tint.r.ToString("F2") + "_" +
                         tint.g.ToString("F2") + "_" + tint.b.ToString("F2") + "_" +
                         metallic.ToString("F2") + "_" + smoothness.ToString("F2") + "_" +
                         normalStrength.ToString("F2") + "_" + (useMra ? "1" : "0");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Material material = new Material(FindLitShader());
            material.enableInstancing = true;
            ConfigureOpaqueLit(material, tint, metallic, smoothness);
            Texture2D texture = Resources.Load<Texture2D>(textureResourcePath);
            if (texture)
            {
                material.mainTexture = texture;
                material.SetTexture("_BaseMap", texture);
            }
            Texture2D normalTexture = Resources.Load<Texture2D>(textureResourcePath + "_Normal");
            if (normalTexture && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normalTexture);
                material.SetFloat("_BumpScale", normalStrength);
                material.EnableKeyword("_NORMALMAP");
            }
            if (useMra)
            {
                Texture2D mra = Resources.Load<Texture2D>(textureResourcePath + "_MRA");
                if (mra)
                {
                    material.SetTexture("_MetallicGlossMap", mra);
                    material.SetTexture("_OcclusionMap", mra);
                    material.SetFloat("_Metallic", 1f);
                    material.SetFloat("_Smoothness", 1f);
                    material.SetFloat("_SmoothnessTextureChannel", 0f);
                    material.SetFloat("_OcclusionStrength", 1f);
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    material.EnableKeyword("_OCCLUSIONMAP");
                }
            }
            Materials[key] = material;
            return material;
        }

        public static Material Transparent(Color color, float alpha, float emission = 0.35f)
        {
            string key = "clear_" + color.r.ToString("F2") + "_" + color.g.ToString("F2") + "_" + color.b.ToString("F2") + "_" +
                         alpha.ToString("F2") + "_" + emission.ToString("F2");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Material material = new Material(FindLitShader());
            material.enableInstancing = true;
            ConfigureTransparentLit(material,
                new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha)), 0.35f, 0);
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            Materials[key] = material;
            return material;
        }

        public static Material Decal(string textureResourcePath, Color tint, float emission = 0.18f)
        {
            string key = "decal_" + textureResourcePath + "_" + tint.r.ToString("F2") + "_" +
                         tint.g.ToString("F2") + "_" + tint.b.ToString("F2") + "_" + emission.ToString("F2");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Material material = new Material(FindLitShader()) { enableInstancing = true };
            ConfigureTransparentLit(material, new Color(tint.r, tint.g, tint.b, 1f), 0.08f, 20);
            material.SetFloat("_Cull", 0f);
            Texture2D texture = Resources.Load<Texture2D>(textureResourcePath);
            if (texture)
                material.SetTexture("_BaseMap", texture);
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", tint * emission);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            Materials[key] = material;
            return material;
        }

        public static Material Screen(string textureResourcePath, float emission = 0.48f)
        {
            string key = "screen_" + textureResourcePath + "_" + emission.ToString("F2");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Material material = new Material(FindLitShader()) { enableInstancing = true };
            ConfigureOpaqueLit(material, Color.white, 0f, 0.32f);
            Texture2D texture = Resources.Load<Texture2D>(textureResourcePath);
            if (texture)
            {
                material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_EmissionMap"))
                    material.SetTexture("_EmissionMap", texture);
            }
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.86f, 0.94f, 1f) * emission);
            Materials[key] = material;
            return material;
        }

        public static Material WetSurface(string textureResourcePath, Color color, float alpha, float smoothness)
        {
            string key = "wet_" + textureResourcePath + "_" + color.r.ToString("F2") + "_" +
                         color.g.ToString("F2") + "_" + color.b.ToString("F2") + "_" +
                         alpha.ToString("F2") + "_" + smoothness.ToString("F2");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Material material = new Material(FindLitShader()) { enableInstancing = true };
            ConfigureTransparentLit(material,
                new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha)), smoothness, -10);
            material.SetFloat("_Metallic", 0.18f);
            Texture2D texture = Resources.Load<Texture2D>(textureResourcePath);
            if (texture)
                material.SetTexture("_BaseMap", texture);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 0.035f);
            Materials[key] = material;
            return material;
        }

        public static Material LightShaft(string textureResourcePath, Color color, float alpha)
        {
            string key = "shaft_" + textureResourcePath + "_" + color.r.ToString("F2") + "_" +
                         color.g.ToString("F2") + "_" + color.b.ToString("F2") + "_" + alpha.ToString("F2");
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;

            Shader shader = Shader.Find("Sprites/Default");
            if (!shader)
                shader = FindLitShader();
            Material material = new Material(shader)
            {
                color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha)),
                enableInstancing = true
            };
            Texture2D texture = Resources.Load<Texture2D>(textureResourcePath);
            if (texture)
                material.mainTexture = texture;
            material.renderQueue = (int)RenderQueue.Transparent + 40;
            Materials[key] = material;
            return material;
        }

        public static Material Unlit()
        {
            const string key = "unlit_vertex";
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;
            Shader shader = Shader.Find("Sprites/Default");
            if (!shader)
                shader = Shader.Find("Particles/Standard Unlit");
            if (!shader)
                shader = FindLitShader();
            Material material = new Material(shader);
            Materials[key] = material;
            return material;
        }

        /// <summary>可读的蓝黑镜片：保留高光与轻微自发光，避免第一人称补光下变成纯黑或白盘。</summary>
        public static Material LensGlass()
        {
            const string key = "lens_glass_blue_v1";
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;
            Material material = new Material(FindLitShader()) { enableInstancing = true };
            ConfigureOpaqueLit(material, new Color(0.035f, 0.12f, 0.22f, 1f), 0.08f, 0.88f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.03f, 0.22f, 0.38f) * 0.55f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetFloat("_SpecularHighlights", 1f);
            material.SetFloat("_EnvironmentReflections", 1f);
            material.SetFloat("_Cull", 0f);
            material.name = "MW67_LensGlass";
            Materials[key] = material;
            return material;
        }

        /// <summary>R-7 开镜镜片：只保留很淡的冷色镀膜，不挡准星前方的敌人。</summary>
        public static Material R7ClearScopeGlass()
        {
            const string key = "r7_clear_scope_glass_v1";
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;
            Material material = new Material(FindLitShader()) { enableInstancing = true };
            ConfigureTransparentLit(material, new Color(0.18f, 0.55f, 0.74f, 0.07f), 0.10f, 4);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            if (material.HasProperty("_GlossyReflections"))
                material.SetFloat("_GlossyReflections", 0f);
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.name = "MW67_R7ClearScopeGlass";
            Materials[key] = material;
            return material;
        }

        /// <summary>供闪光和火星粒子复用的软边透明材质，避免每个弹着点生成不透明几何体。</summary>
        public static Material SoftParticle()
        {
            const string key = "soft_particle";
            if (Materials.TryGetValue(key, out Material cached) && cached)
                return cached;
            Shader shader = Shader.Find("Sprites/Default");
            if (!shader)
                shader = Shader.Find("Particles/Standard Unlit");
            if (!shader)
                shader = FindLitShader();
            Material material = new Material(shader)
            {
                color = Color.white,
                mainTexture = Resources.Load<Texture2D>("Art/Fx/SoftParticle")
            };
            material.renderQueue = (int)RenderQueue.Transparent + 20;
            Materials[key] = material;
            return material;
        }

        private static void ConfigureOpaqueLit(Material material, Color color, float metallic, float smoothness)
        {
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)BlendMode.Zero);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_Cull", 2f);
            material.renderQueue = (int)RenderQueue.Geometry;
        }

        private static void ConfigureTransparentLit(Material material, Color color, float smoothness, int queueOffset)
        {
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_BlendModePreserveSpecular", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 2f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHAMODULATE_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        }

        private static Shader FindLitShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                shader = Shader.Find("Standard");
            if (!shader)
                shader = Shader.Find("Legacy Shaders/Diffuse");
            if (!shader)
                shader = Shader.Find("Sprites/Default");
            return shader;
        }

        public static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Color color,
            int layer = Layers.World, bool isStatic = true)
        {
            GameObject go = CreatePrimitive(PrimitiveType.Cube, name, parent, position, scale, color, layer, isStatic);
            return go;
        }

        public static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material,
            int layer = Layers.World, bool isStatic = true)
        {
            return CreatePrimitive(PrimitiveType.Cube, name, parent, position, scale, material, layer, isStatic);
        }

        public static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Color color,
            float metallic, float smoothness, int layer = Layers.World, bool isStatic = true)
        {
            return CreatePrimitive(PrimitiveType.Cube, name, parent, position, scale,
                Material(color, metallic, smoothness), layer, isStatic);
        }

        public static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Color color, int layer, bool isStatic)
        {
            return CreatePrimitive(type, name, parent, localPosition, localScale, Material(color), layer, isStatic);
        }

        public static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, int layer, bool isStatic)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.isStatic = isStatic;
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer && material)
                renderer.sharedMaterial = material;
            return go;
        }

        public static GameObject Visual(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, bool castShadows = false, Quaternion? localRotation = null,
            int layer = Layers.TriggerZone)
        {
            GameObject go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = GetMesh(type);
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            if (material)
                renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return go;
        }

        public static GameObject VisualCube(string name, Transform parent, Vector3 localPosition, Vector3 localScale,
            Material material, bool castShadows = false, Quaternion? localRotation = null,
            int layer = Layers.TriggerZone)
        {
            return Visual(PrimitiveType.Cube, name, parent, localPosition, localScale, material, castShadows,
                localRotation, layer);
        }

        public static GameObject VisualMesh(Mesh mesh, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, bool castShadows = false, Quaternion? localRotation = null,
            int layer = Layers.TriggerZone)
        {
            GameObject go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            if (material)
                renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return go;
        }

        public static GameObject BeveledBox(string name, Transform parent, Vector3 localPosition, Vector3 localScale,
            Material material, bool castShadows = false, Quaternion? localRotation = null,
            int layer = Layers.TriggerZone)
        {
            return VisualMesh(LowPolyMeshLibrary.BeveledCube, name, parent, localPosition, localScale, material,
                castShadows, localRotation, layer);
        }

        public static GameObject FacetedCylinder(string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, bool castShadows = false, Quaternion? localRotation = null,
            int layer = Layers.TriggerZone)
        {
            return VisualMesh(LowPolyMeshLibrary.FacetedCylinder, name, parent, localPosition, localScale, material,
                castShadows, localRotation, layer);
        }

        public static GameObject TaperedPrism(string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, bool castShadows = false, Quaternion? localRotation = null,
            int layer = Layers.TriggerZone)
        {
            return VisualMesh(LowPolyMeshLibrary.TaperedPrism, name, parent, localPosition, localScale, material,
                castShadows, localRotation, layer);
        }

        public static GameObject RoundedShell(string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, bool castShadows = false, Quaternion? localRotation = null,
            int layer = Layers.TriggerZone)
        {
            return VisualMesh(LowPolyMeshLibrary.RoundedShell, name, parent, localPosition, localScale, material,
                castShadows, localRotation, layer);
        }

        private static Mesh GetMesh(PrimitiveType type)
        {
            if (Meshes.TryGetValue(type, out Mesh cached) && cached)
                return cached;
            GameObject temp = GameObject.CreatePrimitive(type);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temp);
            Meshes[type] = mesh;
            return mesh;
        }

        public static void ClearMaterialCache()
        {
            foreach (KeyValuePair<string, Material> pair in Materials)
            {
                if (pair.Value)
                    Object.Destroy(pair.Value);
            }
            Materials.Clear();
        }
    }
}
