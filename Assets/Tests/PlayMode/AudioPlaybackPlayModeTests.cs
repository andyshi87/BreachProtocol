using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class AudioPlaybackPlayModeTests
    {
        private GameObject _root;
        private AudioManager _audio;

        [UnitySetUp]
        public IEnumerator 创建音频管理器()
        {
            AudioListener.volume = 1f;
            _root = new GameObject("音频播放测试对象");
            _audio = _root.AddComponent<AudioManager>();
            _audio.Initialize();
            _audio.ResetDiagnostics();
            yield return null;
            Assert.That(_audio.IsInitialized, Is.True);
        }

        [UnityTearDown]
        public IEnumerator 清理音频管理器()
        {
            if (_root)
                Object.Destroy(_root);
            yield return null;
            AudioListener.volume = 1f;
        }

        [UnityTest]
        public IEnumerator 同类反馈按最短间隔限流而不同反馈仍可立即播放()
        {
            Assert.That(_audio.Play(Sfx.Hit), Is.True);
            Assert.That(_audio.Play(Sfx.Hit), Is.False);
            Assert.That(_audio.ThrottledPlayCount, Is.EqualTo(1));
            Assert.That(_audio.Play(Sfx.Headshot), Is.True);
            Assert.That(_audio.ActiveVoiceCount, Is.GreaterThanOrEqualTo(2));
            yield return new WaitForSecondsRealtime(0.06f);
            Assert.That(_audio.Play(Sfx.Hit), Is.True, "超过最短间隔后应允许再次播放");
        }

        [UnityTest]
        public IEnumerator 世界枪声写入三维声源位置并保留独立音高()
        {
            Vector3 position = new Vector3(5f, 1.4f, 7f);
            Assert.That(_audio.PlayAt(Sfx.EnemyShot, position, 0.6f, 0.93f), Is.True);
            yield return null;

            AudioClip enemyClip = _audio.GetClip(Sfx.EnemyShot);
            AudioSource matched = null;
            foreach (AudioSource source in _root.GetComponentsInChildren<AudioSource>(true))
            {
                if (source.clip == enemyClip && source.spatialBlend > 0.9f)
                {
                    matched = source;
                    break;
                }
            }
            Assert.That(matched, Is.Not.Null);
            Assert.That(matched.spatialBlend, Is.EqualTo(1f).Within(0.001f));
            Assert.That(matched.transform.position, Is.EqualTo(position));
            Assert.That(matched.pitch, Is.EqualTo(0.93f).Within(0.0001f));
            Assert.That(matched.volume, Is.GreaterThan(0f));
            Assert.That(matched.maxDistance, Is.GreaterThanOrEqualTo(35f));
        }

        [UnityTest]
        public IEnumerator 连续突发不会超过二维音源池上限且仍复用固定对象()
        {
            foreach (Sfx kind in System.Enum.GetValues(typeof(Sfx)))
                Assert.That(_audio.Play(kind), Is.True, kind.ToString());
            Assert.That(_audio.ActiveVoiceCount, Is.EqualTo(AudioManager.PlanarVoiceCapacity));
            yield return new WaitForSecondsRealtime(0.035f);

            Assert.That(_audio.Play(Sfx.RifleShot), Is.True, "应抢占低优先级音源而不是继续创建新声源");
            Assert.That(_audio.ActiveVoiceCount, Is.LessThanOrEqualTo(AudioManager.PlanarVoiceCapacity));
            Assert.That(_audio.PeakActiveVoices, Is.LessThanOrEqualTo(AudioManager.PlanarVoiceCapacity));
            Assert.That(_root.GetComponentsInChildren<AudioSource>(true).Length,
                Is.EqualTo(_audio.TotalVoiceCapacity));
        }

        [UnityTest]
        public IEnumerator 停止全部后活跃音源归零并可继续复用音源池()
        {
            Assert.That(_audio.Play(Sfx.Reload), Is.True);
            Assert.That(_audio.PlayAt(Sfx.Warning, new Vector3(6f, 1f, 4f)), Is.True);
            Assert.That(_audio.ActiveVoiceCount, Is.EqualTo(2));

            _audio.StopAll();
            Assert.That(_audio.ActiveVoiceCount, Is.Zero);
            Assert.That(_audio.Play(Sfx.Pickup), Is.True);
            Assert.That(_audio.ActiveVoiceCount, Is.EqualTo(1));
            Assert.That(_root.GetComponentsInChildren<AudioSource>(true).Length,
                Is.EqualTo(_audio.TotalVoiceCapacity));
            yield return null;
        }

        [UnityTest]
        public IEnumerator 工业环境与战斗音乐层可启动切混音并停止()
        {
            _audio.StartBackgroundLayers();
            yield return null;

            Assert.That(_audio.BackgroundLayersStarted, Is.True, "环境和战斗背景层都应开始循环播放");
            AudioSource ambient = _root.transform.Find("背景音乐与环境层/工业环境底噪").GetComponent<AudioSource>();
            AudioSource music = _root.transform.Find("背景音乐与环境层/战斗音乐").GetComponent<AudioSource>();
            Assert.That(ambient.loop, Is.True);
            Assert.That(music.loop, Is.True);
            Assert.That(ambient.clip, Is.Not.Null);
            Assert.That(music.clip, Is.Not.Null);
            Assert.That(ambient.volume, Is.GreaterThan(0f));
            Assert.That(music.volume, Is.GreaterThan(0f));
            Assert.That(music.volume, Is.GreaterThan(ambient.volume),
                "背景层应以音乐为主，环境底噪不能压过音乐");

            float ambientQuiet = ambient.volume;
            float musicQuiet = music.volume;
            _audio.SetCombatMix(true);
            Assert.That(ambient.volume, Is.GreaterThan(ambientQuiet), "进入战斗后环境层应抬高但保持克制");
            Assert.That(music.volume, Is.GreaterThan(musicQuiet), "战斗音乐应高于主菜单混音");
            Assert.That(music.volume, Is.GreaterThan(ambient.volume),
                "战斗混音仍应以音乐为主，环境底噪不能压过音乐");

            _audio.StopBackgroundLayers();
            yield return null;
            Assert.That(_audio.BackgroundLayersStarted, Is.False);
            Assert.That(_root.GetComponentsInChildren<AudioSource>(true).Length,
                Is.EqualTo(_audio.TotalVoiceCapacity + 2), "背景层使用独立固定声源，不挤占音效池");
        }
    }
}
