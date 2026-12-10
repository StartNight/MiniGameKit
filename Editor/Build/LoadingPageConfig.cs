using System.IO;
using UnityEditor;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>
    /// 应用加载页（微信 / 抖音小游戏）的 Logo、文案与样式配置。
    /// 配置保存在当前工程的 <see cref="ConfigAssetPath"/>，随项目一起提交。
    /// </summary>
    public class LoadingPageConfig : ScriptableObject
    {
        public const string ConfigFolder = "Assets/Editor/MiniGameKit";
        public const string ConfigAssetPath = ConfigFolder + "/LoadingPageConfig.asset";
        public const string DefaultLogoAssetPath =
            "Assets/WebGLTemplates/WYMinigame2022/TemplateData/logo-256.png";

        [Header("Logo")]
        [Tooltip("留空时使用 DefaultLogoAssetPath")]
        public Texture2D logo;

        [Header("文案")]
        public string firstStartText = "加载游戏中，请耐心等待！";
        public string initText = "快好了";
        public string completeText = "开始游戏，祝你玩的开心！";

        [Header("文字样式")]
        public Color textColor = Color.white;
        public int textBottom = 75;
        public int textHeight = 24;
        public int textWidth = 240;
        [Tooltip("仅微信小游戏模板使用")]
        public int textLineHeight = 24;
        public int textFontSize = 12;

        [Header("进度条样式")]
        public Color barColor = new Color(125f / 255f, 86f / 255f, 244f / 255f, 1f); // #7D56F4
        public int barWidth = 240;
        public int barHeight = 24;
        public int barPadding = 2;
        public int barBottom = 75;

        [Header("图标样式")]
        public int iconWidth = 32;
        public int iconHeight = 32;
        public int iconBottom = 42;

        // 小游戏模板中文字色为小写、进度条色为大写，保持与模板一致避免无意义 diff。
        public string TextColorHex => "#" + ColorUtility.ToHtmlStringRGB(textColor).ToLowerInvariant();
        public string BarColorHex => "#" + ColorUtility.ToHtmlStringRGB(barColor);

        /// <summary>返回 Logo 的资源路径：未指定时回退到默认 Logo。</summary>
        public string ResolveLogoAssetPath()
        {
            if (logo != null)
            {
                string path = AssetDatabase.GetAssetPath(logo);
                if (!string.IsNullOrEmpty(path))
                    return path;
            }

            return DefaultLogoAssetPath;
        }

        /// <summary>加载工程内的配置；不存在时创建并保存。</summary>
        public static LoadingPageConfig LoadOrCreate()
        {
            var config = AssetDatabase.LoadAssetAtPath<LoadingPageConfig>(ConfigAssetPath);
            if (config != null)
                return config;

            EnsureConfigFolder();

            config = CreateInstance<LoadingPageConfig>();
            AssetDatabase.CreateAsset(config, ConfigAssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MiniGame] 已创建应用加载页配置文件：{ConfigAssetPath}");
            return config;
        }

        public void ResetToDefaults()
        {
            logo = null;

            firstStartText = "加载游戏中，请耐心等待！";
            initText = "快好了";
            completeText = "开始游戏，祝你玩的开心！";

            textColor = Color.white;
            textBottom = 75;
            textHeight = 24;
            textWidth = 240;
            textLineHeight = 24;
            textFontSize = 12;

            barColor = new Color(125f / 255f, 86f / 255f, 244f / 255f, 1f);
            barWidth = 240;
            barHeight = 24;
            barPadding = 2;
            barBottom = 75;

            iconWidth = 32;
            iconHeight = 32;
            iconBottom = 42;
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
