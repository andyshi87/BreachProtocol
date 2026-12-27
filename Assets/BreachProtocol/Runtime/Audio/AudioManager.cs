using System;
using System.Collections.Generic;
using UnityEngine;

namespace BreachProtocol
{
    public enum Sfx
    {
        RifleShot,
        PistolShot,
        ShotgunShot,
        RailShot,
        EnemyShot,
        Hit,
        Headshot,
        Reload,
        Ability,
        Pickup,
        Hurt,
        Warning,
        Victory,
        Defeat
    }

    public enum AudioChannel
    {
        CombatSfx = 0,
        Music = 1,
        Ambient = 2,
        Ui = 3
    }

    public sealed class AudioManager : MonoBehaviour
    {
        public const int PlanarVoiceCapacity = 12;
        public const int SpatialVoiceCapacity = 16;

        private readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        private readonly List<AudioClip> _proceduralClips = new List<AudioClip>();
        private readonly List<VoiceSlot> _planarVoices = new List<VoiceSlot>(PlanarVoiceCapacity);
        private readonly List<VoiceSlot> _spatialVoices = new List<VoiceSlot>(SpatialVoiceCapacity);
        private double[] _lastPlayedAt = new double[0];
        private GameObject _poolRoot;
        private int _nextPlanarIndex;
        private int _nextSpatialIndex;
        private bool _initialized;
        private AudioSource _ambientSource;
        private AudioSource _musicSource;
        private GameObject _backgroundRoot;
        private bool _combatMix;
        private float _combatSfxVolume = 1f;
        private float _musicVolume = 1f;
        private float _ambientVolume = 1f;
        private float _uiVolume = 1f;

        public bool IsInitialized => _initialized;
        public int TotalVoiceCapacity => PlanarVoiceCapacity + SpatialVoiceCapacity;
        public int StartedPlayCount { get; private set; }
        public int ThrottledPlayCount { get; private set; }
        public int DroppedPlayCount { get; private set; }
        public int PeakActiveVoices { get; private set; }
        public bool UsingGeneratedAssets { get; private set; }
        public int GeneratedClipCount { get; private set; }
        public bool BackgroundLayersStarted => _ambientSource != null && _ambientSource.isPlaying &&
                                               _musicSource != null && _musicSource.isPlaying;
        public float CombatSfxChannelVolume => _combatSfxVolume;
        public float MusicChannelVolume => _musicVolume;
        public float AmbientChannelVolume => _ambientVolume;
        public float UiChannelVolume => _uiVolume;
        public float CurrentMusicOutputVolume => _musicSource ? _musicSource.volume : 0f;
        public float CurrentAmbientOutputVolume => _ambientSource ? _ambientSource.volume : 0f;

        public int ActiveVoiceCount
        {
            get
            {
                double now = Time.unscaledTimeAsDouble;
                int active = 0;
                for (int i = 0; i < _planarVoices.Count; i++)
                {
                    if (_planarVoices[i].EndTime > now)
                        active++;
                }
                for (int i = 0; i < _spatialVoices.Count; i++)
                {
                    if (_spatialVoices[i].EndTime > now)
                        active++;
                }
                return active;
            }
        }

        private sealed class VoiceSlot
        {
            public AudioSource Source;
            public bool IsSpatial;
            public double StartTime;
            public double EndTime;
            public int Priority;
            public Sfx Kind;
        }

        private struct SfxProfile
        {
            public float Gain;
            public int Priority;
            public float MinimumInterval;
            public float MinDistance;
            public float MaxDistance;

            public SfxProfile(float gain, int priority, float minimumInterval,
                float minDistance = 0f, float maxDistance = 0f)
            {
                Gain = gain;
                Priority = priority;
                MinimumInterval = minimumInterval;
                MinDistance = minDistance;
                MaxDistance = maxDistance;
            }
        }

        public void Initialize()
        {
            if (_initialized)
                return;

            _clips.Clear();
            _proceduralClips.Clear();
            GeneratedClipCount = 0;
            Sfx[] kinds = (Sfx[])Enum.GetValues(typeof(Sfx));
            for (int i = 0; i < kinds.Length; i++)
            {
                AudioClip generated = Resources.Load<AudioClip>("Audio/Generated/" + ClipFileName(kinds[i]));
                if (generated)
                {
                    _clips[kinds[i]] = generated;
                    GeneratedClipCount++;
                }
            }
            UsingGeneratedAssets = GeneratedClipCount == kinds.Length;
            if (!UsingGeneratedAssets)
            {
                Dictionary<Sfx, AudioClip> built = ProceduralSfx.BuildAll();
                for (int i = 0; i < kinds.Length; i++)
                {
                    if (_clips.ContainsKey(kinds[i]))
                        continue;
                    if (built.TryGetValue(kinds[i], out AudioClip fallback))
                    {
                        _clips[kinds[i]] = fallback;
                        _proceduralClips.Add(fallback);
                    }
                }
            }

            _lastPlayedAt = new double[Enum.GetValues(typeof(Sfx)).Length];
            for (int i = 0; i < _lastPlayedAt.Length; i++)
                _lastPlayedAt[i] = -1000d;
            BuildVoicePools();
            _initialized = true;
        }

        public void StartBackgroundLayers()
        {
            if (!_initialized)
                return;
            if (!_backgroundRoot)
            {
                _backgroundRoot = new GameObject("背景音乐与环境层");
                _backgroundRoot.transform.SetParent(transform, false);
                _ambientSource = CreateBackgroundSource("工业环境底噪",
                    Resources.Load<AudioClip>("Audio/Generated/ambient_industrial_loop"));
                _musicSource = CreateBackgroundSource("战斗音乐",
                    Resources.Load<AudioClip>("Audio/Generated/music_combat_loop"));
            }
            if (_ambientSource && _ambientSource.clip && !_ambientSource.isPlaying)
                _ambientSource.Play();
            if (_musicSource && _musicSource.clip && !_musicSource.isPlaying)
                _musicSource.Play();
            ApplyBackgroundMix();
        }

        public void SetCombatMix(bool combat)
        {
            _combatMix = combat;
            ApplyBackgroundMix();
        }

        private AudioSource CreateBackgroundSource(string name, AudioClip clip)
        {
            GameObject sourceObject = new GameObject(name);
            sourceObject.transform.SetParent(_backgroundRoot.transform, false);
            AudioSource source = sourceObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = 0f;
            source.priority = 8;
            return source;
        }

        private void ApplyBackgroundMix()
        {
            if (_ambientSource)
                _ambientSource.volume = (_combatMix ? 0.16f : 0.12f) * _ambientVolume;
            if (_musicSource)
                _musicSource.volume = (_combatMix ? 0.28f : 0.20f) * _musicVolume;
        }

        public void SetMasterVolume(float volume)
        {
            AudioListener.volume = Mathf.Clamp01(volume);
        }

        public void SetChannelVolumes(float combatSfx, float music, float ambient, float ui)
        {
            _combatSfxVolume = Mathf.Clamp01(combatSfx);
            _musicVolume = Mathf.Clamp01(music);
            _ambientVolume = Mathf.Clamp01(ambient);
            _uiVolume = Mathf.Clamp01(ui);
            ApplyBackgroundMix();
        }

        public float GetChannelVolume(AudioChannel channel)
        {
            switch (channel)
            {
                case AudioChannel.Music: return _musicVolume;
                case AudioChannel.Ambient: return _ambientVolume;
                case AudioChannel.Ui: return _uiVolume;
                default: return _combatSfxVolume;
            }
        }

        /// <summary>播放不随世界位置变化的玩家反馈或界面提示。</summary>
        public bool Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            return PlayInternal(sfx, false, Vector3.zero, volume, pitch);
        }

        /// <summary>按钮和菜单点击使用独立的界面音量通道。</summary>
        public bool PlayUi(float volume = 0.42f)
        {
            return PlayInternal(Sfx.Pickup, false, Vector3.zero, volume, 1.34f, AudioChannel.Ui, true);
        }

        /// <summary>按世界位置播放枪声、蓄力预警等场景音效。</summary>
        public bool PlayAt(Sfx sfx, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            return PlayInternal(sfx, true, position, volume, pitch);
        }

        public AudioClip GetClip(Sfx sfx)
        {
            return _clips.TryGetValue(sfx, out AudioClip clip) ? clip : null;
        }

        public void ResetDiagnostics()
        {
            StartedPlayCount = 0;
            ThrottledPlayCount = 0;
            DroppedPlayCount = 0;
            PeakActiveVoices = ActiveVoiceCount;
        }

        public void StopAll()
        {
            for (int i = 0; i < _planarVoices.Count; i++)
                StopVoice(_planarVoices[i]);
            for (int i = 0; i < _spatialVoices.Count; i++)
                StopVoice(_spatialVoices[i]);
        }

        public void StopBackgroundLayers()
        {
            if (_ambientSource)
                _ambientSource.Stop();
            if (_musicSource)
                _musicSource.Stop();
        }

        private bool PlayInternal(Sfx sfx, bool spatial, Vector3 position, float volume, float pitch,
            AudioChannel channelOverride = (AudioChannel)(-1), bool bypassThrottle = false)
        {
            if (!_initialized || !_clips.TryGetValue(sfx, out AudioClip clip) || !clip)
                return false;
            int sfxIndex = (int)sfx;
            SfxProfile profile = GetProfile(sfx);
            double now = Time.unscaledTimeAsDouble;
            if (sfxIndex < 0 || sfxIndex >= _lastPlayedAt.Length)
                return false;
            if (!bypassThrottle && now - _lastPlayedAt[sfxIndex] < profile.MinimumInterval)
            {
                ThrottledPlayCount++;
                return false;
            }

            VoiceSlot slot = AcquireVoice(spatial, profile.Priority, now);
            if (slot == null)
            {
                DroppedPlayCount++;
                return false;
            }

            float safePitch = Mathf.Clamp(pitch, 0.65f, 1.45f);
            AudioChannel channel = channelOverride == (AudioChannel)(-1)
                ? ResolveChannel(sfx)
                : channelOverride;
            float safeVolume = Mathf.Clamp01(volume) * profile.Gain * GetChannelVolume(channel);
            AudioSource source = slot.Source;
            source.Stop();
            source.clip = clip;
            source.loop = false;
            source.pitch = safePitch;
            source.volume = safeVolume;
            source.spatialBlend = spatial ? 1f : 0f;
            if (spatial)
            {
                source.transform.position = position;
                source.minDistance = Mathf.Max(0.5f, profile.MinDistance);
                source.maxDistance = Mathf.Max(source.minDistance + 0.5f, profile.MaxDistance);
            }
            source.Play();

            slot.IsSpatial = spatial;
            slot.Kind = sfx;
            slot.Priority = profile.Priority;
            slot.StartTime = now;
            slot.EndTime = now + clip.length / Mathf.Max(0.1f, safePitch);
            if (!bypassThrottle)
                _lastPlayedAt[sfxIndex] = now;
            StartedPlayCount++;
            int active = ActiveVoiceCount;
            if (active > PeakActiveVoices)
                PeakActiveVoices = active;
            return true;
        }

        private static AudioChannel ResolveChannel(Sfx sfx)
        {
            return sfx == Sfx.Victory || sfx == Sfx.Defeat ? AudioChannel.Ui : AudioChannel.CombatSfx;
        }

        private VoiceSlot AcquireVoice(bool spatial, int priority, double now)
        {
            List<VoiceSlot> voices = spatial ? _spatialVoices : _planarVoices;
            int cursor = spatial ? _nextSpatialIndex : _nextPlanarIndex;
            for (int offset = 0; offset < voices.Count; offset++)
            {
                int index = (cursor + offset) % voices.Count;
                if (voices[index].EndTime <= now)
                {
                    AdvanceCursor(spatial, index + 1);
                    return voices[index];
                }
            }

            int victimIndex = -1;
            int lowestPriority = int.MaxValue;
            double oldestStart = double.MaxValue;
            for (int i = 0; i < voices.Count; i++)
            {
                VoiceSlot candidate = voices[i];
                if (candidate.Priority < lowestPriority ||
                    (candidate.Priority == lowestPriority && candidate.StartTime < oldestStart))
                {
                    victimIndex = i;
                    lowestPriority = candidate.Priority;
                    oldestStart = candidate.StartTime;
                }
            }
            if (victimIndex < 0 || priority < lowestPriority)
                return null;
            AdvanceCursor(spatial, victimIndex + 1);
            return voices[victimIndex];
        }

        private void AdvanceCursor(bool spatial, int next)
        {
            if (spatial)
                _nextSpatialIndex = next % Mathf.Max(1, _spatialVoices.Count);
            else
                _nextPlanarIndex = next % Mathf.Max(1, _planarVoices.Count);
        }

        private void BuildVoicePools()
        {
            _planarVoices.Clear();
            _spatialVoices.Clear();
            _poolRoot = new GameObject("音频音源池");
            _poolRoot.transform.SetParent(transform, false);
            for (int i = 0; i < PlanarVoiceCapacity; i++)
                _planarVoices.Add(CreateVoice(i, false));
            for (int i = 0; i < SpatialVoiceCapacity; i++)
                _spatialVoices.Add(CreateVoice(i, true));
        }

        private VoiceSlot CreateVoice(int index, bool spatial)
        {
            GameObject voiceObject = new GameObject((spatial ? "三维音源 " : "二维音源 ") +
                                                   (index + 1).ToString("00"));
            voiceObject.transform.SetParent(_poolRoot.transform, false);
            AudioSource source = voiceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.volume = 0f;
            source.spatialBlend = spatial ? 1f : 0f;
            source.dopplerLevel = 0f;
            source.spread = 0f;
            source.reverbZoneMix = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 3f;
            source.maxDistance = 42f;
            source.priority = 128;
            return new VoiceSlot { Source = source, IsSpatial = spatial };
        }

        private static void StopVoice(VoiceSlot voice)
        {
            if (voice == null || !voice.Source)
                return;
            voice.Source.Stop();
            voice.Source.clip = null;
            voice.EndTime = 0d;
        }

        private static SfxProfile GetProfile(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.RifleShot:
                    return new SfxProfile(0.90f, 62, 0.028f, 3f, 40f);
                case Sfx.PistolShot:
                    return new SfxProfile(0.90f, 64, 0.04f, 3f, 38f);
                case Sfx.ShotgunShot:
                    return new SfxProfile(0.96f, 52, 0.055f, 3f, 46f);
                case Sfx.RailShot:
                    return new SfxProfile(1f, 50, 0.065f, 4f, 52f);
                case Sfx.EnemyShot:
                    return new SfxProfile(0.92f, 58, 0.035f, 3f, 42f);
                case Sfx.Hit:
                    return new SfxProfile(0.82f, 78, 0.035f);
                case Sfx.Headshot:
                    return new SfxProfile(0.88f, 92, 0.045f);
                case Sfx.Reload:
                    return new SfxProfile(0.82f, 72, 0.12f);
                case Sfx.Ability:
                    return new SfxProfile(0.86f, 80, 0.08f);
                case Sfx.Pickup:
                    return new SfxProfile(0.80f, 75, 0.08f);
                case Sfx.Hurt:
                    return new SfxProfile(0.86f, 88, 0.08f);
                case Sfx.Warning:
                    return new SfxProfile(0.95f, 96, 0.25f, 4f, 46f);
                case Sfx.Victory:
                    return new SfxProfile(0.90f, 100, 0.5f);
                case Sfx.Defeat:
                    return new SfxProfile(0.90f, 100, 0.5f);
                default:
                    return new SfxProfile(0.85f, 60, 0.05f);
            }
        }

        private void OnDestroy()
        {
            foreach (AudioClip clip in _proceduralClips)
            {
                if (!clip)
                    continue;
                if (Application.isPlaying)
                    Destroy(clip);
                else
                    DestroyImmediate(clip);
            }
            _proceduralClips.Clear();
            _clips.Clear();
        }

        private static string ClipFileName(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.RifleShot: return "rifle_shot";
                case Sfx.PistolShot: return "pistol_shot";
                case Sfx.ShotgunShot: return "shotgun_shot";
                case Sfx.RailShot: return "rail_shot";
                case Sfx.EnemyShot: return "enemy_shot";
                case Sfx.Hit: return "hit";
                case Sfx.Headshot: return "headshot";
                case Sfx.Reload: return "reload";
                case Sfx.Ability: return "ability";
                case Sfx.Pickup: return "pickup";
                case Sfx.Hurt: return "hurt";
                case Sfx.Warning: return "warning";
                case Sfx.Victory: return "victory";
                case Sfx.Defeat: return "defeat";
                default: return sfx.ToString().ToLowerInvariant();
            }
        }
    }
}
