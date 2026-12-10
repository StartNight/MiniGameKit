using UnityEditor;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>
    /// MGKit Editor 可配置路径（通过 EditorPrefs 覆盖，便于不同项目复用）。
    /// </summary>
    public static class MGKitEditorPaths
    {
        private const string Prefix = "MGKit.";

        public const string MenuRoot = "Tools/Minigame/";

        public const string LocalizationMenu = MenuRoot + "本地化/";
        public const string UiMenu = MenuRoot + "UI/";
        public const string FontMenu = MenuRoot + "字体/";
        public const string AdMenu = MenuRoot + "广告/";
        public const string AdPlatformMenu = AdMenu + "平台/";
        public const string BuildMenu = MenuRoot + "构建/";
        public const string BuildAddressablesMenu = BuildMenu + "Addressables/";
        public const string BuildWeChatMenu = BuildMenu + "微信小游戏/";
        public const string BuildDouyinMenu = BuildMenu + "抖音小游戏/";
        public const string LoadingPageMenu = MenuRoot + "应用加载页配置";
        public const string AutoBuildMenu = MenuRoot + "自动构建/";
        public const string BuildOptimizeMenu = BuildMenu + "优化/";
        public const string BuildLightmapMenu = BuildMenu + "光照/";
        public const string AndroidMenu = MenuRoot + "Android/";
        public const string ScriptMenu = MenuRoot + "脚本/";
        public const string UtilityMenu = MenuRoot + "工具/";

        public static string UiPrefabSearchRoot
        {
            get => EditorPrefs.GetString(Prefix + "UiPrefabRoot", "Assets/Prefabs/UI");
            set => EditorPrefs.SetString(Prefix + "UiPrefabRoot", value);
        }

        public static string TextureAstcSearchFolders
        {
            get => EditorPrefs.GetString(Prefix + "TexAstcFolders", "Assets/Textrue");
            set => EditorPrefs.SetString(Prefix + "TexAstcFolders", value);
        }

        public static string ShaderVariantCollectionAssetPath
        {
            get => EditorPrefs.GetString(Prefix + "SvcPath", "Assets/Resources/ProjectSVC.shadervariants");
            set => EditorPrefs.SetString(Prefix + "SvcPath", value);
        }

        /// <summary>分号分隔的 PlayerPrefs 键名，用于清理本地存档。</summary>
        public static string PlayerPrefsClearKeys
        {
            get => EditorPrefs.GetString(Prefix + "ClearKeys", "user_OutBearkBall_info_key;user_info_key");
            set => EditorPrefs.SetString(Prefix + "ClearKeys", value);
        }

        /// <summary>分号分隔，批量添加组件时搜索的 Prefab 根目录。</summary>
        public static string PrefabComponentBatchRoots
        {
            get => EditorPrefs.GetString(Prefix + "PrefabCompRoots", "Assets/Resources/UI");
            set => EditorPrefs.SetString(Prefix + "PrefabCompRoots", value);
        }

        public static string PrefabComponentTypeName
        {
            get => EditorPrefs.GetString(Prefix + "PrefabCompType", "DestroyOnDisable");
            set => EditorPrefs.SetString(Prefix + "PrefabCompType", value);
        }

        public static string[] SplitSemicolonPaths(string raw) =>
            string.IsNullOrWhiteSpace(raw)
                ? new string[0]
                : raw.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries);

        public static string I2CsvAssetPath
        {
            get => EditorPrefs.GetString(Prefix + "I2Csv", "Assets/Localization/I2UITable.csv");
            set => EditorPrefs.SetString(Prefix + "I2Csv", value);
        }

        public static string I2LanguageSourceAssetPath
        {
            get => EditorPrefs.GetString(Prefix + "I2LanguageAsset", "Assets/Resources/I2Languages.asset");
            set => EditorPrefs.SetString(Prefix + "I2LanguageAsset", value);
        }

        public static string FontSubsetOutputFolder
        {
            get => EditorPrefs.GetString(Prefix + "FontOutput", "Assets/Fonts/FontSubsetPack");
            set => EditorPrefs.SetString(Prefix + "FontOutput", value);
        }

        public static string FontScanTargetTtf
        {
            get => EditorPrefs.GetString(Prefix + "FontTtf", "Assets/Fonts/simhei.ttf");
            set => EditorPrefs.SetString(Prefix + "FontTtf", value);
        }

        public static string[] FontScanScriptFolders
        {
            get
            {
                var raw = EditorPrefs.GetString(Prefix + "FontScriptFolders", "Assets/Scripts");
                return raw.Split(';');
            }
            set => EditorPrefs.SetString(Prefix + "FontScriptFolders", string.Join(";", value));
        }

        public static string FontScanLocalizationFolder
        {
            get => EditorPrefs.GetString(Prefix + "FontLocFolder", "Assets/Localization");
            set => EditorPrefs.SetString(Prefix + "FontLocFolder", value);
        }

        public static string FontScanPrefabRoots
        {
            get => EditorPrefs.GetString(Prefix + "FontPrefabRoots", "Assets");
            set => EditorPrefs.SetString(Prefix + "FontPrefabRoots", value);
        }

        public static string AndroidKeystorePath
        {
            get => EditorPrefs.GetString(Prefix + "AndroidKeystore", "");
            set => EditorPrefs.SetString(Prefix + "AndroidKeystore", value);
        }

        public static string AndroidKeystorePass
        {
            get => EditorPrefs.GetString(Prefix + "AndroidKeystorePass", "");
            set => EditorPrefs.SetString(Prefix + "AndroidKeystorePass", value);
        }

        public static string AndroidKeyaliasName
        {
            get => EditorPrefs.GetString(Prefix + "AndroidKeyalias", "key");
            set => EditorPrefs.SetString(Prefix + "AndroidKeyalias", value);
        }

        public static string AndroidKeyaliasPass
        {
            get => EditorPrefs.GetString(Prefix + "AndroidKeyaliasPass", "");
            set => EditorPrefs.SetString(Prefix + "AndroidKeyaliasPass", value);
        }

        public const string DefaultPlatformFeatureConfigAssetPath = "Assets/Resources/MiniGameKit/PlatformFeatureConfig.asset";

        public const string LegacyPlatformFeatureConfigAssetPath = "Assets/Resources/MGKit/PlatformFeatureConfig.asset";

        public static string PlatformFeatureConfigAssetPath
        {
            get
            {
                string path = EditorPrefs.GetString(Prefix + "PlatformFeatureConfig", DefaultPlatformFeatureConfigAssetPath);
                if (path != LegacyPlatformFeatureConfigAssetPath)
                    return path;

                EditorPrefs.SetString(Prefix + "PlatformFeatureConfig", DefaultPlatformFeatureConfigAssetPath);
                return DefaultPlatformFeatureConfigAssetPath;
            }
            set => EditorPrefs.SetString(Prefix + "PlatformFeatureConfig", value);
        }

        public const string DefaultWeChatPackageGitUrl =
            "https://github.com/wechat-miniprogram/minigame-tuanjie-transform-sdk.git";

        public const string WeChatUpmPackageId = "com.qq.weixin.minigame";

        public const string DouyinUpmPackageId = "com.bytedance.bgdt";

        public const string DefaultDouyinPackageGitUrl =
            "https://github.com/StartNight/com.bytedance.bgdt.git#v3.0.271.1";

        public const string DefaultDouyinSeedUnityPackageRelPath =
            "Packages/MiniGameKit/com.bytedance.bgdt-cp-3.0.271.unitypackage";

        /// <summary>微信小游戏 UPM Git URL（切入微信时写入 manifest）。</summary>
        public static string WeChatPackageGitUrl
        {
            get
            {
                var url = EditorPrefs.GetString(Prefix + "WeChatPackageGitUrl", DefaultWeChatPackageGitUrl);
                return string.IsNullOrWhiteSpace(url) ? DefaultWeChatPackageGitUrl : url.Trim();
            }
            set => EditorPrefs.SetString(Prefix + "WeChatPackageGitUrl",
                string.IsNullOrWhiteSpace(value) ? DefaultWeChatPackageGitUrl : value.Trim());
        }

        /// <summary>抖音 BGDT UPM Git URL（切入抖音时写入 manifest）。</summary>
        public static string DouyinPackageGitUrl
        {
            get
            {
                var url = EditorPrefs.GetString(Prefix + "DouyinPackageGitUrl", DefaultDouyinPackageGitUrl);
                return string.IsNullOrWhiteSpace(url) ? DefaultDouyinPackageGitUrl : url.Trim();
            }
            set => EditorPrefs.SetString(Prefix + "DouyinPackageGitUrl",
                string.IsNullOrWhiteSpace(value) ? DefaultDouyinPackageGitUrl : value.Trim());
        }

        public static string DouyinSeedUnityPackageRelPath
        {
            get
            {
                var path = EditorPrefs.GetString(Prefix + "DouyinSeedUnityPackage", DefaultDouyinSeedUnityPackageRelPath);
                return string.IsNullOrWhiteSpace(path) ? DefaultDouyinSeedUnityPackageRelPath : path.Trim();
            }
            set => EditorPrefs.SetString(Prefix + "DouyinSeedUnityPackage",
                string.IsNullOrWhiteSpace(value) ? DefaultDouyinSeedUnityPackageRelPath : value.Trim());
        }

        public static string ProjectRoot =>
            Application.dataPath.Replace("/Assets", "").Replace("\\Assets", "");

        public static string ToFullPath(string assetPath) =>
            System.IO.Path.Combine(ProjectRoot, assetPath.Replace('/', System.IO.Path.DirectorySeparatorChar));
    }
}