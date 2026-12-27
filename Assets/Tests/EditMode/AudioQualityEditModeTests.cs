using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class AudioQualityEditModeTests
    {
        private GameObject _root;
        private AudioManager _audio;

        [SetUp]
        public void 创建音频管理器()
        {
            _root = new GameObject("音频测试对象");
            _audio = _root.AddComponent<AudioManager>();
            _audio.Initialize();
        }

        [TearDown]
        public void 清理音频管理器()
        {
            if (_root)
                UnityEngine.Object.DestroyImmediate(_root);
        }

        [Test]
        public void 全部音效均可读取且没有削波或明显直流偏移()
        {
            Sfx[] kinds = (Sfx[])Enum.GetValues(typeof(Sfx));
            Assert.That(kinds.Length, Is.EqualTo(14));
            Assert.That(_audio.UsingGeneratedAssets, Is.True, "应优先使用重新制作的 WAV 音源");
            Assert.That(_audio.GeneratedClipCount, Is.EqualTo(14));
            foreach (Sfx kind in kinds)
            {
                AudioClip clip = _audio.GetClip(kind);
                bool allowStereo = kind == Sfx.Victory || kind == Sfx.Defeat;
                Assert.That(clip, Is.Not.Null, kind.ToString());
                Assert.That(clip.channels, Is.EqualTo(allowStereo ? 2 : 1),
                    kind + (allowStereo ? " 应保留立体声乐句" : " 应保持单声道以支持三维定位"));
                Assert.That(clip.frequency, Is.EqualTo(44100), kind.ToString());
                Assert.That(clip.samples, Is.GreaterThan(0), kind.ToString());

                float[] samples = new float[clip.samples * clip.channels];
                Assert.That(clip.GetData(samples, 0), Is.True, kind + " 采样读取失败");
                float peak = 0f;
                double sum = 0d;
                double sumSquares = 0d;
                int clipped = 0;
                for (int i = 0; i < samples.Length; i++)
                {
                    float sample = samples[i];
                    Assert.That(float.IsNaN(sample) || float.IsInfinity(sample), Is.False,
                        kind + " 含有非法采样");
                    float magnitude = Mathf.Abs(sample);
                    peak = Mathf.Max(peak, magnitude);
                    if (magnitude >= 0.999f)
                        clipped++;
                    sum += sample;
                    sumSquares += sample * sample;
                }

                double rms = Math.Sqrt(sumSquares / samples.Length);
                double dc = Math.Abs(sum / samples.Length);
                Assert.That(clipped, Is.Zero, kind + " 不得出现削波样本");
                Assert.That(peak, Is.InRange(0.70f, 0.90f), kind + " 峰值应统一在安全范围");
                Assert.That(rms, Is.GreaterThan(0.025d), kind + " 输出过轻或近似静音");
                Assert.That(dc, Is.LessThan(0.002d), kind + " 直流偏移过大");
            }
        }

        [Test]
        public void 工业环境与战斗音乐资源齐全并可独立加载()
        {
            AudioClip ambient = Resources.Load<AudioClip>("Audio/Generated/ambient_industrial_loop");
            AudioClip music = Resources.Load<AudioClip>("Audio/Generated/music_combat_loop");
            Assert.That(ambient, Is.Not.Null);
            Assert.That(music, Is.Not.Null);
            Assert.That(ambient.length, Is.GreaterThanOrEqualTo(15f));
            Assert.That(music.length, Is.GreaterThanOrEqualTo(23f));
            Assert.That(ambient.channels, Is.EqualTo(2));
            Assert.That(music.channels, Is.EqualTo(2));
            Assert.That(_audio.GetClip(Sfx.RailShot).length, Is.GreaterThanOrEqualTo(0.95f));
        }

        [Test]
        public void 分类音量分别作用于战斗音效音乐环境与界面()
        {
            _audio.SetChannelVolumes(0.25f, 0.40f, 0.50f, 0.60f);
            Assert.That(_audio.CombatSfxChannelVolume, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(_audio.MusicChannelVolume, Is.EqualTo(0.40f).Within(0.001f));
            Assert.That(_audio.AmbientChannelVolume, Is.EqualTo(0.50f).Within(0.001f));
            Assert.That(_audio.UiChannelVolume, Is.EqualTo(0.60f).Within(0.001f));
            _audio.StartBackgroundLayers();
            _audio.SetCombatMix(true);
            Assert.That(_audio.CurrentMusicOutputVolume, Is.EqualTo(0.28f * 0.40f).Within(0.001f),
                "音乐输出应乘音乐分类音量");
            Assert.That(_audio.CurrentAmbientOutputVolume, Is.EqualTo(0.16f * 0.50f).Within(0.001f),
                "环境层输出应乘环境分类音量");
            Assert.That(_audio.PlayUi(0.4f), Is.True, "界面点击音应走独立通道并可从素材播放");
        }

        [Test]
        public void 分类音量设置可保存并在读取后清理越界值()
        {
            GameSettings original = GameSettings.Load();
            try
            {
                GameSettings changed = new GameSettings
                {
                    CombatSfxVolume = 0.31f,
                    MusicVolume = 0.42f,
                    AmbientVolume = 0.53f,
                    UiVolume = 0.64f
                };
                changed.Save();
                GameSettings loaded = GameSettings.Load();
                Assert.That(loaded.CombatSfxVolume, Is.EqualTo(0.31f).Within(0.001f));
                Assert.That(loaded.MusicVolume, Is.EqualTo(0.42f).Within(0.001f));
                Assert.That(loaded.AmbientVolume, Is.EqualTo(0.53f).Within(0.001f));
                Assert.That(loaded.UiVolume, Is.EqualTo(0.64f).Within(0.001f));
                loaded.CombatSfxVolume = 4f;
                loaded.MusicVolume = -2f;
                loaded.Sanitize();
                Assert.That(loaded.CombatSfxVolume, Is.EqualTo(1f));
                Assert.That(loaded.MusicVolume, Is.EqualTo(0f));
            }
            finally
            {
                original.Save();
            }
        }

        [Test]
        public void 战斗音乐不含短促打击瞬态且响度受控()
        {
            AudioClip music = Resources.Load<AudioClip>("Audio/Generated/music_combat_loop");
            Assert.That(music, Is.Not.Null);
            string path = Path.Combine(Application.dataPath,
                "Resources/Audio/Generated/music_combat_loop.wav");
            float[] mono = ReadWavMono(path, out int sampleRate, out int channels);
            Assert.That(channels, Is.EqualTo(2));
            int frameCount = mono.Length;
            double sumSquares = 0d;
            double differenceSquares = 0d;
            for (int frame = 0; frame < frameCount; frame++)
            {
                sumSquares += mono[frame] * mono[frame];
                if (frame > 0)
                {
                    double difference = mono[frame] - mono[frame - 1];
                    differenceSquares += difference * difference;
                }
            }
            int window = Mathf.Max(1, sampleRate / 50);
            float previousRms = 0f;
            float maxOnset = 0f;
            for (int start = 0; start + window <= frameCount; start += window)
            {
                double windowSquares = 0d;
                for (int frame = start; frame < start + window; frame++)
                    windowSquares += mono[frame] * mono[frame];
                float rms = (float)Math.Sqrt(windowSquares / window);
                // 第一窗衡量的是从静音起播，不能当成循环内部的短促打击。
                if (start > 0)
                    maxOnset = Mathf.Max(maxOnset, rms - previousRms);
                previousRms = rms;
            }
            double overallRms = Math.Sqrt(sumSquares / frameCount);
            double highFrequencyProxy = differenceSquares / sumSquares;
            Assert.That(maxOnset, Is.LessThan(0.12f),
                "战斗音乐仍含短促打击瞬态，容易被听成枪声或撞击声");
            Assert.That(overallRms, Is.LessThan(0.20d),
                "战斗音乐响度过高，容易压过实时枪声和命中反馈");
            Assert.That(highFrequencyProxy, Is.LessThan(0.02d),
                "战斗音乐仍含过多尖锐高频成分，容易与枪声和命中声混淆");
        }

        private static float[] ReadWavMono(string path, out int sampleRate, out int channels)
        {
            byte[] bytes = File.ReadAllBytes(path);
            sampleRate = 0;
            channels = 0;
            int format = 0;
            int dataOffset = -1;
            int dataSize = 0;
            int position = 12;
            while (position + 8 <= bytes.Length)
            {
                string chunkId = Encoding.ASCII.GetString(bytes, position, 4);
                int chunkSize = BitConverter.ToInt32(bytes, position + 4);
                if (chunkId == "fmt ")
                {
                    format = BitConverter.ToInt16(bytes, position + 8);
                    channels = BitConverter.ToInt16(bytes, position + 10);
                    sampleRate = BitConverter.ToInt32(bytes, position + 12);
                }
                else if (chunkId == "data")
                {
                    dataOffset = position + 8;
                    dataSize = chunkSize;
                    break;
                }
                position += 8 + chunkSize + (chunkSize & 1);
            }
            Assert.That(format, Is.EqualTo(1), "音乐源文件应为 PCM WAV");
            Assert.That(dataOffset, Is.GreaterThanOrEqualTo(0));
            Assert.That(channels, Is.GreaterThan(0));
            int frameCount = dataSize / (channels * 2);
            float[] mono = new float[frameCount];
            for (int frame = 0; frame < frameCount; frame++)
            {
                float value = 0f;
                for (int channel = 0; channel < channels; channel++)
                {
                    int offset = dataOffset + (frame * channels + channel) * 2;
                    value += BitConverter.ToInt16(bytes, offset) / 32768f;
                }
                mono[frame] = value / channels;
            }
            return mono;
        }

        [Test]
        public void 关键提示音具有足够时长和可辨识的瞬态结构()
        {
            Assert.That(_audio.GetClip(Sfx.Reload).length, Is.GreaterThanOrEqualTo(0.45f));
            Assert.That(_audio.GetClip(Sfx.Warning).length, Is.GreaterThanOrEqualTo(0.58f));
            Assert.That(_audio.GetClip(Sfx.Victory).length, Is.GreaterThanOrEqualTo(1.1f));
            Assert.That(_audio.GetClip(Sfx.Defeat).length, Is.GreaterThanOrEqualTo(1.0f));

            AudioClip warning = _audio.GetClip(Sfx.Warning);
            float[] samples = new float[warning.samples];
            warning.GetData(samples, 0);
            int firstPipEnergy = 0;
            int secondPipEnergy = 0;
            int firstStart = 0;
            int firstEnd = Mathf.Min(samples.Length, Mathf.RoundToInt(0.15f * warning.frequency));
            int secondStart = Mathf.Min(samples.Length, Mathf.RoundToInt(0.18f * warning.frequency));
            int secondEnd = Mathf.Min(samples.Length, Mathf.RoundToInt(0.30f * warning.frequency));
            for (int i = firstStart; i < firstEnd; i++)
            {
                if (Mathf.Abs(samples[i]) > 0.04f)
                    firstPipEnergy++;
            }
            for (int i = secondStart; i < secondEnd; i++)
            {
                if (Mathf.Abs(samples[i]) > 0.04f)
                    secondPipEnergy++;
            }
            Assert.That(firstPipEnergy, Is.GreaterThan(500), "预警首声应清晰可闻");
            Assert.That(secondPipEnergy, Is.GreaterThan(500), "预警第二声的时间窗应有明确能量");
        }

        [Test]
        public void 相同输入生成的波形完全一致()
        {
            GameObject secondRoot = new GameObject("音频测试对象二");
            try
            {
                AudioManager second = secondRoot.AddComponent<AudioManager>();
                second.Initialize();
                foreach (Sfx kind in (Sfx[])Enum.GetValues(typeof(Sfx)))
                {
                    AudioClip firstClip = _audio.GetClip(kind);
                    AudioClip secondClip = second.GetClip(kind);
                    float[] firstSamples = new float[firstClip.samples * firstClip.channels];
                    float[] secondSamples = new float[secondClip.samples * secondClip.channels];
                    firstClip.GetData(firstSamples, 0);
                    secondClip.GetData(secondSamples, 0);
                    Assert.That(secondSamples.Length, Is.EqualTo(firstSamples.Length), kind.ToString());
                    for (int i = 0; i < firstSamples.Length; i++)
                        Assert.That(secondSamples[i], Is.EqualTo(firstSamples[i]), kind + " 在采样 " + i + " 不一致");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(secondRoot);
            }
        }

        [Test]
        public void 固定音源池包含十二个二维和十六个三维音源()
        {
            AudioSource[] sources = _root.GetComponentsInChildren<AudioSource>(true);
            int planar = 0;
            int spatial = 0;
            foreach (AudioSource source in sources)
            {
                Assert.That(source.playOnAwake, Is.False);
                Assert.That(source.loop, Is.False);
                if (source.spatialBlend < 0.5f)
                {
                    planar++;
                }
                else
                {
                    spatial++;
                    Assert.That(source.dopplerLevel, Is.Zero);
                    Assert.That(source.rolloffMode, Is.EqualTo(AudioRolloffMode.Logarithmic));
                    Assert.That(source.maxDistance, Is.GreaterThan(source.minDistance));
                }
            }
            Assert.That(sources.Length, Is.EqualTo(_audio.TotalVoiceCapacity));
            Assert.That(planar, Is.EqualTo(AudioManager.PlanarVoiceCapacity));
            Assert.That(spatial, Is.EqualTo(AudioManager.SpatialVoiceCapacity));
        }

        [Test]
        public void 主音量继续映射到全局监听音量且零值真正静音()
        {
            float original = AudioListener.volume;
            try
            {
                _audio.SetMasterVolume(0.42f);
                Assert.That(AudioListener.volume, Is.EqualTo(0.42f).Within(0.0001f));
                _audio.SetMasterVolume(0f);
                Assert.That(AudioListener.volume, Is.Zero);
                _audio.SetMasterVolume(2f);
                Assert.That(AudioListener.volume, Is.EqualTo(1f).Within(0.0001f));
            }
            finally
            {
                AudioListener.volume = original;
            }
        }
    }
}
