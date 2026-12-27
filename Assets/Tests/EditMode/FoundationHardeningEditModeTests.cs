using System;
using System.Collections.Generic;
using System.Reflection;
using BreachProtocol.Core;
using BreachProtocol.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class FoundationHardeningEditModeTests
    {
        [Test]
        public void EnemySpec克隆覆盖全部公开实例字段且生成新实例()
        {
            EnemySpec source = new EnemySpec
            {
                Kind = EnemyKind.FrostBruiser,
                BossPattern = BossPattern.StormMarshal,
                DisplayName = "样本敌人",
                MaxHealth = 456.5f,
                MoveSpeed = 4.25f,
                BurstCount = 7,
                DamagePerShot = 13.5f,
                BurstSpacing = 0.19f,
                BurstInterval = 1.73f,
                PreferredMinRange = 2.5f,
                PreferredMaxRange = 9.5f,
                WindupDuration = 0.65f,
                FirstBurstSpreadDegrees = 3.5f,
                RegularSpreadDegrees = 1.75f,
                ReactionMin = 0.41f,
                ReactionMax = 0.82f,
                VisionRange = 51f,
                VisionHalfAngle = 63f,
                Elite = EliteAffix.Overclocked,
                IsMelee = true,
                Element = ElementEffectKind.Chill,
                MeleeRange = 3.6f,
                MeleeHalfAngle = 58f,
                ElementDps = 14.5f,
                ElementDuration = 4.25f,
                ElementSlowFraction = 0.31f,
                LungeSpeed = 11.5f,
                LungeDuration = 0.37f
            };

            EnemySpec clone = source.Clone();
            Assert.That(clone, Is.Not.SameAs(source));
            FieldInfo[] fields = typeof(EnemySpec).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.That(fields.Length, Is.GreaterThan(0));
            foreach (FieldInfo field in fields)
            {
                Assert.That(field.GetValue(clone), Is.EqualTo(field.GetValue(source)),
                    "字段未正确拷贝：" + field.Name);
            }
        }

        [Test]
        public void 近战兵种精英化保留全部元素近战字段()
        {
            EnemyKind[] meleeKinds = { EnemyKind.FlameRaider, EnemyKind.FrostBruiser, EnemyKind.ShockStalker };
            EliteAffix[] affixes = { EliteAffix.Juggernaut, EliteAffix.Overclocked, EliteAffix.Suppressor };
            EnemySpec[] catalog = DefaultCatalog.Enemies();
            Dictionary<EnemyKind, EnemySpec> byKind = new Dictionary<EnemyKind, EnemySpec>();
            for (int i = 0; i < catalog.Length; i++)
                byKind[catalog[i].Kind] = catalog[i];

            foreach (EnemyKind kind in meleeKinds)
            {
                EnemySpec source = byKind[kind];
                Assert.That(source.IsMelee, Is.True, kind + " 目录定义应为近战兵");
                foreach (EliteAffix affix in affixes)
                {
                    EnemySpec elite = EndlessProgressionRules.ApplyEliteAffix(source, affix, 9);
                    Assert.That(elite.IsMelee, Is.True);
                    Assert.That(elite.Element, Is.EqualTo(source.Element), kind + " 元素类型");
                    Assert.That(elite.MeleeRange, Is.EqualTo(source.MeleeRange), "近战距离");
                    Assert.That(elite.MeleeHalfAngle, Is.EqualTo(source.MeleeHalfAngle), "扇形角度");
                    Assert.That(elite.ElementDps, Is.EqualTo(source.ElementDps), "元素持续伤害");
                    Assert.That(elite.ElementDuration, Is.EqualTo(source.ElementDuration), "元素持续时间");
                    Assert.That(elite.ElementSlowFraction, Is.EqualTo(source.ElementSlowFraction), "减速比例");
                    Assert.That(elite.LungeSpeed, Is.EqualTo(source.LungeSpeed), "突进速度");
                    Assert.That(elite.LungeDuration, Is.EqualTo(source.LungeDuration), "突进时长");
                    Assert.That(elite.PreferredMinRange, Is.EqualTo(source.PreferredMinRange));
                    Assert.That(elite.PreferredMaxRange, Is.EqualTo(source.PreferredMaxRange));
                    Assert.That(elite.WindupDuration, Is.EqualTo(source.WindupDuration));
                    Assert.That(elite.VisionRange, Is.EqualTo(source.VisionRange));
                    Assert.That(elite.Elite, Is.EqualTo(affix));
                    Assert.That(elite.IsBoss, Is.False);
                    Assert.That(elite.MaxHealth, Is.GreaterThan(source.MaxHealth));
                    Assert.That(source.IsElite, Is.False, "原目录不能被污染");
                }
            }
        }

        [Test]
        public void 无尽强化满层后不再进入常规候选且玩家侧拒绝继续叠加()
        {
            int armorIndex = (int)EndlessUpgradeId.Armor;
            int fastReloadIndex = (int)EndlessUpgradeId.FastReload;
            int armorMax = EndlessProgressionRules.Get(EndlessUpgradeId.Armor).MaxStacks;
            int reloadMax = EndlessProgressionRules.Get(EndlessUpgradeId.FastReload).MaxStacks;
            Assert.That(armorMax, Is.EqualTo(8));
            Assert.That(reloadMax, Is.EqualTo(7));

            int[] stacks = new int[EndlessProgressionRules.UpgradeCount];
            stacks[armorIndex] = armorMax;
            stacks[fastReloadIndex] = reloadMax;
            for (int seed = 1; seed <= 100; seed++)
            {
                EndlessUpgradeDefinition[] choices =
                    EndlessProgressionRules.CreateChoices(seed % 25 + 1, seed * 997, stacks);
                HashSet<EndlessUpgradeId> unique = new HashSet<EndlessUpgradeId>();
                foreach (EndlessUpgradeDefinition choice in choices)
                {
                    Assert.That(choice.Id, Is.Not.EqualTo(EndlessUpgradeId.Armor), "满层装甲不应出现在候选");
                    Assert.That(choice.Id, Is.Not.EqualTo(EndlessUpgradeId.FastReload), "满层换弹不应出现在候选");
                    Assert.That(unique.Add(choice.Id), Is.True, "候选不能重复");
                }
            }

            // 部分满层时优先给其余未满卡。
            int[] nearlyFull = new int[EndlessProgressionRules.UpgradeCount];
            nearlyFull[0] = EndlessProgressionRules.Get(EndlessUpgradeId.WeaponDamage).MaxStacks;
            nearlyFull[1] = EndlessProgressionRules.Get(EndlessUpgradeId.FireRate).MaxStacks;
            nearlyFull[2] = EndlessProgressionRules.Get(EndlessUpgradeId.FastReload).MaxStacks;
            nearlyFull[3] = EndlessProgressionRules.Get(EndlessUpgradeId.Headshot).MaxStacks;
            nearlyFull[4] = EndlessProgressionRules.Get(EndlessUpgradeId.MaxHealth).MaxStacks;
            nearlyFull[5] = EndlessProgressionRules.Get(EndlessUpgradeId.Armor).MaxStacks;
            nearlyFull[6] = EndlessProgressionRules.Get(EndlessUpgradeId.AbilityRecovery).MaxStacks;
            for (int seed = 1; seed <= 30; seed++)
            {
                EndlessUpgradeDefinition[] choices =
                    EndlessProgressionRules.CreateChoices(30, seed * 31, nearlyFull);
                foreach (EndlessUpgradeDefinition choice in choices)
                    Assert.That((int)choice.Id, Is.GreaterThanOrEqualTo(7), "剩余未满卡应优先全部进候选");
            }

            // 全部满层时仍能返回三张不重复卡，保证选卡流程不会卡死。
            int[] allMax = new int[EndlessProgressionRules.UpgradeCount];
            for (int i = 0; i < allMax.Length; i++)
                allMax[i] = EndlessProgressionRules.Get((EndlessUpgradeId)i).MaxStacks;
            EndlessUpgradeDefinition[] fallback = EndlessProgressionRules.CreateChoices(50, 777, allMax);
            Assert.That(fallback, Has.Length.EqualTo(3));
            Assert.That(fallback[0].Id, Is.Not.EqualTo(fallback[1].Id));
            Assert.That(fallback[1].Id, Is.Not.EqualTo(fallback[2].Id));
            Assert.That(EndlessProgressionRules.CanApplyUpgrade(EndlessUpgradeId.Armor, armorMax), Is.False);
            Assert.That(EndlessProgressionRules.CanApplyUpgrade(EndlessUpgradeId.Armor, armorMax - 1), Is.True);
        }

        [Test]
        public void 资产补缺省不覆盖Inspector调表而显式重置可以恢复默认()
        {
            const string path = "Assets/BreachProtocolData/Weapons/R-7.asset";
            WeaponData weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            Assert.That(weapon, Is.Not.Null);
            float original = weapon.ToSpec().BaseDamage;
            string[] scenesBefore = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            try
            {
                SerializedObject so = new SerializedObject(weapon);
                so.FindProperty("baseDamage").floatValue = 999f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(weapon);
                AssetDatabase.SaveAssets();

                BreachDefaultContent.EnsureDefaultAssets();
                WeaponData reloaded = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
                Assert.That(reloaded.ToSpec().BaseDamage, Is.EqualTo(999f), "补缺省不能冲掉 Inspector 中的伤害调表");
                Assert.That(Array.ConvertAll(EditorBuildSettings.scenes, s => s.path), Is.EqualTo(scenesBefore),
                    "补缺省不应把 MainMenu/Arena 之外的自定义启用场景顺序打乱");

                BreachDefaultContent.ResetToCatalogDefaults();
                WeaponData reset = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
                Assert.That(reset.ToSpec().BaseDamage, Is.EqualTo(WeaponSpec.R7().BaseDamage), "显式重置应恢复默认表");
            }
            finally
            {
                SerializedObject restore = new SerializedObject(weapon);
                restore.FindProperty("baseDamage").floatValue = original;
                restore.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(weapon);
                BreachDefaultContent.ResetToCatalogDefaults();
                AssetDatabase.SaveAssets();
            }
        }

        [Test]
        public void 正式构建默认不修改全局脚本宏且诊断宏常量正确()
        {
            Assert.That(BreachBuild.DiagnosticsDefine, Is.EqualTo("BP_ENABLE_DIAGNOSTICS"));
            string symbols = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Standalone);
            string[] entries = symbols.Split(';');
            for (int i = 0; i < entries.Length; i++)
                Assert.That(entries[i].Trim(), Is.Not.EqualTo(BreachBuild.DiagnosticsDefine),
                    "诊断宏只能由验收包/性能包通过 extraScriptingDefines 注入，不能写进全局 PlayerSettings");
        }
    }
}
