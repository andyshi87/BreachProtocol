namespace BreachProtocol.Core
{
    /// <summary>战役存档逐版本迁移。只补缺省结构，不改写旧档中已有的数值和通关记录。</summary>
    public static class CampaignSaveMigrations
    {
        public static bool TryMigrateToCurrent(CampaignProgress progress)
        {
            if (progress == null)
                return false;
            int version = progress.Version;
            if (version > CampaignRules.CurrentVersion)
                return false;
            if (version < 0)
                version = 0;

            while (version < CampaignRules.CurrentVersion)
            {
                switch (version)
                {
                    case 0:
                        version = 1;
                        break;
                    case 1:
                        version = 2;
                        break;
                    case 2:
                        MigrateVersion2To3(progress);
                        version = 3;
                        break;
                    default:
                        version = CampaignRules.CurrentVersion;
                        break;
                }
                progress.Version = version;
            }
            return true;
        }

        private static void MigrateVersion2To3(CampaignProgress progress)
        {
            // 版本 3 只新增重武器研发和初始槽字段，缺省值已经由字段初始化提供。
            progress.HeavyS12Level = progress.HeavyS12Level < 0 ? 0 : progress.HeavyS12Level;
            progress.HeavyV4Level = progress.HeavyV4Level < 0 ? 0 : progress.HeavyV4Level;
            progress.HeavyAWMLevel = progress.HeavyAWMLevel < 0 ? 0 : progress.HeavyAWMLevel;
            progress.InitialHeavy = HeavyWeaponLoadoutRules.NormalizeSelection(progress.InitialHeavy,
                progress.HeavyS12Level, progress.HeavyV4Level, progress.HeavyAWMLevel);
        }
    }
}
