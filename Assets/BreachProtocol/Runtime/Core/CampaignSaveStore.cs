using System;
using System.IO;
using System.Text;
using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public static class CampaignSaveStore
    {
        public const string DefaultFileName = "breach_protocol_campaign.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, DefaultFileName);

        public static CampaignProgress Load(CampaignSpec campaign, string path = null)
        {
            string target = string.IsNullOrEmpty(path) ? DefaultPath : path;
            CampaignProgress progress = TryRead(target);
            if (progress == null)
                progress = TryRead(target + ".bak");
            if (progress == null)
                progress = new CampaignProgress();
            CampaignRules.Normalize(progress, campaign);
            return progress;
        }

        public static bool Save(CampaignProgress progress, CampaignSpec campaign, string path = null)
        {
            if (progress == null)
                return false;
            string target = string.IsNullOrEmpty(path) ? DefaultPath : path;
            try
            {
                CampaignRules.Normalize(progress, campaign);
                string directory = Path.GetDirectoryName(Path.GetFullPath(target));
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);
                string temporary = target + ".tmp";
                string backup = target + ".bak";
                string json = JsonUtility.ToJson(progress, true);
                File.WriteAllText(temporary, json, new UTF8Encoding(false));
                if (File.Exists(target))
                {
                    try
                    {
                        File.Replace(temporary, target, backup, true);
                    }
                    catch
                    {
                        File.Copy(target, backup, true);
                        File.Delete(target);
                        File.Move(temporary, target);
                    }
                }
                else
                {
                    File.Move(temporary, target);
                }
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("破阵协议：战役档案写入失败，当前进度仍保留在内存中。" + exception.Message);
                return false;
            }
        }

        private static CampaignProgress TryRead(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                    return null;
                CampaignProgress progress = JsonUtility.FromJson<CampaignProgress>(json);
                if (progress == null)
                    return null;
                if (!CampaignSaveMigrations.TryMigrateToCurrent(progress))
                {
                    Debug.LogWarning("破阵协议：战役档案版本高于当前程序，已跳过该文件。版本=" +
                                     progress.Version + "，支持版本=" + CampaignRules.CurrentVersion);
                    return null;
                }
                return progress;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("破阵协议：战役档案读取失败，将尝试备份文件。" + exception.Message);
                return null;
            }
        }
    }
}
