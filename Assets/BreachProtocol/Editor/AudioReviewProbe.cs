using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BreachProtocol.EditorTools
{
    /// <summary>
    /// 导出当前运行时合成音效和音源池快照，供改动前后对比与人工试听。
    /// 本工具只创建临时的内存音频对象，不保存或修改工程资源。
    /// </summary>
    public static class AudioReviewProbe
    {
        [Serializable]
        private sealed class ClipMetric
        {
            public string name;
            public int channels;
            public int frequency;
            public int sampleCount;
            public float durationSeconds;
            public float peak;
            public float rms;
            public float crestDb;
            public int clippedSamples;
            public float dcOffset;
            public int zeroCrossings;
        }

        [Serializable]
        private sealed class ReviewReport
        {
            public string label;
            public string capturedAtUtc;
            public float initializeMilliseconds;
            public int audioSourceCount;
            public int planarSourceCount;
            public int spatialSourceCount;
            public int clipCount;
            public ClipMetric[] clips;
        }

        public static void Capture()
        {
            string label = ReadArgument("-bpAudioLabel", "current").Trim();
            if (string.IsNullOrEmpty(label))
                label = "current";
            foreach (char invalid in Path.GetInvalidFileNameChars())
                label = label.Replace(invalid, '_');

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputDirectory = Path.Combine(projectRoot, "TestResults", "AudioReview", label);
            string wavDirectory = Path.Combine(outputDirectory, "wav");
            Directory.CreateDirectory(wavDirectory);

            GameObject probeObject = new GameObject("音频诊断临时对象");
            try
            {
                AudioManager manager = probeObject.AddComponent<AudioManager>();
                Stopwatch stopwatch = Stopwatch.StartNew();
                manager.Initialize();
                stopwatch.Stop();

                FieldInfo clipsField = typeof(AudioManager).GetField("_clips",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Dictionary<Sfx, AudioClip> clips =
                    clipsField != null ? clipsField.GetValue(manager) as Dictionary<Sfx, AudioClip> : null;
                if (clips == null)
                    throw new InvalidOperationException("无法读取 AudioManager 的音频片段集合。");

                Sfx[] values = (Sfx[])Enum.GetValues(typeof(Sfx));
                List<ClipMetric> metrics = new List<ClipMetric>(values.Length);
                foreach (Sfx sfx in values)
                {
                    if (!clips.TryGetValue(sfx, out AudioClip clip) || !clip)
                        throw new InvalidOperationException("缺少音效片段：" + sfx);
                    float[] samples = ReadSamples(clip);
                    ClipMetric metric = Measure(sfx, clip, samples);
                    metrics.Add(metric);
                    WriteWav(Path.Combine(wavDirectory, sfx + ".wav"), samples, clip.frequency);
                }

                AudioSource[] sources = probeObject.GetComponentsInChildren<AudioSource>(true);
                int spatialCount = 0;
                foreach (AudioSource source in sources)
                {
                    if (source.spatialBlend > 0.5f)
                        spatialCount++;
                }

                ReviewReport report = new ReviewReport
                {
                    label = label,
                    capturedAtUtc = DateTime.UtcNow.ToString("o"),
                    initializeMilliseconds = (float)stopwatch.Elapsed.TotalMilliseconds,
                    audioSourceCount = sources.Length,
                    planarSourceCount = sources.Length - spatialCount,
                    spatialSourceCount = spatialCount,
                    clipCount = metrics.Count,
                    clips = metrics.ToArray()
                };

                File.WriteAllText(Path.Combine(outputDirectory, "report.json"),
                    JsonUtility.ToJson(report, true), new UTF8Encoding(false));
                WriteSummary(Path.Combine(outputDirectory, "summary.txt"), report);
                UnityEngine.Debug.Log("音频诊断快照已导出：" + outputDirectory);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(probeObject);
            }
        }

        private static ClipMetric Measure(Sfx sfx, AudioClip clip, float[] samples)
        {
            float peak = 0f;
            double sumSquares = 0d;
            double sum = 0d;
            int clipped = 0;
            int zeroCrossings = 0;
            int previousSign = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float sample = samples[i];
                float magnitude = Mathf.Abs(sample);
                if (magnitude > peak)
                    peak = magnitude;
                if (magnitude >= 0.999f)
                    clipped++;
                sumSquares += sample * sample;
                sum += sample;
                int sign = sample > 0.000001f ? 1 : sample < -0.000001f ? -1 : 0;
                if (sign != 0)
                {
                    if (previousSign != 0 && sign != previousSign)
                        zeroCrossings++;
                    previousSign = sign;
                }
            }

            float rms = samples.Length > 0 ? Mathf.Sqrt((float)(sumSquares / samples.Length)) : 0f;
            float crestDb = rms > 0.0000001f ? 20f * Mathf.Log10(Mathf.Max(peak, 0.0000001f) / rms) : 0f;
            return new ClipMetric
            {
                name = sfx.ToString(),
                channels = clip.channels,
                frequency = clip.frequency,
                sampleCount = clip.samples,
                durationSeconds = clip.length,
                peak = peak,
                rms = rms,
                crestDb = crestDb,
                clippedSamples = clipped,
                dcOffset = samples.Length > 0 ? Mathf.Abs((float)(sum / samples.Length)) : 0f,
                zeroCrossings = zeroCrossings
            };
        }

        private static float[] ReadSamples(AudioClip clip)
        {
            float[] samples = new float[clip.samples * clip.channels];
            if (!clip.GetData(samples, 0))
                throw new InvalidOperationException("无法读取音频采样：" + clip.name);
            return samples;
        }

        private static void WriteWav(string path, float[] samples, int sampleRate)
        {
            using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.ASCII))
            {
                int dataBytes = samples.Length * 2;
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataBytes);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);
                for (int i = 0; i < samples.Length; i++)
                {
                    float clamped = Mathf.Clamp(samples[i], -1f, 1f);
                    writer.Write((short)Mathf.RoundToInt(clamped * 32767f));
                }
            }
        }

        private static void WriteSummary(string path, ReviewReport report)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("标签=" + report.label);
            builder.AppendLine("初始化耗时毫秒=" + report.initializeMilliseconds.ToString("0.000"));
            builder.AppendLine("音效数量=" + report.clipCount);
            builder.AppendLine("音源总数=" + report.audioSourceCount);
            builder.AppendLine("二维音源数=" + report.planarSourceCount);
            builder.AppendLine("三维音源数=" + report.spatialSourceCount);
            foreach (ClipMetric clip in report.clips)
            {
                builder.AppendLine(string.Format(
                    "{0} 时长={1:0.000}s 峰值={2:0.000} 均方根={3:0.000} 峰值因数={4:0.0}dB 削波样本={5} 直流偏移={6:0.000000} 过零={7}",
                    clip.name, clip.durationSeconds, clip.peak, clip.rms, clip.crestDb, clip.clippedSamples,
                    clip.dcOffset, clip.zeroCrossings));
            }
            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
        }

        private static string ReadArgument(string name, string fallback)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (string.Equals(arguments[i], name, StringComparison.OrdinalIgnoreCase))
                    return arguments[i + 1];
            }
            return fallback;
        }
    }
}
