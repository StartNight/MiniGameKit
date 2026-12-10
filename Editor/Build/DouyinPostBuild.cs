#if UNITY_EDITOR

using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>
    /// 抖音小游戏导出后处理：
    /// 1. 将 webgl.symbols.json 移出小游戏包体（放到 build/DouyinMiniGame/symbols，供错误堆栈还原上传）；
    /// 2. CDN 模式下把 Addressables 的 StreamingAssets/aa 镜像到 ServerData，供上传 CDN；
    /// 3. 移除包体内的 StreamingAssets（运行期由 DATA_CDN 提供）。
    /// CDN 开关以 StarkBuilderSetting.asset 的 CDN 字段为准：
    /// - CDN 为空：本地包模式，StreamingAssets 留在包内；
    /// - CDN 非空：发布 CDN 模式，构建前自动写入 &lt;CDN 根&gt;/tt/vX.Y。
    /// </summary>
    public static class DouyinPostBuild
    {
        public const string StarkSettingsPath = "Assets/Editor/StarkBuilderSetting.asset";

        const string PackageDirName = "tt-minigame";
        const string StreamingAssetsName = "StreamingAssets";
        const string SymbolsFileName = "webgl.symbols.json";
        const string AddressablesLibraryPath = "Library/com.unity.addressables/aa";

        public sealed class Context
        {
            public bool CdnEnabled;
            public string VersionTag;
            public string CdnUrl;
            public string ServerDataStreamingAssetsDir;
        }

        /// <summary>构建前：按 CDN 配置更新 StarkBuilderSetting。</summary>
        public static Context Prepare()
        {
            var context = new Context { VersionTag = GetVersionTag() };
            var settings = LoadStarkSettings();
            if (settings == null)
            {
                Debug.LogWarning($"[Build][Douyin] 未找到 {StarkSettingsPath}，跳过 CDN/StreamingAssets 配置。");
                return context;
            }

            var cdnField = FindField(settings.GetType(), "CDN");
            var useCdnField = FindField(settings.GetType(), "useDataCDNAsStreamingAssetsUrl");
            var clearField = FindField(settings.GetType(), "clearStreamingAssets");
            if (cdnField == null || useCdnField == null)
            {
                Debug.LogWarning("[Build][Douyin] StarkBuilderSetting 缺少 CDN 字段，跳过 CDN 配置。");
                return context;
            }

            string configured = cdnField.GetValue(settings) as string;
            if (string.IsNullOrWhiteSpace(configured))
            {
                Debug.Log("[Build][Douyin] StarkBuilderSetting.CDN 为空，使用包内 StreamingAssets（本地模式）。");
                return context;
            }

            string cdnUrl = BuildCdnUrl(configured.Trim(), context.VersionTag);
            cdnField.SetValue(settings, cdnUrl);
            useCdnField.SetValue(settings, true);
            clearField?.SetValue(settings, true);

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            context.CdnEnabled = true;
            context.CdnUrl = cdnUrl;
            context.ServerDataStreamingAssetsDir = Path.Combine(
                "ServerData",
                PlayerSettings.productName,
                "tt",
                context.VersionTag,
                StreamingAssetsName);

            Debug.Log($"[Build][Douyin] CDN 模式：DATA_CDN={cdnUrl} | 镜像目录={context.ServerDataStreamingAssetsDir}");
            return context;
        }

        /// <summary>构建后：移出符号表，CDN 模式下镜像并移除包内 StreamingAssets。</summary>
        public static void Process(string buildOutputDir, Context context)
        {
            string packageDir = ResolvePackageDir(buildOutputDir);
            if (packageDir == null)
            {
                Debug.LogWarning($"[Build][Douyin] 未找到 {PackageDirName} 产物目录：{buildOutputDir}");
                return;
            }

            MoveSymbols(packageDir);

            if (!context.CdnEnabled)
            {
                Debug.Log("[Build][Douyin] 本地模式：StreamingAssets 保留在包内。");
                return;
            }

            string source = ResolveAddressablesContent(packageDir);
            if (source == null)
            {
                Debug.LogWarning("[Build][Douyin] 未找到可镜像的 Addressables 产物（StreamingAssets/aa），请先构建 Addressables。");
                return;
            }

            string projectRoot = MGKitEditorPaths.ProjectRoot;
            string dest = Path.Combine(projectRoot, context.ServerDataStreamingAssetsDir, "aa");
            MirrorDirectory(source, dest);
            RemoveStreamingAssets(packageDir);

            Debug.Log($"[Build][Douyin] Addressables 内容已镜像到 {dest}，请将 {dest} 上传到 {context.CdnUrl}/StreamingAssets/aa");
        }

        static string ResolvePackageDir(string buildOutputDir)
        {
            if (string.IsNullOrEmpty(buildOutputDir))
                return null;
            string packageDir = Path.Combine(buildOutputDir, PackageDirName);
            return Directory.Exists(packageDir) ? packageDir : buildOutputDir;
        }

        static string ResolveAddressablesContent(string packageDir)
        {
            string packageAa = Path.Combine(packageDir, StreamingAssetsName, "aa");
            if (Directory.Exists(packageAa))
                return packageAa;

            return ResolveAddressablesLibraryOutput();
        }

        static string ResolveAddressablesLibraryOutput()
        {
            string dir = Path.Combine(
                MGKitEditorPaths.ProjectRoot,
                AddressablesLibraryPath,
                EditorUserBuildSettings.activeBuildTarget.ToString());
            return Directory.Exists(dir) ? dir : null;
        }

        static void MoveSymbols(string packageDir)
        {
            string symbolsPath = Path.Combine(packageDir, SymbolsFileName);
            if (!File.Exists(symbolsPath))
            {
                Debug.Log("[Build][Douyin] 未生成 webgl.symbols.json（SymbolMode 可能为 Off）。");
                return;
            }

            string destDir = Path.Combine(
                MGKitEditorPaths.ProjectRoot,
                "build",
                "DouyinMiniGame",
                "symbols");
            Directory.CreateDirectory(destDir);
            string destPath = Path.Combine(destDir, SymbolsFileName);
            if (File.Exists(destPath))
                File.Delete(destPath);
            File.Move(symbolsPath, destPath);
            Debug.Log($"[Build][Douyin] 符号表已移出包体：{destPath}");
        }

        static void RemoveStreamingAssets(string packageDir)
        {
            string dir = Path.Combine(packageDir, StreamingAssetsName);
            if (!Directory.Exists(dir))
                return;
            Directory.Delete(dir, true);
            Debug.Log("[Build][Douyin] 已移除包体内 StreamingAssets（运行期改由 CDN 加载）。");
        }

        static void MirrorDirectory(string source, string dest)
        {
            if (Directory.Exists(dest))
                Directory.Delete(dest, true);
            Directory.CreateDirectory(dest);

            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), true);

            foreach (var dir in Directory.GetDirectories(source))
                MirrorDirectory(dir, Path.Combine(dest, Path.GetFileName(dir)));
        }

        static ScriptableObject LoadStarkSettings()
        {
            return AssetDatabase.LoadAssetAtPath<ScriptableObject>(StarkSettingsPath);
        }

        static FieldInfo FindField(Type type, string name)
        {
            return type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        }

        /// <summary>把 CDN 配置规范化为 &lt;根&gt;/tt/&lt;版本&gt;，允许配置项只写根地址。</summary>
        public static string BuildCdnUrl(string configured, string versionTag)
        {
            string root = configured.TrimEnd('/');
            int ttIndex = root.IndexOf("/tt/", StringComparison.OrdinalIgnoreCase);
            if (ttIndex >= 0)
                root = root.Substring(0, ttIndex);
            return $"{root}/tt/{versionTag}";
        }

        static string GetVersionTag()
        {
            string bundleVersion = PlayerSettings.bundleVersion;
            if (string.IsNullOrWhiteSpace(bundleVersion))
                return "v1.0";

            string[] parts = bundleVersion.Trim().Split('.');
            return parts.Length >= 2 ? $"v{parts[0]}.{parts[1]}" : $"v{parts[0]}.0";
        }
    }
}

#endif
