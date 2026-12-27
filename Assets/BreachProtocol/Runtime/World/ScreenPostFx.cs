using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BreachProtocol
{
    [RequireComponent(typeof(Camera))]
    public sealed class ScreenPostFx : MonoBehaviour
    {
        private Camera _owner;
        private UniversalAdditionalCameraData _cameraData;
        private Volume _volume;
        private VolumeProfile _profile;
        private Bloom _bloom;
        private ColorAdjustments _colorAdjustments;
        private WhiteBalance _whiteBalance;
        private ChromaticAberration _chromaticAberration;
        private Vignette _vignette;
        private Tonemapping _tonemapping;
        private GraphicsPreset _appliedPreset;

        public GraphicsPreset ActiveQuality { get; private set; } = GraphicsPreset.High;
        public GraphicsQualityProfile ActiveProfile { get; private set; } =
            GraphicsQualityProfile.For(GraphicsPreset.High);

        private void OnEnable()
        {
            _owner = GetComponent<Camera>();
            _cameraData = _owner.GetUniversalAdditionalCameraData();
            _cameraData.renderPostProcessing = true;
            _cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            _cameraData.antialiasingQuality = AntialiasingQuality.High;
            BuildVolume();
            _appliedPreset = GraphicsQualityProfile.ResolveCurrent();
            ApplyProfile(GraphicsQualityProfile.For(_appliedPreset));
            GraphicsQualityProfile.ApplyEnvironment(_appliedPreset);
        }

        private void OnDisable()
        {
            GraphicsQualityProfile.RestoreEnvironmentBaseline();
            if (_volume)
                Destroy(_volume);
            if (_profile)
                Destroy(_profile);
            _volume = null;
            _profile = null;
            _owner = null;
            _cameraData = null;
        }

        private void BuildVolume()
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _bloom = _profile.Add<Bloom>(true);
            _colorAdjustments = _profile.Add<ColorAdjustments>(true);
            _whiteBalance = _profile.Add<WhiteBalance>(true);
            _chromaticAberration = _profile.Add<ChromaticAberration>(true);
            _vignette = _profile.Add<Vignette>(true);
            _tonemapping = _profile.Add<Tonemapping>(true);

            _bloom.threshold.overrideState = true;
            _bloom.intensity.overrideState = true;
            _bloom.scatter.overrideState = true;
            _bloom.highQualityFiltering.overrideState = true;
            _bloom.scatter.value = 0.62f;
            _bloom.highQualityFiltering.value = true;

            _colorAdjustments.postExposure.overrideState = true;
            _colorAdjustments.contrast.overrideState = true;
            _colorAdjustments.saturation.overrideState = true;
            // Neutral 色调映射保留中间调亮度，配合适度曝光与对比拉开层次。
            _colorAdjustments.postExposure.value = 0.66f;
            _colorAdjustments.contrast.value = 18f;
            _colorAdjustments.saturation.value = 8f;

            _whiteBalance.temperature.overrideState = true;
            _whiteBalance.tint.overrideState = true;
            _whiteBalance.temperature.value = 5f;
            _whiteBalance.tint.value = 0f;

            _chromaticAberration.intensity.overrideState = true;
            _chromaticAberration.intensity.value = 0.035f;

            _vignette.intensity.overrideState = true;
            _vignette.smoothness.overrideState = true;
            _vignette.color.overrideState = true;
            _vignette.color.value = Color.black;
            _vignette.smoothness.value = 0.82f;

            _tonemapping.mode.overrideState = true;
            _tonemapping.mode.value = TonemappingMode.Neutral;

            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 100f;
            _volume.weight = 1f;
            _volume.sharedProfile = _profile;
        }

        /// <summary>保留旧调用入口，受击时不再叠加全屏红色遮罩。</summary>
        public void PulseDamage(float amount)
        {
        }

        /// <summary>保留旧调用入口，低血量提示继续由 HUD 承担。</summary>
        public void SetLowHealth(float normalized)
        {
        }

        public void ResetEffect()
        {
        }

        private void LateUpdate()
        {
            GraphicsPreset preset = GraphicsQualityProfile.ResolveCurrent();
            if (preset != _appliedPreset)
            {
                _appliedPreset = preset;
                ApplyProfile(GraphicsQualityProfile.For(preset));
                GraphicsQualityProfile.ApplyEnvironment(preset);
            }
        }

        private void ApplyProfile(GraphicsQualityProfile profile)
        {
            if (profile == null)
                return;
            ActiveQuality = profile.Preset;
            ActiveProfile = profile;
            if (!_bloom || !_colorAdjustments || !_vignette)
                return;
            _bloom.active = profile.BloomEnabled;
            _bloom.intensity.value = profile.BloomEnabled ? profile.BloomIntensity : 0f;
            _bloom.threshold.value = profile.BloomThreshold;
            _chromaticAberration.active = profile.Preset != GraphicsPreset.Low;
            _chromaticAberration.intensity.value = profile.Preset == GraphicsPreset.High ? 0.032f : 0.018f;
            _vignette.intensity.value = profile.Vignette * 0.32f;
            _vignette.smoothness.value = profile.VignetteWidth;
            _colorAdjustments.postExposure.value = profile.Preset == GraphicsPreset.Low ? 0.78f :
                profile.Preset == GraphicsPreset.Medium ? 0.68f : 0.66f;
            _colorAdjustments.contrast.value = profile.Preset == GraphicsPreset.Low ? 14f :
                profile.Preset == GraphicsPreset.Medium ? 16f : 18f;
            _colorAdjustments.saturation.value = profile.Preset == GraphicsPreset.High ? 8f :
                profile.Preset == GraphicsPreset.Medium ? 6f : 3f;
            _whiteBalance.temperature.value = 5f;
            _whiteBalance.tint.value = 0f;
            _tonemapping.mode.value = TonemappingMode.Neutral;
        }
    }
}
