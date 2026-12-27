using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace BreachProtocol
{
    public struct ModelTheme
    {
        public Color Armor;
        public Color Accent;
        public Color Fabric;
        public Color Cover;
        public Color Lamp;

        public static ModelTheme PlayerWeapon()
        {
            return new ModelTheme
            {
                Armor = new Color(0.19f, 0.23f, 0.28f),
                Accent = new Color(0.82f, 0.34f, 0.12f),
                Fabric = new Color(0.10f, 0.11f, 0.13f),
                Cover = new Color(0.20f, 0.25f, 0.33f),
                Lamp = new Color(0.30f, 0.90f, 1f)
            };
        }

        /// <summary>地面武器展示材质：消光金属灰与深色聚合物，少量识别色，避免整条枪发光像塑料灯管。</summary>
        public static ModelTheme WorldWeapon(Color accent)
        {
            return new ModelTheme
            {
                Armor = new Color(0.24f, 0.28f, 0.32f),
                Accent = accent,
                Fabric = new Color(0.09f, 0.10f, 0.11f),
                Cover = new Color(0.24f, 0.28f, 0.32f),
                Lamp = accent
            };
        }

        public static ModelTheme Enemy(Color armor, Color accent, Color fabric)
        {
            return new ModelTheme
            {
                Armor = armor,
                Accent = accent,
                Fabric = fabric,
                Cover = armor,
                Lamp = new Color(1f, 0.78f, 0.32f)
            };
        }

        public static ModelTheme Structure(Color cover, Color lamp, Color accent)
        {
            return new ModelTheme
            {
                Armor = new Color(0.30f, 0.36f, 0.46f),
                Accent = accent,
                Fabric = new Color(0.08f, 0.10f, 0.13f),
                Cover = cover,
                Lamp = lamp
            };
        }
    }

    /// <summary>把 Blender 导出的 FBX 显示模型接到现有世界材质，不创建碰撞或玩法组件。</summary>
    public static class ModelLibrary
    {
        private static readonly HashSet<Material> s_GlowMaterials = new HashSet<Material>();

        public static bool Exists(string resourcePath)
        {
            return !string.IsNullOrEmpty(resourcePath) && Resources.Load<GameObject>(resourcePath) != null;
        }

        public static GameObject Spawn(string resourcePath, Transform parent, string name, Vector3 localPosition,
            Quaternion localRotation, Vector3 localScale, int layer, ModelTheme theme, bool shadows = true)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (!prefab)
                return null;
            GameObject instance = Object.Instantiate(prefab, parent, false);
            instance.name = name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation;
            instance.transform.localScale = localScale;
            Transform[] transforms = instance.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
                transforms[i].gameObject.layer = layer;
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                Material[] original = renderer.sharedMaterials;
                Material[] mapped = new Material[original.Length];
                for (int m = 0; m < original.Length; m++)
                    mapped[m] = Resolve(original[m] ? original[m].name : string.Empty, theme);
                renderer.sharedMaterials = mapped;
                renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
            Collider[] colliders = instance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (Application.isPlaying)
                    Object.Destroy(colliders[i]);
                else
                    Object.DestroyImmediate(colliders[i]);
            }
            return instance;
        }

        public static Renderer[] CollectGlowRenderers(GameObject root)
        {
            if (!root)
                return new Renderer[0];
            List<Renderer> result = new List<Renderer>(6);
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] && s_GlowMaterials.Contains(materials[m]))
                    {
                        result.Add(renderers[i]);
                        break;
                    }
                }
            }
            return result.ToArray();
        }

        private static Material Resolve(string slotName, in ModelTheme theme)
        {
            if (!string.IsNullOrEmpty(slotName) &&
                slotName.StartsWith("MW67_", System.StringComparison.OrdinalIgnoreCase))
                return ResolveMw67(slotName, theme);
            string slot = NormalizeSlotName(slotName);
            Material material;
            switch (slot)
            {
                case "gunmetal":
                    // 枪模已经用倒角和多材质分件交代结构，不再叠加高频法线，避免第一人称视图发花。
                    material = WorldFactory.Material(new Color(0.29f, 0.34f, 0.40f), 0.78f, 0.56f);
                    break;
                case "gundark":
                    material = WorldFactory.Material(new Color(0.085f, 0.10f, 0.125f), 0.62f, 0.42f);
                    break;
                case "polymer":
                    material = WorldFactory.Material(new Color(0.068f, 0.072f, 0.082f), 0.04f, 0.28f);
                    break;
                case "accent":
                    material = WorldFactory.Material(theme.Accent, 0.28f, 0.38f);
                    break;
                case "sight":
                    material = WorldFactory.Glow(new Color(0.30f, 0.90f, 1f), 1.05f);
                    break;
                case "glass":
                    material = WorldFactory.Material(new Color(0.03f, 0.055f, 0.085f), 0.15f, 0.45f);
                    break;
                case "lens":
                {
                    material = WorldFactory.LensGlass();
                    break;
                }
                case "armor":
                    material = WorldFactory.Textured("Art/Textures/ArmorPlates", theme.Armor, 0.54f, 0.48f, 0.34f);
                    break;
                case "fabric":
                    material = WorldFactory.Textured("Art/Textures/UndersuitWeave", theme.Fabric, 0.10f, 0.28f, 1.25f);
                    break;
                case "mark":
                    material = WorldFactory.Glow(theme.Accent, 1.85f);
                    break;
                case "metal":
                    material = WorldFactory.Material(new Color(0.44f, 0.48f, 0.54f), 0.86f, 0.62f);
                    break;
                case "cover":
                    material = WorldFactory.Textured("Art/Textures/CargoDetail", theme.Cover, 0.24f, 0.36f, 0.48f);
                    break;
                case "steel":
                    material = WorldFactory.Industrial("Art/Textures/WallDetail", new Color(0.21f, 0.26f, 0.34f),
                        0.17f, 0.58f, 0.46f, 0.95f);
                    break;
                case "reactor":
                    material = WorldFactory.Industrial("Art/Spare/Textures/ReactorHousing",
                        new Color(0.34f, 0.43f, 0.56f), 0.18f, 0.66f, 0.50f, 0.98f);
                    break;
                case "hazard":
                    material = WorldFactory.Industrial("Art/Textures/HazardStripes", new Color(1f, 1f, 1f),
                        0.68f, 0.26f, 0.38f, 1f, theme.Accent * 0.12f, 0.9f);
                    break;
                case "lamp":
                    material = WorldFactory.Glow(theme.Lamp, 1.55f);
                    break;
                default:
                    material = WorldFactory.Material(new Color(0.22f, 0.26f, 0.32f), 0.4f, 0.38f);
                    break;
            }
            if (material && (slot == "mark" || slot == "lamp" || slot == "sight"))
                s_GlowMaterials.Add(material);
            return material;
        }

        private static Material ResolveMw67(string slotName, in ModelTheme theme)
        {
            string variant = slotName.Substring(5);
            int dot = variant.IndexOf('.');
            if (dot > 0)
                variant = variant.Substring(0, dot);
            if (variant.Equals("shieldplate", System.StringComparison.OrdinalIgnoreCase))
            {
                Material shield = WorldFactory.Material(new Color(0.16f, 0.34f, 0.46f), 0.72f, 0.48f);
                shield.name = "MW67_ShieldPlate";
                return shield;
            }
            string weaponVariant = variant.ToLowerInvariant();
            if (weaponVariant == "mcx" || weaponVariant == "mcxrecon" || weaponVariant == "benelli" ||
                weaponVariant == "deagle" || weaponVariant == "uzi")
            {
                Material weapon;
                switch (weaponVariant)
                {
                    case "mcx":
                        weapon = WorldFactory.TexturedPbr("Art/Textures/MW67/Weapons/MCX", Color.white,
                            0.78f, 0.52f, 1.0f, true);
                        break;
                    case "mcxrecon":
                        weapon = WorldFactory.TexturedPbr("Art/Textures/MW67/Weapons/MCX",
                            new Color(0.58f, 0.67f, 0.55f), 0.78f, 0.50f, 1.0f, true);
                        break;
                    case "benelli":
                        weapon = WorldFactory.TexturedPbr("Art/Textures/MW67/Weapons/Benelli",
                            new Color(0.95f, 0.97f, 1f), 0.76f, 0.50f, 1.0f, true);
                        break;
                    case "deagle":
                        weapon = WorldFactory.TexturedPbr("Art/Textures/MW67/Weapons/Deagle",
                            new Color(0.18f, 0.20f, 0.24f), 0.78f, 0.60f, 0.85f, false);
                        break;
                    default:
                        weapon = WorldFactory.TexturedPbr("Art/Textures/MW67/Weapons/Uzi",
                            new Color(0.92f, 0.95f, 1f), 0.70f, 0.54f, 0.95f, false);
                        break;
                }
                weapon.name = "MW67_" + variant;
                return weapon;
            }
            string resourcePath;
            switch (variant.ToLowerInvariant())
            {
                case "flameraider":
                    resourcePath = "Art/Textures/MW67/FlameRaider";
                    break;
                case "waterinkknife":
                    resourcePath = "Art/Textures/MW67/WaterInkKnife";
                    break;
                case "heavybody":
                    resourcePath = "Art/Textures/MW67/HeavyBody";
                    break;
                case "heavyarmor":
                    resourcePath = "Art/Textures/MW67/HeavyArmor";
                    break;
                case "breacherface":
                    resourcePath = "Art/Textures/MW67/BreacherFace";
                    break;
                case "breacherlower":
                    resourcePath = "Art/Textures/MW67/BreacherLower";
                    break;
                case "breacherupper":
                    resourcePath = "Art/Textures/MW67/BreacherUpper";
                    break;
                case "breacherovercoat":
                    resourcePath = "Art/Textures/MW67/BreacherOvercoat";
                    break;
                case "assault":
                    resourcePath = "Art/Textures/MW67/Assault";
                    break;
                case "rifleman":
                    resourcePath = "Art/Textures/MW67/Rifleman";
                    break;
                case "frostbruiser":
                    resourcePath = "Art/Textures/MW67/FrostBruiser";
                    break;
                case "shockstalker":
                    resourcePath = "Art/Textures/MW67/ShockStalker";
                    break;
                case "stormupper":
                    resourcePath = "Art/Textures/MW67/StormUpper";
                    break;
                case "stormface":
                    resourcePath = "Art/Textures/MW67/StormFace";
                    break;
                case "stormtv":
                    resourcePath = "Art/Textures/MW67/StormTV";
                    break;
                case "stormlower":
                    resourcePath = "Art/Textures/MW67/StormLower";
                    break;
                case "moltenupper":
                    resourcePath = "Art/Textures/MW67/MoltenUpper";
                    break;
                case "moltenlower":
                    resourcePath = "Art/Textures/MW67/MoltenLower";
                    break;
                case "moltenface":
                    resourcePath = "Art/Textures/MW67/MoltenFace";
                    break;
                case "eclipsebody":
                    resourcePath = "Art/Textures/MW67/EclipseBody";
                    break;
                case "eclipsehead":
                    resourcePath = "Art/Textures/MW67/EclipseHead";
                    break;
                case "eclipsecoat":
                    resourcePath = "Art/Textures/MW67/EclipseCoat";
                    break;
                case "standardhead":
                    resourcePath = "Art/Textures/MW67/StandardHead";
                    break;
                case "standardbody":
                    resourcePath = "Art/Textures/MW67/StandardBody";
                    break;
                case "standardupper":
                    resourcePath = "Art/Textures/MW67/StandardUpper";
                    break;
                default:
                    return WorldFactory.Material(new Color(0.24f, 0.27f, 0.31f), 0.24f, 0.36f);
            }
            Material material = WorldFactory.Textured(resourcePath, Color.white, 0.28f, 0.44f, 1f, 0.25f);
            material.name = "MW67_" + variant;
            // 只加一层很轻的贴图自发光，让角色暗部还能读出轮廓，不覆盖原贴图的颜色和明暗。
            if (material.HasProperty("_EmissionMap") && material.HasProperty("_EmissionColor"))
            {
                Texture texture = material.GetTexture("_BaseMap");
                if (texture)
                {
                    material.SetTexture("_EmissionMap", texture);
                    Color fill = Color.Lerp(Color.white, theme.Accent, 0.12f) * 0.05f;
                    material.SetColor("_EmissionColor", fill);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
            }
            return material;
        }

        private static string NormalizeSlotName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;
            string lower = name.ToLowerInvariant();
            int dot = lower.IndexOf('.');
            if (dot > 0 && dot + 1 < lower.Length && char.IsDigit(lower[dot + 1]))
                lower = lower.Substring(0, dot);
            int space = lower.IndexOf(' ');
            if (space > 0)
                lower = lower.Substring(0, space);
            return lower;
        }
    }
}
