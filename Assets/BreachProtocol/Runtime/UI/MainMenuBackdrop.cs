using UnityEngine;

namespace BreachProtocol
{
    public sealed class MainMenuBackdrop : MonoBehaviour
    {
        private Transform _orbitRoot;
        private Transform _core;
        private Vector3 _coreScale;
        private Light _pulseLight;

        public static void Create(Transform parent)
        {
            GameObject root = new GameObject("主菜单背景场景");
            root.transform.SetParent(parent, false);
            MainMenuBackdrop backdrop = root.AddComponent<MainMenuBackdrop>();
            backdrop.Build();
        }

        private void Build()
        {
            GameObject cameraObject = new GameObject("主菜单背景相机");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 2.5f, -10f);
            cameraObject.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.depth = -10f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.016f, 0.020f, 0.017f);
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 120f;
            camera.allowMSAA = false;
            cameraObject.AddComponent<AudioListener>();

            Material metal = WorldFactory.Material(new Color(0.10f, 0.11f, 0.10f), 0.65f, 0.55f);
            Material dark = WorldFactory.Material(new Color(0.050f, 0.056f, 0.050f), 0.5f, 0.45f);
            Material orange = WorldFactory.Glow(new Color(1f, 0.36f, 0.10f), 1.8f);
            Material cyan = WorldFactory.Glow(new Color(0.40f, 0.66f, 0.58f), 1.6f);
            Material floorMaterial = WorldFactory.Material(new Color(0.055f, 0.062f, 0.054f), 0.55f, 0.62f);

            WorldFactory.VisualCube("背景地面", transform, new Vector3(0f, -1.6f, 8f), new Vector3(80f, 0.2f, 60f),
                floorMaterial);
            for (int i = 0; i < 5; i++)
            {
                float x = -8f + i * 4f;
                WorldFactory.VisualCube("背景地面灯带", transform, new Vector3(x, -1.48f, 10f),
                    new Vector3(0.08f, 0.02f, 24f), i % 2 == 0 ? orange : cyan);
            }

            WorldFactory.Visual(PrimitiveType.Cylinder, "背景外盘", transform, new Vector3(2.8f, 2.2f, 9.5f),
                new Vector3(4.6f, 0.10f, 4.6f), metal, false, Quaternion.Euler(90f, 0f, 0f));
            WorldFactory.Visual(PrimitiveType.Cylinder, "背景中盘", transform, new Vector3(2.8f, 2.2f, 9.38f),
                new Vector3(3.8f, 0.14f, 3.8f), dark, false, Quaternion.Euler(90f, 0f, 0f));
            GameObject core = WorldFactory.Visual(PrimitiveType.Cylinder, "背景核心", transform,
                new Vector3(2.8f, 2.2f, 9.24f), new Vector3(1.5f, 0.18f, 1.5f), orange, false,
                Quaternion.Euler(90f, 0f, 0f));
            _core = core.transform;
            _coreScale = _core.localScale;

            GameObject orbit = new GameObject("背景环轨");
            orbit.transform.SetParent(transform, false);
            orbit.transform.localPosition = new Vector3(2.8f, 2.2f, 9.1f);
            _orbitRoot = orbit.transform;
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                WorldFactory.VisualCube("背景环块", orbit.transform,
                    new Vector3(Mathf.Cos(angle) * 2.5f, Mathf.Sin(angle) * 2.5f, 0f),
                    new Vector3(0.5f, 0.14f, 0.12f), cyan, false,
                    Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg));
            }

            Vector3[] bases =
            {
                new Vector3(-8.5f, 0.8f, 8f), new Vector3(-6f, 2.0f, 11f), new Vector3(-10.5f, 1.4f, 12f),
                new Vector3(-4.2f, 0.6f, 6f), new Vector3(8.4f, 1.6f, 9f), new Vector3(10.8f, 0.9f, 12f),
                new Vector3(6.4f, 2.4f, 13f), new Vector3(11.5f, 2.0f, 6.5f)
            };
            float[] heights = { 3.2f, 5.2f, 4.0f, 2.4f, 4.6f, 3.4f, 5.6f, 3.0f };
            for (int i = 0; i < bases.Length; i++)
            {
                Vector3 center = bases[i] + Vector3.up * (heights[i] * 0.5f - 1.4f);
                WorldFactory.VisualCube("背景立柱", transform, center, new Vector3(0.7f, heights[i], 0.7f), metal);
                WorldFactory.VisualCube("立柱灯条", transform,
                    new Vector3(bases[i].x, bases[i].y + heights[i] - 1.42f, bases[i].z),
                    new Vector3(0.78f, 0.08f, 0.78f), i % 2 == 0 ? cyan : orange);
            }

            GameObject sunObject = new GameObject("背景主光");
            sunObject.transform.SetParent(transform, false);
            sunObject.transform.localRotation = Quaternion.Euler(38f, -35f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.65f;
            sun.color = new Color(0.72f, 0.76f, 0.69f);
            sun.shadows = LightShadows.None;
            _pulseLight = AddPointLight("背景暖光", new Vector3(5.2f, 2.6f, 7f), new Color(1f, 0.42f, 0.14f), 2.9f, 18f);
            AddPointLight("背景冷光", new Vector3(-4.5f, 2.2f, 6f), new Color(0.44f, 0.68f, 0.61f), 2.5f, 16f);
        }

        private Light AddPointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            if (_orbitRoot)
                _orbitRoot.localRotation = Quaternion.Euler(0f, 0f, time * 14f);
            if (_core)
            {
                float pulse = 1f + Mathf.Sin(time * 2.4f) * 0.06f;
                _core.localScale = _coreScale * pulse;
            }
            if (_pulseLight)
                _pulseLight.intensity = 2.9f + Mathf.Sin(time * 2.4f) * 0.5f;
        }
    }
}
