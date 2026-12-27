using System;
using System.Collections.Generic;
using UnityEngine;

namespace BreachProtocol
{
    /// <summary>
    /// 在启动时用多层包络、噪声和机械脉冲合成音效，不依赖外部音频资源。
    /// 所有随机种子均为固定值，保证每次启动得到相同的波形。
    /// </summary>
    internal static class ProceduralSfx
    {
        internal const int SampleRate = 44100;

        private enum NoiseMode
        {
            White,
            LowPass,
            HighPass
        }

        internal static Dictionary<Sfx, AudioClip> BuildAll()
        {
            Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
            Sfx[] values = (Sfx[])Enum.GetValues(typeof(Sfx));
            for (int i = 0; i < values.Length; i++)
            {
                Sfx sfx = values[i];
                float[] samples = BuildSamples(sfx);
                AudioClip clip = AudioClip.Create(ClipName(sfx), samples.Length, 1, SampleRate, false);
                clip.SetData(samples, 0);
                clips[sfx] = clip;
            }
            return clips;
        }

        private static float[] BuildSamples(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.RifleShot:
                {
                    float[] data = Buffer(0.26f);
                    AddNoise(data, 0f, 0.07f, 2.20f, 0.0004f, 75f, 1800f, NoiseMode.HighPass, 1101);
                    AddTone(data, 0f, 0.14f, 175f, 62f, 0.32f, 0.0007f, 45f, 0.22f);
                    AddNoise(data, 0f, 0.16f, 0.34f, 0.0008f, 40f, 3600f, NoiseMode.LowPass, 1102);
                    AddTone(data, 0f, 0.07f, 1550f, 1180f, 0.80f, 0.0003f, 45f);
                    AddNoise(data, 0.045f, 0.21f, 0.16f, 0.006f, 16f, 900f, NoiseMode.LowPass, 1103);
                    Finish(data, 0.86f, 0.018f, 3.2f);
                    return data;
                }
                case Sfx.PistolShot:
                {
                    float[] data = Buffer(0.20f);
                    AddNoise(data, 0f, 0.045f, 2.00f, 0.0003f, 95f, 2400f, NoiseMode.HighPass, 1201);
                    AddTone(data, 0f, 0.11f, 250f, 105f, 0.28f, 0.0005f, 50f, 0.16f);
                    AddNoise(data, 0f, 0.12f, 0.22f, 0.0006f, 54f, 3200f, NoiseMode.LowPass, 1202);
                    AddTone(data, 0f, 0.045f, 2200f, 1500f, 0.70f, 0.0002f, 65f);
                    AddNoise(data, 0.035f, 0.12f, 0.10f, 0.004f, 18f, 1200f, NoiseMode.LowPass, 1203);
                    Finish(data, 0.84f, 0.016f, 3.4f);
                    return data;
                }
                case Sfx.ShotgunShot:
                {
                    float[] data = Buffer(0.34f);
                    AddNoise(data, 0f, 0.095f, 2.65f, 0.0005f, 58f, 1500f, NoiseMode.HighPass, 1251);
                    AddTone(data, 0f, 0.18f, 155f, 52f, 0.46f, 0.0008f, 32f, 0.28f);
                    AddNoise(data, 0f, 0.24f, 0.52f, 0.0012f, 24f, 2300f, NoiseMode.LowPass, 1252);
                    AddTone(data, 0f, 0.055f, 1250f, 760f, 0.68f, 0.0003f, 42f, 0.12f);
                    Finish(data, 0.90f, 0.012f, 3.2f);
                    return data;
                }
                case Sfx.RailShot:
                {
                    float[] data = Buffer(0.62f);
                    AddNoise(data, 0f, 0.08f, 2.35f, 0.0004f, 72f, 1900f, NoiseMode.HighPass, 1271);
                    AddTone(data, 0f, 0.30f, 1780f, 520f, 0.56f, 0.0005f, 8.2f, 0.18f);
                    AddTone(data, 0f, 0.34f, 92f, 38f, 0.62f, 0.001f, 7.5f, 0.24f);
                    AddNoise(data, 0.03f, 0.48f, 0.26f, 0.008f, 5.5f, 3600f, NoiseMode.LowPass, 1272);
                    AddTone(data, 0.05f, 0.30f, 2360f, 1900f, 0.20f, 0.004f, 6.8f);
                    Finish(data, 0.88f, 0.035f, 3.0f);
                    return data;
                }
                case Sfx.EnemyShot:
                {
                    float[] data = Buffer(0.28f);
                    AddNoise(data, 0f, 0.07f, 1.90f, 0.0005f, 60f, 1400f, NoiseMode.HighPass, 1301);
                    AddTone(data, 0f, 0.18f, 130f, 58f, 0.38f, 0.0008f, 35f, 0.25f);
                    AddNoise(data, 0f, 0.20f, 0.34f, 0.001f, 30f, 2400f, NoiseMode.LowPass, 1302);
                    AddTone(data, 0f, 0.08f, 780f, 520f, 0.70f, 0.0003f, 36f, 0.16f);
                    AddNoise(data, 0.055f, 0.22f, 0.20f, 0.008f, 13f, 700f, NoiseMode.LowPass, 1303);
                    Finish(data, 0.83f, 0.024f, 3.0f);
                    return data;
                }
                case Sfx.Hit:
                {
                    float[] data = Buffer(0.09f);
                    AddNoise(data, 0f, 0.028f, 0.76f, 0.0002f, 150f, 2600f, NoiseMode.HighPass, 1401);
                    AddTone(data, 0f, 0.07f, 1750f, 1250f, 0.66f, 0.0003f, 80f);
                    AddTone(data, 0f, 0.05f, 420f, 300f, 0.30f, 0.0005f, 55f);
                    Finish(data, 0.78f, 0.01f, 3.0f);
                    return data;
                }
                case Sfx.Headshot:
                {
                    float[] data = Buffer(0.22f);
                    AddNoise(data, 0f, 0.04f, 1.10f, 0.0002f, 115f, 3200f, NoiseMode.HighPass, 1501);
                    AddTone(data, 0f, 0.18f, 2350f, 1800f, 0.85f, 0.0003f, 42f, 0.10f);
                    AddTone(data, 0f, 0.16f, 1180f, 920f, 0.45f, 0.0005f, 60f);
                    AddTone(data, 0f, 0.14f, 150f, 80f, 0.32f, 0.0008f, 30f, 0.18f);
                    AddNoise(data, 0.035f, 0.16f, 0.18f, 0.004f, 20f, 3000f, NoiseMode.LowPass, 1502);
                    Finish(data, 0.86f, 0.018f, 3.0f);
                    return data;
                }
                case Sfx.Reload:
                {
                    float[] data = Buffer(0.48f);
                    AddMechanicalClack(data, 0f, 0.60f, 420f, 240f, 1400f, 1601);
                    AddMechanicalClack(data, 0.11f, 0.56f, 680f, 420f, 1200f, 1602);
                    AddNoise(data, 0.22f, 0.09f, 0.36f, 0.002f, 38f, 1800f, NoiseMode.HighPass, 1603);
                    AddTone(data, 0.22f, 0.09f, 820f, 520f, 0.24f, 0.002f, 42f);
                    AddMechanicalClack(data, 0.34f, 0.60f, 520f, 260f, 1400f, 1604);
                    AddTone(data, 0.34f, 0.10f, 170f, 92f, 0.34f, 0.001f, 32f);
                    AddNoise(data, 0f, 0.44f, 0.08f, 0.02f, 5f, 700f, NoiseMode.LowPass, 1605);
                    Finish(data, 0.80f, 0.02f, 2.0f);
                    return data;
                }
                case Sfx.Ability:
                {
                    float[] data = Buffer(0.56f);
                    AddNoise(data, 0f, 0.55f, 0.38f, 0.03f, 5.5f, 1800f, NoiseMode.HighPass, 1701);
                    AddTone(data, 0f, 0.55f, 180f, 520f, 0.55f, 0.03f, 4.8f, 0.22f);
                    AddTone(data, 0f, 0.50f, 360f, 1040f, 0.28f, 0.04f, 7f);
                    AddTone(data, 0f, 0.42f, 82f, 130f, 0.45f, 0.015f, 8f, 0.12f);
                    Finish(data, 0.84f, 0.05f, 1.4f);
                    return data;
                }
                case Sfx.Pickup:
                {
                    float[] data = Buffer(0.34f);
                    AddTone(data, 0f, 0.22f, 523.25f, 523.25f, 0.55f, 0.002f, 9f, 0.08f);
                    AddTone(data, 0.08f, 0.25f, 783.99f, 783.99f, 0.50f, 0.002f, 8f, 0.06f);
                    AddTone(data, 0.08f, 0.24f, 1568f, 1568f, 0.20f, 0.004f, 12f);
                    AddNoise(data, 0.07f, 0.12f, 0.10f, 0.004f, 24f, 3500f, NoiseMode.HighPass, 1801);
                    Finish(data, 0.78f, 0.025f, 1.0f);
                    return data;
                }
                case Sfx.Hurt:
                {
                    float[] data = Buffer(0.22f);
                    AddNoise(data, 0f, 0.08f, 0.70f, 0.0008f, 55f, 1200f, NoiseMode.LowPass, 1901);
                    AddTone(data, 0f, 0.19f, 130f, 62f, 0.80f, 0.0008f, 28f, 0.25f);
                    AddTone(data, 0f, 0.08f, 300f, 170f, 0.30f, 0.0005f, 40f);
                    AddNoise(data, 0f, 0.022f, 0.34f, 0.0003f, 120f, 1800f, NoiseMode.HighPass, 1902);
                    Finish(data, 0.82f, 0.02f, 2.5f);
                    return data;
                }
                case Sfx.Warning:
                {
                    float[] data = Buffer(0.62f);
                    AddWarningPip(data, 0f);
                    AddWarningPip(data, 0.19f);
                    AddTone(data, 0f, 0.11f, 110f, 96f, 0.26f, 0.002f, 24f, 0.12f);
                    AddTone(data, 0.19f, 0.12f, 110f, 92f, 0.26f, 0.002f, 24f, 0.12f);
                    Finish(data, 0.85f, 0.035f, 2.0f);
                    return data;
                }
                case Sfx.Victory:
                {
                    float[] data = Buffer(1.25f);
                    AddTone(data, 0f, 0.55f, 392f, 392f, 0.42f, 0.006f, 4f, 0.12f);
                    AddTone(data, 0.16f, 0.65f, 523.25f, 523.25f, 0.42f, 0.006f, 4f, 0.10f);
                    AddTone(data, 0.32f, 0.80f, 659.25f, 659.25f, 0.46f, 0.006f, 3.8f, 0.10f);
                    AddTone(data, 0.32f, 0.78f, 1318.5f, 1318.5f, 0.20f, 0.01f, 5f);
                    AddTone(data, 0f, 1.15f, 98f, 98f, 0.20f, 0.02f, 2.4f, 0.08f);
                    AddNoise(data, 0.05f, 1.0f, 0.08f, 0.05f, 3f, 4500f, NoiseMode.HighPass, 2001);
                    Finish(data, 0.82f, 0.07f, 1.8f);
                    return data;
                }
                case Sfx.Defeat:
                {
                    float[] data = Buffer(1.10f);
                    AddTone(data, 0f, 0.45f, 196f, 196f, 0.46f, 0.01f, 4f, 0.18f);
                    AddTone(data, 0.20f, 0.55f, 146.83f, 146.83f, 0.44f, 0.01f, 3.8f, 0.16f);
                    AddTone(data, 0.42f, 0.65f, 98f, 98f, 0.48f, 0.012f, 3.2f, 0.20f);
                    AddTone(data, 0.40f, 0.68f, 65.4f, 65.4f, 0.32f, 0.02f, 2.8f);
                    AddNoise(data, 0f, 1.0f, 0.18f, 0.03f, 2.6f, 600f, NoiseMode.LowPass, 2101);
                    Finish(data, 0.80f, 0.09f, 1.3f);
                    return data;
                }
                default:
                    return Buffer(0.05f);
            }
        }

        private static void AddWarningPip(float[] data, float start)
        {
            AddTone(data, start, 0.13f, 880f, 880f, 0.64f, 0.002f, 15f, 0.25f);
            AddTone(data, start, 0.13f, 440f, 440f, 0.24f, 0.002f, 18f);
            AddNoise(data, start, 0.025f, 0.12f, 0.0004f, 110f, 3000f, NoiseMode.HighPass,
                2000 + (int)(start * 1000f));
        }

        private static void AddMechanicalClack(float[] data, float start, float amplitude, float toneStart,
            float toneEnd, float noiseCutoff, int seed)
        {
            AddNoise(data, start, 0.045f, 0.55f * amplitude, 0.0003f, 95f, noiseCutoff,
                NoiseMode.HighPass, seed);
            AddTone(data, start, 0.06f, toneStart, toneEnd, 0.35f * amplitude, 0.0004f, 65f, 0.12f);
        }

        private static void AddTone(float[] data, float startSeconds, float durationSeconds,
            float startFrequency, float endFrequency, float amplitude, float attackSeconds,
            float decayRate, float thirdHarmonic = 0f)
        {
            int start = Mathf.Clamp(Mathf.RoundToInt(startSeconds * SampleRate), 0, data.Length);
            int count = Mathf.Min(Mathf.Max(1, Mathf.CeilToInt(durationSeconds * SampleRate)),
                data.Length - start);
            if (count <= 0)
                return;
            double phase = 0d;
            float releaseSeconds = Mathf.Min(0.012f, durationSeconds * 0.25f);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float normalized = count > 1 ? i / (float)(count - 1) : 0f;
                float attack = attackSeconds <= 0f ? 1f : Mathf.Clamp01(t / attackSeconds);
                float release = releaseSeconds <= 0f ? 1f :
                    Mathf.Clamp01((durationSeconds - t) / releaseSeconds);
                float frequency = Mathf.Lerp(startFrequency, endFrequency, normalized);
                phase += 2d * Math.PI * frequency / SampleRate;
                float wave = (float)Math.Sin(phase);
                if (Mathf.Abs(thirdHarmonic) > 0.0001f)
                    wave += thirdHarmonic * (float)Math.Sin(phase * 3d);
                float envelope = attack * Mathf.Exp(-decayRate * t) * release;
                data[start + i] += wave * amplitude * envelope;
            }
        }

        private static void AddNoise(float[] data, float startSeconds, float durationSeconds,
            float amplitude, float attackSeconds, float decayRate, float cutoffFrequency,
            NoiseMode mode, int seed)
        {
            int start = Mathf.Clamp(Mathf.RoundToInt(startSeconds * SampleRate), 0, data.Length);
            int count = Mathf.Min(Mathf.Max(1, Mathf.CeilToInt(durationSeconds * SampleRate)),
                data.Length - start);
            if (count <= 0)
                return;
            System.Random random = new System.Random(seed);
            float lowPass = 0f;
            float alpha = cutoffFrequency <= 0f || cutoffFrequency >= SampleRate * 0.5f
                ? 1f
                : 1f - Mathf.Exp(-2f * Mathf.PI * cutoffFrequency / SampleRate);
            float releaseSeconds = Mathf.Min(0.012f, durationSeconds * 0.25f);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float raw = (float)(random.NextDouble() * 2d - 1d);
                lowPass += alpha * (raw - lowPass);
                float colored = mode == NoiseMode.LowPass ? lowPass :
                    mode == NoiseMode.HighPass ? raw - lowPass : raw;
                float attack = attackSeconds <= 0f ? 1f : Mathf.Clamp01(t / attackSeconds);
                float release = releaseSeconds <= 0f ? 1f :
                    Mathf.Clamp01((durationSeconds - t) / releaseSeconds);
                float envelope = attack * Mathf.Exp(-decayRate * t) * release;
                data[start + i] += colored * amplitude * envelope;
            }
        }

        private static float[] Buffer(float durationSeconds)
        {
            return new float[Mathf.Max(1, Mathf.CeilToInt(durationSeconds * SampleRate))];
        }

        private static void Finish(float[] data, float targetPeak, float fadeSeconds, float saturationDrive)
        {
            ApplyDcBlock(data);
            int fadeSamples = Mathf.Min(data.Length, Mathf.Max(1, Mathf.CeilToInt(fadeSeconds * SampleRate)));
            int fadeStart = data.Length - fadeSamples;
            for (int i = 0; i < fadeSamples; i++)
            {
                float progress = fadeSamples > 1 ? i / (float)(fadeSamples - 1) : 1f;
                data[fadeStart + i] *= 1f - progress;
            }

            float peak = 0f;
            for (int i = 0; i < data.Length; i++)
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            if (peak <= 0.0000001f)
                return;
            if (saturationDrive > 1.001f)
            {
                double denominator = Math.Tanh(saturationDrive);
                for (int i = 0; i < data.Length; i++)
                {
                    double normalized = data[i] / peak;
                    data[i] = (float)(Math.Tanh(saturationDrive * normalized) / denominator * targetPeak);
                }
            }
            else
            {
                float gain = targetPeak / peak;
                for (int i = 0; i < data.Length; i++)
                    data[i] *= gain;
            }
        }

        private static void ApplyDcBlock(float[] data)
        {
            if (data.Length == 0)
                return;
            const float cutoff = 20f;
            float rc = 1f / (2f * Mathf.PI * cutoff);
            float dt = 1f / SampleRate;
            float alpha = rc / (rc + dt);
            float previousInput = data[0];
            float previousOutput = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float input = data[i];
                float output = alpha * (previousOutput + input - previousInput);
                data[i] = output;
                previousInput = input;
                previousOutput = output;
            }
        }

        private static string ClipName(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.RifleShot: return "步枪声";
                case Sfx.PistolShot: return "手枪声";
                case Sfx.ShotgunShot: return "霰弹枪声";
                case Sfx.RailShot: return "轨道步枪声";
                case Sfx.EnemyShot: return "敌方枪声";
                case Sfx.Hit: return "命中声";
                case Sfx.Headshot: return "爆头声";
                case Sfx.Reload: return "换弹声";
                case Sfx.Ability: return "技能声";
                case Sfx.Pickup: return "拾取声";
                case Sfx.Hurt: return "受击声";
                case Sfx.Warning: return "预警声";
                case Sfx.Victory: return "胜利声";
                case Sfx.Defeat: return "失败声";
                default: return sfx.ToString();
            }
        }
    }
}
