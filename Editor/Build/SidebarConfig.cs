/****************************************************
 * FileName:		SidebarConfig
 * Description:		抖音侧边栏第二步 / 第三步展示配置，保存在当前工程
 *
 *****************************************************/

using System.IO;
using UnityEditor;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>
    /// 抖音侧边栏窗口的第二步 UI、第三步奖励图标与文案配置。
    /// 配置保存在当前工程的 <see cref="ConfigAssetPath"/>，随项目一起提交。
    /// </summary>
    public class SidebarConfig : ScriptableObject
    {
        public const string ConfigFolder = "Assets/Editor/MiniGameKit";
        public const string ConfigAssetPath = ConfigFolder + "/SidebarConfig.asset";

        [Header("第二步 UI")]
        [Tooltip("第二步展示图；留空则保持预制体默认图片")]
        public Sprite step2Sprite;

        [Header("第三步奖励")]
        [Tooltip("奖励图标；留空则保持预制体默认图标")]
        public Sprite step3Icon;
        [Tooltip("奖励图标下方的提示语；留空则保持预制体默认文案")]
        public string step3RewardText = "提示道具×1";
        [Tooltip("第三步步骤说明；留空则保持预制体默认文案")]
        public string step3Prompt = "3.进入游戏领提示道具";

        /// <summary>加载工程内的配置；不存在时创建并保存。</summary>
        public static SidebarConfig LoadOrCreate()
        {
            var config = LoadIfExists();
            if (config != null)
                return config;

            EnsureConfigFolder();

            config = CreateInstance<SidebarConfig>();
            AssetDatabase.CreateAsset(config, ConfigAssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MiniGame] 已创建抖音侧边栏配置文件：{ConfigAssetPath}");
            return config;
        }

        /// <summary>加载工程内的配置；不存在时返回 null（不创建）。</summary>
        public static SidebarConfig LoadIfExists()
        {
            return AssetDatabase.LoadAssetAtPath<SidebarConfig>(ConfigAssetPath);
        }

        private static void EnsureConfigFolder()
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../" + ConfigFolder));
            if (!Directory.Exists(fullPath))
                Directory.CreateDirectory(fullPath);

            AssetDatabase.Refresh();
        }
    }
}
