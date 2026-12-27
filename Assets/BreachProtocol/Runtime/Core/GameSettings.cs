using System;
using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public enum GraphicsPreset
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    [Serializable]
    public sealed class GameSettings
    {
        [Range(0.02f, 0.6f)] public float MouseSensitivity = 0.12f;
        [Range(GameRules.MinimumHorizontalFov, GameRules.MaximumHorizontalFov)]
        public float HorizontalFov = GameRules.BaseHorizontalFov;
        [Range(0f, 1f)] public float MasterVolume = 1f;
        [Range(0f, 1f)] public float CombatSfxVolume = 1f;
        [Range(0f, 1f)] public float MusicVolume = 1f;
        [Range(0f, 1f)] public float AmbientVolume = 1f;
        [Range(0f, 1f)] public float UiVolume = 1f;
        public bool CameraShake = true;
        [Range(640, 7680)] public int ResolutionWidth = 1920;
        [Range(360, 4320)] public int ResolutionHeight = 1080;
        public GraphicsPreset GraphicsQuality = GraphicsPreset.High;

        private static readonly Vector2Int[] ResolutionPresets =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440),
            new Vector2Int(3840, 2160)
        };

        public static List<Vector2Int> GetResolutionOptions()
        {
            int displayWidth = Mathf.Max(Screen.currentResolution.width, Display.main.systemWidth);
            int displayHeight = Mathf.Max(Screen.currentResolution.height, Display.main.systemHeight);
            if (displayWidth <= 0)
                displayWidth = 1920;
            if (displayHeight <= 0)
                displayHeight = 1080;

            List<Vector2Int> options = new List<Vector2Int>(ResolutionPresets.Length + 1);
            for (int i = 0; i < ResolutionPresets.Length; i++)
            {
                Vector2Int preset = ResolutionPresets[i];
                if (preset.x <= displayWidth && preset.y <= displayHeight)
                    options.Add(preset);
            }

            Vector2Int current = new Vector2Int(Screen.width, Screen.height);
            if (current.x >= 640 && current.y >= 360 && !options.Contains(current))
                options.Add(current);
            if (options.Count == 0)
                options.Add(new Vector2Int(Mathf.Min(displayWidth, 1920), Mathf.Min(displayHeight, 1080)));

            options.Sort((left, right) => left.x == right.x
                ? left.y.CompareTo(right.y)
                : left.x.CompareTo(right.x));
            return options;
        }

        public static GameSettings Load()
        {
            GameSettings settings = new GameSettings
            {
                MouseSensitivity = PlayerPrefs.GetFloat("bp.mouseSensitivity", 0.12f),
                HorizontalFov = PlayerPrefs.GetFloat("bp.horizontalFov", GameRules.BaseHorizontalFov),
                MasterVolume = PlayerPrefs.GetFloat("bp.masterVolume", 1f),
                CombatSfxVolume = PlayerPrefs.GetFloat("bp.combatSfxVolume", 1f),
                MusicVolume = PlayerPrefs.GetFloat("bp.musicVolume", 1f),
                AmbientVolume = PlayerPrefs.GetFloat("bp.ambientVolume", 1f),
                UiVolume = PlayerPrefs.GetFloat("bp.uiVolume", 1f),
                CameraShake = PlayerPrefs.GetInt("bp.cameraShake", 1) == 1,
                ResolutionWidth = PlayerPrefs.GetInt("bp.resolutionWidth", 1920),
                ResolutionHeight = PlayerPrefs.GetInt("bp.resolutionHeight", 1080),
                GraphicsQuality = (GraphicsPreset)PlayerPrefs.GetInt("bp.graphicsQuality",
                    (int)GraphicsPreset.High)
            };
            settings.Sanitize();
            return settings;
        }

        public void Sanitize()
        {
            MouseSensitivity = Mathf.Clamp(MouseSensitivity, 0.02f, 0.6f);
            HorizontalFov = Mathf.Clamp(HorizontalFov, GameRules.MinimumHorizontalFov, GameRules.MaximumHorizontalFov);
            MasterVolume = Mathf.Clamp01(MasterVolume);
            CombatSfxVolume = Mathf.Clamp01(CombatSfxVolume);
            MusicVolume = Mathf.Clamp01(MusicVolume);
            AmbientVolume = Mathf.Clamp01(AmbientVolume);
            UiVolume = Mathf.Clamp01(UiVolume);
            if (ResolutionWidth < 640 || ResolutionHeight < 360)
            {
                ResolutionWidth = 1920;
                ResolutionHeight = 1080;
            }
            ResolutionWidth = Mathf.Clamp(ResolutionWidth, 640, 7680);
            ResolutionHeight = Mathf.Clamp(ResolutionHeight, 360, 4320);
            int quality = (int)GraphicsQuality;
            if (quality < (int)GraphicsPreset.Low || quality > (int)GraphicsPreset.High)
                GraphicsQuality = GraphicsPreset.High;
        }

        public void Save()
        {
            Sanitize();
            PlayerPrefs.SetFloat("bp.mouseSensitivity", MouseSensitivity);
            PlayerPrefs.SetFloat("bp.horizontalFov", HorizontalFov);
            PlayerPrefs.SetFloat("bp.masterVolume", MasterVolume);
            PlayerPrefs.SetFloat("bp.combatSfxVolume", CombatSfxVolume);
            PlayerPrefs.SetFloat("bp.musicVolume", MusicVolume);
            PlayerPrefs.SetFloat("bp.ambientVolume", AmbientVolume);
            PlayerPrefs.SetFloat("bp.uiVolume", UiVolume);
            PlayerPrefs.SetInt("bp.cameraShake", CameraShake ? 1 : 0);
            PlayerPrefs.SetInt("bp.resolutionWidth", ResolutionWidth);
            PlayerPrefs.SetInt("bp.resolutionHeight", ResolutionHeight);
            PlayerPrefs.SetInt("bp.graphicsQuality", (int)GraphicsQuality);
            PlayerPrefs.Save();
        }

        public static string GraphicsQualityLabel(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low: return "低画质";
                case GraphicsPreset.Medium: return "中画质";
                default: return "高画质";
            }
        }

        public static string GraphicsQualitySummary(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low:
                    return "关闭泛光与环境遮蔽，减少粒子和阴影，优先保证帧率";
                case GraphicsPreset.Medium:
                    return "保留主要光照和部分后处理，兼顾画面与性能";
                default:
                    return "完整泛光、环境遮蔽、粒子与阴影，优先画面表现";
            }
        }

        public static GraphicsPreset NextGraphicsQuality(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low: return GraphicsPreset.Medium;
                case GraphicsPreset.Medium: return GraphicsPreset.High;
                default: return GraphicsPreset.Low;
            }
        }
    }
}
