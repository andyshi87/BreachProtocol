using System;
using System.IO;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class CampaignSaveCompatibilityEditModeTests
    {
        private string _directory;

        [SetUp]
        public void 创建独立存档目录()
        {
            _directory = Path.Combine(Path.GetTempPath(),
                "BreachProtocol_SaveTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void 清理独立存档目录()
        {
            if (!string.IsNullOrEmpty(_directory) && Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }

        [Test]
        public void 缺字段旧档读取后补齐二十关结构并保留已有进度()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            string path = 存档路径("旧档缺字段.json");
            File.WriteAllText(path,
                "{\"Version\":0,\"HighestUnlockedStage\":3,\"StageCleared\":[true,true],\"Credits\":42}");

            CampaignProgress progress = CampaignSaveStore.Load(campaign, path);

            Assert.That(progress.Version, Is.EqualTo(CampaignRules.CurrentVersion));
            Assert.That(progress.StageCleared, Has.Length.EqualTo(20));
            Assert.That(progress.StageCleared[0], Is.True);
            Assert.That(progress.StageCleared[1], Is.True);
            Assert.That(progress.StageCleared[2], Is.False);
            Assert.That(progress.HighestUnlockedStage, Is.EqualTo(3));
            Assert.That(progress.Credits, Is.EqualTo(42));
            Assert.That(progress.Alloy, Is.Zero);
            Assert.That(progress.ArmorLevel, Is.Zero);
            Assert.That(progress.HeavyS12Level, Is.Zero);
            Assert.That(progress.HeavyV4Level, Is.Zero);
            Assert.That(progress.HeavyAWMLevel, Is.Zero);
            Assert.That(progress.InitialHeavy, Is.EqualTo(InitialHeavyWeapon.None));
        }

        [Test]
        public void 主文件损坏时回退到最近一次有效备份()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            string path = 存档路径("主文件损坏.json");
            CampaignProgress first = new CampaignProgress
            {
                HighestUnlockedStage = 4,
                StageCleared = new[] { true, true, true, false },
                Credits = 111,
                Alloy = 9
            };
            Assert.That(CampaignSaveStore.Save(first, campaign, path), Is.True);

            first.Credits = 999;
            Assert.That(CampaignSaveStore.Save(first, campaign, path), Is.True);
            File.WriteAllText(path, "{ 这不是有效档案");

            CampaignProgress restored = CampaignSaveStore.Load(campaign, path);

            Assert.That(restored.Credits, Is.EqualTo(111));
            Assert.That(restored.Alloy, Is.EqualTo(9));
            Assert.That(restored.HighestUnlockedStage, Is.EqualTo(4));
            Assert.That(restored.StageCleared, Has.Length.EqualTo(20));
            Assert.That(restored.StageCleared[2], Is.True);
        }

        [Test]
        public void 十关旧档升级后保留十个通关记录并解锁第十一关()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            string path = 存档路径("十关旧档.json");
            File.WriteAllText(path,
                "{\"Version\":1,\"HighestUnlockedStage\":10,\"StageCleared\":[true,true,true,true,true,true,true,true,true,true]," +
                "\"Credits\":777,\"Alloy\":33,\"DataCores\":5,\"BossKills\":2,\"CompletedRuns\":1}");

            CampaignProgress progress = CampaignSaveStore.Load(campaign, path);

            Assert.That(progress.Version, Is.EqualTo(CampaignRules.CurrentVersion));
            Assert.That(progress.StageCleared, Has.Length.EqualTo(20));
            for (int i = 0; i < 10; i++)
                Assert.That(progress.StageCleared[i], Is.True, "第 " + (i + 1) + " 关");
            for (int i = 10; i < 20; i++)
                Assert.That(progress.StageCleared[i], Is.False, "第 " + (i + 1) + " 关");
            Assert.That(progress.HighestUnlockedStage, Is.EqualTo(11));
            Assert.That(progress.Credits, Is.EqualTo(777));
            Assert.That(progress.BossKills, Is.EqualTo(2));
        }

        [Test]
        public void 十五关旧档升级后保留十五个通关记录并解锁第十六关()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            string path = 存档路径("十五关旧档.json");
            bool[] cleared = new bool[15];
            for (int i = 0; i < cleared.Length; i++)
                cleared[i] = true;
            CampaignProgress old = new CampaignProgress
            {
                Version = 2,
                HighestUnlockedStage = 15,
                StageCleared = cleared,
                Credits = 920,
                Alloy = 54,
                DataCores = 8,
                BossKills = 3,
                CompletedRuns = 1
            };
            File.WriteAllText(path, JsonUtility.ToJson(old, true));

            CampaignProgress progress = CampaignSaveStore.Load(campaign, path);

            Assert.That(progress.StageCleared, Has.Length.EqualTo(20));
            for (int i = 0; i < 15; i++)
                Assert.That(progress.StageCleared[i], Is.True, "第 " + (i + 1) + " 关");
            for (int i = 15; i < 20; i++)
                Assert.That(progress.StageCleared[i], Is.False, "第 " + (i + 1) + " 关");
            Assert.That(progress.HighestUnlockedStage, Is.EqualTo(16));
            Assert.That(progress.BossKills, Is.EqualTo(3));
        }

        [Test]
        public void 战役档案读写不修改玩家设置()
        {
            const string key = "bp.mouseSensitivity";
            bool hadValue = PlayerPrefs.HasKey(key);
            float original = PlayerPrefs.GetFloat(key, 0.12f);
            try
            {
                PlayerPrefs.SetFloat(key, 0.4321f);
                CampaignSpec campaign = DefaultCatalog.Campaign();
                string path = 存档路径("不存在目录/新档.json");

                CampaignProgress progress = CampaignSaveStore.Load(campaign, path);
                Assert.That(progress.HighestUnlockedStage, Is.EqualTo(1));
                Assert.That(PlayerPrefs.GetFloat(key), Is.EqualTo(0.4321f).Within(0.00001f));

                progress.Credits = 25;
                Assert.That(CampaignSaveStore.Save(progress, campaign, path), Is.True);
                Assert.That(PlayerPrefs.GetFloat(key), Is.EqualTo(0.4321f).Within(0.00001f));
            }
            finally
            {
                if (hadValue)
                    PlayerPrefs.SetFloat(key, original);
                else
                    PlayerPrefs.DeleteKey(key);
            }
        }

        [Test]
        public void 版本二存档升级到版本三后保留资源并补齐重武器字段()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            string path = 存档路径("版本二到版本三.json");
            CampaignProgress old = new CampaignProgress
            {
                Version = 2,
                HighestUnlockedStage = 6,
                StageCleared = new[] { true, true, true, true, true, false },
                Credits = 321,
                Alloy = 44,
                DataCores = 7,
                ArmorLevel = 2
            };
            File.WriteAllText(path, JsonUtility.ToJson(old, true));

            CampaignProgress progress = CampaignSaveStore.Load(campaign, path);

            Assert.That(progress.Version, Is.EqualTo(3));
            Assert.That(progress.Credits, Is.EqualTo(321));
            Assert.That(progress.Alloy, Is.EqualTo(44));
            Assert.That(progress.DataCores, Is.EqualTo(7));
            Assert.That(progress.ArmorLevel, Is.EqualTo(2));
            Assert.That(progress.HeavyS12Level, Is.Zero);
            Assert.That(progress.HeavyV4Level, Is.Zero);
            Assert.That(progress.HeavyAWMLevel, Is.Zero);
            Assert.That(progress.InitialHeavy, Is.EqualTo(InitialHeavyWeapon.None));
        }

        [Test]
        public void 版本三存档保留重武器研发与初始选择()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            string path = 存档路径("版本三重武器选择.json");
            CampaignProgress saved = new CampaignProgress
            {
                HighestUnlockedStage = 16,
                StageCleared = new bool[20],
                Credits = 777,
                Alloy = 66,
                DataCores = 12,
                HeavyAWMLevel = 1,
                InitialHeavy = InitialHeavyWeapon.AWM
            };
            Assert.That(CampaignSaveStore.Save(saved, campaign, path), Is.True);

            CampaignProgress loaded = CampaignSaveStore.Load(campaign, path);

            Assert.That(loaded.Version, Is.EqualTo(CampaignRules.CurrentVersion));
            Assert.That(loaded.HeavyAWMLevel, Is.EqualTo(1));
            Assert.That(loaded.InitialHeavy, Is.EqualTo(InitialHeavyWeapon.AWM));
            Assert.That(CampaignRules.ResolveInitialHeavy(loaded), Is.EqualTo(InitialHeavyWeapon.AWM));
            Assert.That(loaded.Credits, Is.EqualTo(777));
            Assert.That(loaded.Alloy, Is.EqualTo(66));
            Assert.That(loaded.DataCores, Is.EqualTo(12));
        }

        [Test]
        public void 高版本主文件被拒绝时回退到可读取的备份()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            string path = 存档路径("高版本回退.json");
            CampaignProgress first = new CampaignProgress { Credits = 135, HighestUnlockedStage = 3 };
            Assert.That(CampaignSaveStore.Save(first, campaign, path), Is.True);
            first.Credits = 246;
            Assert.That(CampaignSaveStore.Save(first, campaign, path), Is.True);
            File.WriteAllText(path,
                "{\"Version\":" + (CampaignRules.CurrentVersion + 1) + ",\"Credits\":999}");

            CampaignProgress restored = CampaignSaveStore.Load(campaign, path);

            Assert.That(restored.Version, Is.EqualTo(CampaignRules.CurrentVersion));
            Assert.That(restored.Credits, Is.EqualTo(135));
            Assert.That(restored.HighestUnlockedStage, Is.EqualTo(3));
        }

        private string 存档路径(string relativePath)
        {
            string fullPath = Path.Combine(_directory, relativePath);
            string parent = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(parent))
                Directory.CreateDirectory(parent);
            return fullPath;
        }
    }
}
