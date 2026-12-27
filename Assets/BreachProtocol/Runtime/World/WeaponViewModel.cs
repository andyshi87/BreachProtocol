using UnityEngine;

namespace BreachProtocol
{
    public sealed class WeaponViewModel : MonoBehaviour
    {
        private readonly Vector3[] _restPos =
        {
            new Vector3(0.25f, -0.225f, 0.46f),
            new Vector3(0.23f, -0.21f, 0.42f),
            new Vector3(0.27f, -0.230f, 0.45f),
            new Vector3(0.22f, -0.238f, 0.44f),
            new Vector3(0.27f, -0.255f, 0.40f)
        };

        private readonly Vector3[] _adsPos =
        {
            new Vector3(0f, -0.138f, 0.40f),
            new Vector3(0f, -0.125f, 0.33f),
            new Vector3(0f, -0.152f, 0.37f),
            new Vector3(0f, -0.118f, 0.38f),
            new Vector3(0f, -0.148f, 0.27f)
        };

        private Transform _root;
        private GameObject[] _weaponRoots;
        private GameObject[] _flushObjects;
        private Light[] _flushLights;
        private Light _fillLight;
        private int _activeIndex;
        private float _aimBlend;
        private float _recoil;
        private float _switchDrop;
        private float _flashRemaining;
        private float _bobTime;

        public static WeaponViewModel Create(Transform cameraTransform)
        {
            WeaponViewModel viewModel = cameraTransform.gameObject.AddComponent<WeaponViewModel>();
            viewModel.Build(cameraTransform);
            return viewModel;
        }

        private void Build(Transform cameraTransform)
        {
            _root = new GameObject("第一人称武器模型").transform;
            _root.SetParent(cameraTransform, false);
            _root.localPosition = _restPos[0];
            _root.localRotation = Quaternion.identity;

            Material gunMetal = WorldFactory.Material(new Color(0.29f, 0.34f, 0.40f), 0.78f, 0.56f);
            Material gunDark = WorldFactory.Material(new Color(0.085f, 0.10f, 0.125f), 0.62f, 0.42f);
            Material gunGrip = WorldFactory.Material(new Color(0.20f, 0.185f, 0.17f), 0.08f, 0.25f);
            Material pistolMetal = WorldFactory.Material(new Color(0.44f, 0.48f, 0.54f), 0.86f, 0.62f);
            Material accent = WorldFactory.Glow(new Color(1f, 0.38f, 0.10f), 1.35f);
            Material sight = WorldFactory.Glow(new Color(0.30f, 0.90f, 1f), 1.15f);
            Material flashMaterial = WorldFactory.Glow(new Color(1f, 0.86f, 0.45f), 2.4f);

            Transform rifle = new GameObject("R-7 视图模型").transform;
            rifle.SetParent(_root, false);
            GameObject authoredRifle = ModelLibrary.Spawn("Models/fp_r7", rifle, "R-7 MW67 主武器", 
                new Vector3(0f, -0.004f, 0.04f), Quaternion.identity, Vector3.one * 1.05f, Layers.TriggerZone,
                ModelTheme.PlayerWeapon(), false);
            if (!authoredRifle)
            {
                SculptedPart(rifle, "枪身", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 0.02f, 0.14f),
                    new Vector3(0.090f, 0.54f, 0.122f), gunMetal, Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(rifle, "枪管", LowPolyMeshLibrary.FacetedCylinder, new Vector3(0f, 0.045f, 0.56f),
                    new Vector3(0.036f, 0.17f, 0.036f), gunDark, Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(rifle, "枪口制退器", LowPolyMeshLibrary.FacetedCylinder, new Vector3(0f, 0.045f, 0.74f),
                    new Vector3(0.064f, 0.045f, 0.064f), gunMetal, Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(rifle, "护木", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 0.015f, 0.39f),
                    new Vector3(0.078f, 0.25f, 0.088f), gunDark, Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(rifle, "枪托", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 0.005f, -0.14f),
                    new Vector3(0.074f, 0.23f, 0.108f), gunMetal, Quaternion.Euler(90f, 0f, 0f));
                Part(rifle, "握把", new Vector3(0f, -0.08f, 0.015f), new Vector3(0.05f, 0.13f, 0.065f), gunGrip,
                    Quaternion.Euler(14f, 0f, 0f));
                Part(rifle, "弹匣", new Vector3(0f, -0.105f, 0.17f), new Vector3(0.05f, 0.19f, 0.085f), gunDark,
                    Quaternion.Euler(-12f, 0f, 0f));
                Part(rifle, "上导轨", new Vector3(0f, 0.083f, 0.29f), new Vector3(0.045f, 0.025f, 0.36f), gunDark);
                Part(rifle, "枪身亮条", new Vector3(0f, 0.033f, 0.33f), new Vector3(0.078f, 0.014f, 0.20f), accent);
            }
            ReplaceR7ScopeGlass(authoredRifle);

            Transform pistol = new GameObject("P-9 视图模型").transform;
            pistol.SetParent(_root, false);
            GameObject authoredPistol = ModelLibrary.Spawn("Models/fp_p9", pistol, "P-9 MW67 主武器",
                new Vector3(0f, 0.015f, 0.05f), Quaternion.identity, Vector3.one * 1.78f, Layers.TriggerZone,
                ModelTheme.PlayerWeapon(), false);
            if (!authoredPistol)
            {
                SculptedPart(pistol, "套筒", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 0.035f, 0.11f),
                new Vector3(0.062f, 0.31f, 0.078f), pistolMetal, Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(pistol, "下机匣", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, -0.01f, 0.09f),
                    new Vector3(0.054f, 0.23f, 0.052f), gunDark, Quaternion.Euler(90f, 0f, 0f));
                Part(pistol, "握把", new Vector3(0f, -0.085f, 0.0f), new Vector3(0.046f, 0.15f, 0.065f), gunGrip,
                    Quaternion.Euler(14f, 0f, 0f));
                Part(pistol, "扳机护圈", new Vector3(0f, -0.045f, 0.06f), new Vector3(0.018f, 0.03f, 0.08f), gunDark);
                Part(pistol, "后照门", new Vector3(0f, 0.078f, 0.0f), new Vector3(0.02f, 0.02f, 0.02f), gunDark);
                Part(pistol, "准星", new Vector3(0f, 0.078f, 0.22f), new Vector3(0.012f, 0.018f, 0.018f), sight);
                SculptedPart(pistol, "枪口配重", LowPolyMeshLibrary.FacetedCylinder, new Vector3(0f, 0.035f, 0.272f),
                    new Vector3(0.058f, 0.022f, 0.058f), gunDark, Quaternion.Euler(90f, 0f, 0f));
                Part(pistol, "下导轨", new Vector3(0f, -0.033f, 0.15f), new Vector3(0.038f, 0.016f, 0.12f), gunMetal);
                Part(pistol, "套筒后纹一", new Vector3(0f, 0.037f, -0.018f), new Vector3(0.058f, 0.052f, 0.018f), gunDark);
                Part(pistol, "套筒后纹二", new Vector3(0f, 0.037f, 0.008f), new Vector3(0.058f, 0.052f, 0.018f), gunDark);
                Part(pistol, "套筒亮条", new Vector3(0f, 0.035f, 0.12f), new Vector3(0.054f, 0.012f, 0.16f), accent);
                for (int i = 0; i < 4; i++)
                {
                    Part(pistol, "套筒防滑齿" + i, new Vector3(0f, 0.039f, -0.035f + i * 0.018f),
                        new Vector3(0.060f, 0.046f, 0.007f), gunDark);
                }
                Part(pistol, "照门发光点", new Vector3(0f, 0.089f, 0.0f), new Vector3(0.010f, 0.008f, 0.010f), sight);
            }

            Transform shotgun = new GameObject("S-12 视图模型").transform;
            shotgun.SetParent(_root, false);
            GameObject authoredShotgun = ModelLibrary.Spawn("Models/fp_s12", shotgun, "S-12 MW67 主武器",
                new Vector3(0f, 0.020f, 0.05f), Quaternion.identity, Vector3.one * 1.05f, Layers.TriggerZone,
                ModelTheme.PlayerWeapon(), false);
            if (!authoredShotgun)
            {
                SculptedPart(shotgun, "霰弹枪机匣", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 0.035f, 0.16f),
                    new Vector3(0.105f, 0.42f, 0.148f), gunMetal, Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(shotgun, "霰弹枪粗枪管", LowPolyMeshLibrary.FacetedCylinder,
                    new Vector3(0f, 0.055f, 0.605f), new Vector3(0.060f, 0.41f, 0.060f), gunDark,
                    Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(shotgun, "管式弹仓", LowPolyMeshLibrary.FacetedCylinder,
                    new Vector3(0f, -0.01f, 0.57f), new Vector3(0.050f, 0.36f, 0.050f), pistolMetal,
                    Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(shotgun, "霰弹枪泵动护木", LowPolyMeshLibrary.TaperedPrism,
                    new Vector3(0f, -0.012f, 0.47f), new Vector3(0.104f, 0.23f, 0.092f), gunGrip,
                    Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(shotgun, "霰弹枪枪托", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 0.015f, -0.11f),
                    new Vector3(0.092f, 0.31f, 0.132f), gunGrip, Quaternion.Euler(90f, 0f, 0f));
                Part(shotgun, "霰弹枪托底板", new Vector3(0f, 0.015f, -0.29f),
                    new Vector3(0.086f, 0.145f, 0.04f), gunGrip);
                Part(shotgun, "霰弹枪握把", new Vector3(0f, -0.085f, 0.02f), new Vector3(0.06f, 0.14f, 0.072f),
                    gunGrip, Quaternion.Euler(14f, 0f, 0f));
                Part(shotgun, "弹仓箍前", new Vector3(0f, 0.012f, 0.73f), new Vector3(0.105f, 0.075f, 0.035f),
                    gunMetal);
                Part(shotgun, "枪口箍", new Vector3(0f, 0.055f, 0.815f), new Vector3(0.088f, 0.05f, 0.05f), gunMetal);
                Part(shotgun, "顶部瞄具", new Vector3(0f, 0.112f, 0.12f), new Vector3(0.035f, 0.045f, 0.10f),
                    gunDark);
                Part(shotgun, "霰弹枪橙条", new Vector3(0f, 0.014f, 0.45f), new Vector3(0.108f, 0.016f, 0.11f),
                    accent);
                for (int i = 0; i < 4; i++)
                {
                    SculptedPart(shotgun, "备用霰弹" + i, LowPolyMeshLibrary.FacetedCylinder,
                        new Vector3(0.072f, 0.045f + i * 0.006f, 0.13f + i * 0.050f),
                        new Vector3(0.030f, 0.055f, 0.030f), accent, Quaternion.Euler(90f, 0f, 0f));
                }
            }

            Transform railgun = new GameObject("V-4 视图模型").transform;
            railgun.SetParent(_root, false);
            GameObject authoredRailgun = ModelLibrary.Spawn("Models/fp_v4", railgun, "V-4 MW67 主武器",
                new Vector3(0f, -0.008f, 0.08f), Quaternion.identity, Vector3.one * 0.95f, Layers.TriggerZone,
                ModelTheme.PlayerWeapon(), false);
            if (!authoredRailgun)
            {
                SculptedPart(railgun, "轨道步枪机匣", LowPolyMeshLibrary.TaperedPrism,
                    new Vector3(0f, 0.035f, 0.12f), new Vector3(0.105f, 0.56f, 0.135f), gunMetal,
                    Quaternion.Euler(90f, 0f, 0f));
                Part(railgun, "双轨上梁", new Vector3(-0.042f, 0.055f, 0.70f),
                    new Vector3(0.026f, 0.036f, 0.82f), pistolMetal);
                Part(railgun, "双轨下梁", new Vector3(0.042f, 0.055f, 0.70f),
                    new Vector3(0.026f, 0.036f, 0.82f), pistolMetal);
                Part(railgun, "轨道能量芯", new Vector3(0f, 0.055f, 0.68f),
                    new Vector3(0.018f, 0.018f, 0.74f), sight);
                Part(railgun, "轨道枪托", new Vector3(0f, 0.005f, -0.21f),
                    new Vector3(0.090f, 0.145f, 0.34f), gunGrip);
                Part(railgun, "轨道枪握把", new Vector3(0f, -0.090f, 0.00f),
                    new Vector3(0.060f, 0.15f, 0.075f), gunGrip, Quaternion.Euler(14f, 0f, 0f));
                Part(railgun, "电容仓左", new Vector3(-0.075f, 0.045f, 0.11f),
                    new Vector3(0.045f, 0.12f, 0.22f), gunDark);
                Part(railgun, "电容仓右", new Vector3(0.075f, 0.045f, 0.11f),
                    new Vector3(0.045f, 0.12f, 0.22f), gunDark);
                SculptedPart(railgun, "瞄准镜筒", LowPolyMeshLibrary.FacetedCylinder,
                    new Vector3(0f, 0.125f, 0.25f), new Vector3(0.072f, 0.16f, 0.072f), gunDark,
                    Quaternion.Euler(90f, 0f, 0f));
                Part(railgun, "瞄准镜前环", new Vector3(0f, 0.125f, 0.42f),
                    new Vector3(0.085f, 0.085f, 0.028f), gunMetal);
                Part(railgun, "瞄准镜后环", new Vector3(0f, 0.125f, 0.08f),
                    new Vector3(0.085f, 0.085f, 0.028f), gunMetal);
                for (int i = 0; i < 5; i++)
                    Part(railgun, "线圈环" + i, new Vector3(0f, 0.055f, 0.44f + i * 0.105f),
                        new Vector3(0.135f, 0.075f, 0.035f), gunMetal);
                Part(railgun, "轨道识别条", new Vector3(0f, 0.013f, 0.33f),
                    new Vector3(0.112f, 0.018f, 0.14f), accent);
            }

            Transform sniper = new GameObject("AWM 视图模型").transform;
            sniper.SetParent(_root, false);
            GameObject authoredSniper = ModelLibrary.Spawn("Models/fp_awm", sniper, "AWM MW67 主武器",
                new Vector3(0f, -0.015f, 0.05f), Quaternion.identity, Vector3.one * 0.86f, Layers.TriggerZone,
                ModelTheme.PlayerWeapon(), false);
            if (!authoredSniper)
            {
                SculptedPart(sniper, "狙击枪机匣", LowPolyMeshLibrary.TaperedPrism,
                    new Vector3(0f, 0.035f, 0.13f), new Vector3(0.100f, 0.52f, 0.125f), gunMetal,
                    Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(sniper, "重型枪管", LowPolyMeshLibrary.FacetedCylinder,
                    new Vector3(0f, 0.048f, 0.72f), new Vector3(0.040f, 0.47f, 0.040f), gunDark,
                    Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(sniper, "双室制退器", LowPolyMeshLibrary.FacetedCylinder,
                    new Vector3(0f, 0.048f, 1.00f), new Vector3(0.072f, 0.085f, 0.072f), gunMetal,
                    Quaternion.Euler(90f, 0f, 0f));
                SculptedPart(sniper, "狙击枪托", LowPolyMeshLibrary.TaperedPrism,
                    new Vector3(0f, 0.00f, -0.17f), new Vector3(0.086f, 0.34f, 0.125f), gunGrip,
                    Quaternion.Euler(90f, 0f, 0f));
                Part(sniper, "托底板", new Vector3(0f, -0.015f, -0.36f), new Vector3(0.096f, 0.16f, 0.035f), gunDark);
                Part(sniper, "握把", new Vector3(0f, -0.09f, 0.00f), new Vector3(0.060f, 0.15f, 0.075f), gunGrip,
                    Quaternion.Euler(14f, 0f, 0f));
                Part(sniper, "弹匣", new Vector3(0f, -0.09f, 0.19f), new Vector3(0.070f, 0.15f, 0.10f), gunDark,
                    Quaternion.Euler(-8f, 0f, 0f));
                Part(sniper, "枪机", new Vector3(0.075f, 0.055f, 0.16f), new Vector3(0.11f, 0.028f, 0.028f),
                    pistolMetal);
                Part(sniper, "拉机柄", new Vector3(0.14f, 0.025f, 0.10f), new Vector3(0.035f, 0.095f, 0.035f),
                    gunMetal);
                SculptedPart(sniper, "高倍瞄准镜", LowPolyMeshLibrary.FacetedCylinder,
                    new Vector3(0f, 0.145f, 0.24f), new Vector3(0.084f, 0.25f, 0.084f), gunDark,
                    Quaternion.Euler(90f, 0f, 0f));
                Part(sniper, "瞄准镜前环", new Vector3(0f, 0.145f, 0.48f), new Vector3(0.10f, 0.10f, 0.035f),
                    gunMetal);
                Part(sniper, "瞄准镜后环", new Vector3(0f, 0.145f, 0.02f), new Vector3(0.084f, 0.084f, 0.028f),
                    gunDark);
                Part(sniper, "前镜片", new Vector3(0f, 0.145f, 0.505f), new Vector3(0.070f, 0.070f, 0.012f),
                    sight);
                Part(sniper, "瞄准镜座", new Vector3(0f, 0.092f, 0.15f), new Vector3(0.070f, 0.06f, 0.28f),
                    gunMetal);
                Part(sniper, "护木识别条", new Vector3(0f, 0.014f, 0.47f), new Vector3(0.104f, 0.018f, 0.20f),
                    accent);
            }

            _weaponRoots = new[]
            {
                rifle.gameObject, pistol.gameObject, shotgun.gameObject, railgun.gameObject, sniper.gameObject
            };
            _flushObjects = new GameObject[5];
            _flushLights = new Light[5];
            CreateMuzzleFlash(rifle, 0, new Vector3(0f, 0.041f, 0.82f), flashMaterial);
            CreateMuzzleFlash(pistol, 1, new Vector3(0f, 0.043f, 0.34f), flashMaterial);
            CreateMuzzleFlash(shotgun, 2, new Vector3(0f, 0.041f, 0.94f), flashMaterial);
            CreateMuzzleFlash(railgun, 3, new Vector3(0f, -0.030f, 0.88f), flashMaterial);
            CreateMuzzleFlash(sniper, 4, new Vector3(0f, 0.022f, 1.01f), flashMaterial);
            ApplyWeaponVisibility();
            SetFlash(false);

            GameObject fill = new GameObject("武器补光");
            fill.transform.SetParent(_root, false);
            fill.transform.localPosition = new Vector3(0.05f, 0.12f, -0.22f);
            _fillLight = fill.AddComponent<Light>();
            _fillLight.type = LightType.Point;
            _fillLight.range = 2.2f;
            _fillLight.intensity = 0.58f;
            _fillLight.color = new Color(0.88f, 0.90f, 0.94f);
            _fillLight.shadows = LightShadows.None;
        }

        private static void ReplaceR7ScopeGlass(GameObject rifle)
        {
            if (!rifle)
                return;
            Material clearGlass = WorldFactory.R7ClearScopeGlass();
            Renderer[] renderers = rifle.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                bool replaced = false;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material material = materials[m];
                    if (!material || !material.name.StartsWith("MW67_LensGlass",
                            System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    materials[m] = clearGlass;
                    replaced = true;
                }
                if (replaced)
                    renderers[i].sharedMaterials = materials;
            }
        }

        private static GameObject Part(Transform parent, string name, Vector3 position, Vector3 scale, Material material,
            Quaternion? rotation = null)
        {
            return WorldFactory.BeveledBox(name, parent, position, scale, material, false, rotation);
        }

        private static GameObject SculptedPart(Transform parent, string name, Mesh mesh, Vector3 position,
            Vector3 scale, Material material, Quaternion? rotation = null)
        {
            return WorldFactory.VisualMesh(mesh, name, parent, position, scale, material, false, rotation);
        }

        private void CreateMuzzleFlash(Transform weaponRoot, int index, Vector3 localPosition, Material material)
        {
            GameObject flash = new GameObject("枪口闪光");
            flash.transform.SetParent(weaponRoot, false);
            flash.transform.localPosition = localPosition;
            // 三束细长火光代替实心光球，枪口附近有方向感，也不会在开火时遮住半个准星。
            WorldFactory.Visual(PrimitiveType.Sphere, "枪口核心", flash.transform, Vector3.zero,
                new Vector3(0.036f, 0.036f, 0.085f), material, false);
            WorldFactory.Visual(PrimitiveType.Sphere, "枪口左火舌", flash.transform,
                new Vector3(-0.018f, 0f, 0.025f), new Vector3(0.014f, 0.014f, 0.105f), material, false,
                Quaternion.Euler(0f, -32f, 0f));
            WorldFactory.Visual(PrimitiveType.Sphere, "枪口右火舌", flash.transform,
                new Vector3(0.018f, 0f, 0.025f), new Vector3(0.014f, 0.014f, 0.105f), material, false,
                Quaternion.Euler(0f, 32f, 0f));
            WorldFactory.Visual(PrimitiveType.Sphere, "枪口上火舌", flash.transform,
                new Vector3(0f, 0.018f, 0.020f), new Vector3(0.012f, 0.012f, 0.080f), material, false,
                Quaternion.Euler(-30f, 0f, 0f));
            Light light = flash.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 7f;
            light.intensity = 3.4f;
            light.color = new Color(1f, 0.78f, 0.42f);
            light.shadows = LightShadows.None;
            _flushObjects[index] = flash;
            _flushLights[index] = light;
        }

        private void ApplyWeaponVisibility()
        {
            if (_weaponRoots == null)
                return;
            for (int i = 0; i < _weaponRoots.Length; i++)
            {
                if (_weaponRoots[i])
                    _weaponRoots[i].SetActive(i == _activeIndex);
            }
        }

        private void SetFlash(bool visible)
        {
            if (_flushObjects == null)
                return;
            for (int i = 0; i < _flushObjects.Length; i++)
            {
                bool show = visible && i == _activeIndex;
                if (_flushObjects[i] && _flushObjects[i].activeSelf != show)
                    _flushObjects[i].SetActive(show);
                if (_flushLights[i] && _flushLights[i].enabled != show)
                    _flushLights[i].enabled = show;
            }
        }

        public void PlayFire()
        {
            _recoil = 1f;
            _flashRemaining = 0.055f;
            SetFlash(true);
        }

        public void PlaySwitch()
        {
            _switchDrop = 1f;
            _flashRemaining = 0f;
            SetFlash(false);
        }

        public void ResetView()
        {
            _aimBlend = 0f;
            _recoil = 0f;
            _switchDrop = 0f;
            _flashRemaining = 0f;
            SetFlash(false);
            if (_root)
            {
                _root.gameObject.SetActive(true);
                _root.localPosition = _restPos[_activeIndex];
                _root.localRotation = Quaternion.identity;
            }
        }

        public void Tick(float deltaTime, bool aiming, bool reloading, float reloadRemaining, float reloadDuration,
            bool sprinting, float speedNormalized, int weaponIndex)
        {
            if (!_root || deltaTime <= 0f)
                return;
            if (weaponIndex != _activeIndex && weaponIndex >= 0 && weaponIndex < _weaponRoots.Length)
            {
                _activeIndex = weaponIndex;
                ApplyWeaponVisibility();
                SetFlash(false);
            }

            _aimBlend = Mathf.MoveTowards(_aimBlend, aiming ? 1f : 0f, deltaTime * 9f);
            bool scopeActive = weaponIndex == 4 && _aimBlend > 0.72f;
            if (_root.gameObject.activeSelf == scopeActive)
                _root.gameObject.SetActive(!scopeActive);
            _recoil = Mathf.MoveTowards(_recoil, 0f, deltaTime * 12f);
            _switchDrop = Mathf.MoveTowards(_switchDrop, 0f, deltaTime * 7.0f);
            _bobTime += deltaTime * (3.2f + Mathf.Clamp01(speedNormalized) * 6.5f);
            if (_flashRemaining > 0f)
            {
                _flashRemaining -= deltaTime;
                if (_flashRemaining <= 0f)
                    SetFlash(false);
            }

            float reloadDrop = 0f;
            float reloadTilt = 0f;
            if (reloading && reloadDuration > 0.01f)
            {
                float progress = 1f - Mathf.Clamp01(reloadRemaining / reloadDuration);
                float curve = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI);
                reloadDrop = curve * 0.19f;
                reloadTilt = curve * 26f;
            }

            float bobScale = (1f - _aimBlend * 0.72f) * Mathf.Clamp01(speedNormalized);
            Vector3 basePos = Vector3.Lerp(_restPos[_activeIndex], _adsPos[_activeIndex], _aimBlend);
            Vector3 bob = new Vector3(Mathf.Sin(_bobTime) * 0.0085f, -Mathf.Abs(Mathf.Cos(_bobTime)) * 0.0075f, 0f) *
                          (bobScale + 0.25f);
            float sprintDrop = sprinting && !aiming ? 0.055f : 0f;
            float sprintTilt = sprinting && !aiming ? -14f : 0f;
            Vector3 targetPos = basePos + bob + new Vector3(
                0f,
                -reloadDrop - _switchDrop * 0.13f - sprintDrop,
                -_recoil * 0.045f);
            float blend = 1f - Mathf.Exp(-deltaTime * 22f);
            _root.localPosition = Vector3.Lerp(_root.localPosition, targetPos, blend);
            float pitch = _recoil * -3.8f + reloadTilt + sprintTilt + _switchDrop * 22f;
            float yaw = -2.4f * (1f - _aimBlend) + Mathf.Sin(_bobTime * 0.5f) * 1.2f * bobScale;
            float roll = 1.8f * (1f - _aimBlend) + reloadTilt * 0.5f + sprintTilt * 0.7f;
            _root.localRotation = Quaternion.Euler(pitch, yaw, roll);
        }
    }
}
