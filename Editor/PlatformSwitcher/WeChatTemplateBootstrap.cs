using System;
using System.IO;

namespace MGKit.Editor
{
    /// <summary>
    /// 检测并按当前 Unity / 团结引擎版本自动补齐微信 WebGL 构建模板（Assets/WebGLTemplates/WXTemplate*）。
    /// 复制时会跳过 .meta 与 .DS_Store 文件，避免与微信 UPM 包内原有 GUID 冲突。
    /// </summary>
    public static class WeChatTemplateBootstrap
    {
        public const string WebGLTemplatesRelDir = "Assets/WebGLTemplates";

        /// <summary>
        /// 按当前编译环境确定对应的微信模板目录名（与 WXConvertCore.Init 规则保持一致）。
        /// </summary>
        public static string ResolveTemplateName()
        {
#if TUANJIE_2022_3_OR_NEWER
            return "WXTemplate2022TJ";
#elif UNITY_2022_3_OR_NEWER
            return "WXTemplate2022";
#elif UNITY_2020_1_OR_NEWER
            return "WXTemplate2020";
#else
            return "WXTemplate";
#endif
        }

        /// <summary>
        /// 按主版本号、次版本号及是否为团结引擎计算对应的微信模板目录名（便于单元测试覆盖各版本分支）。
        /// </summary>
        public static string ResolveTemplateName(int majorVersion, int minorVersion, bool isTuanjie)
        {
            if (isTuanjie && (majorVersion > 2022 || (majorVersion == 2022 && minorVersion >= 3)))
                return "WXTemplate2022TJ";

            if (majorVersion > 2022 || (majorVersion == 2022 && minorVersion >= 3))
                return "WXTemplate2022";

            if (majorVersion > 2020 || (majorVersion == 2020 && minorVersion >= 1))
                return "WXTemplate2020";

            return "WXTemplate";
        }

        /// <summary>获取目标工程下微信模板的完整目录路径。</summary>
        public static string GetDestinationTemplatePath(string projectRoot, string templateName)
        {
            if (string.IsNullOrEmpty(projectRoot) || string.IsNullOrEmpty(templateName))
                return string.Empty;

            return Path.GetFullPath(Path.Combine(projectRoot, "Assets", "WebGLTemplates", templateName));
        }

        /// <summary>检查目标微信模板目录是否存在且包含 index.html。</summary>
        public static bool IsTemplateReady(string projectRoot, string templateName = null)
        {
            string resolvedName = string.IsNullOrEmpty(templateName) ? ResolveTemplateName() : templateName;
            string destDir = GetDestinationTemplatePath(projectRoot, resolvedName);
            return HasValidTemplate(destDir);
        }

        /// <summary>
        /// 按优先级查找可用的源微信模板目录，找不到返回 null。
        /// 仅当 <paramref name="projectRoot"/> 与当前打开工程根目录一致时才查询 UPM PackageInfo，保证测试目录隔离。
        /// </summary>
        public static string FindSourceTemplateDir(
            string projectRoot,
            string templateName = null,
            string resolvedUpmPackagePath = null)
        {
            if (string.IsNullOrEmpty(projectRoot))
                return null;

            string resolvedName = string.IsNullOrEmpty(templateName) ? ResolveTemplateName() : templateName;

            if (!string.IsNullOrEmpty(resolvedUpmPackagePath))
            {
                string explicitCandidate = Path.GetFullPath(
                    Path.Combine(resolvedUpmPackagePath, "WebGLTemplates", resolvedName));
                if (HasValidTemplate(explicitCandidate))
                    return explicitCandidate;
            }

            if (PathsEqual(projectRoot, MGKitEditorPaths.ProjectRoot))
            {
                var pkgInfo = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
                    "Packages/" + MGKitEditorPaths.WeChatUpmPackageId + "/package.json");
                if (pkgInfo != null && !string.IsNullOrEmpty(pkgInfo.resolvedPath))
                {
                    string upmCandidate = Path.GetFullPath(
                        Path.Combine(pkgInfo.resolvedPath, "WebGLTemplates", resolvedName));
                    if (HasValidTemplate(upmCandidate))
                        return upmCandidate;
                }
            }

            string embeddedCandidate = Path.GetFullPath(
                Path.Combine(projectRoot, "Packages", MGKitEditorPaths.WeChatUpmPackageId, "WebGLTemplates", resolvedName));
            if (HasValidTemplate(embeddedCandidate))
                return embeddedCandidate;

            string packageCacheRoot = Path.GetFullPath(Path.Combine(projectRoot, "Library", "PackageCache"));
            if (Directory.Exists(packageCacheRoot))
            {
                string[] cachedPackages = Directory.GetDirectories(
                    packageCacheRoot,
                    MGKitEditorPaths.WeChatUpmPackageId + "@*",
                    SearchOption.TopDirectoryOnly);
                if (cachedPackages.Length > 1)
                {
                    Array.Sort(cachedPackages, (a, b) =>
                        Directory.GetLastWriteTimeUtc(b).CompareTo(Directory.GetLastWriteTimeUtc(a)));
                }

                for (int i = 0; i < cachedPackages.Length; i++)
                {
                    string cacheCandidate = Path.GetFullPath(
                        Path.Combine(cachedPackages[i], "WebGLTemplates", resolvedName));
                    if (HasValidTemplate(cacheCandidate))
                        return cacheCandidate;
                }
            }

            string legacyAssetsCandidate = Path.GetFullPath(
                Path.Combine(projectRoot, "Assets", "WX-WASM-SDK-V2", "WebGLTemplates", resolvedName));
            if (HasValidTemplate(legacyAssetsCandidate))
                return legacyAssetsCandidate;

            string archivedCandidate = Path.GetFullPath(
                Path.Combine(projectRoot, "SDKs", "WeChat", "WX-WASM-SDK-V2", "WebGLTemplates", resolvedName));
            if (HasValidTemplate(archivedCandidate))
                return archivedCandidate;

            return null;
        }

        /// <summary>
        /// 确保目标工程存在对应版本的微信模板；若不存在或缺少 index.html，则从已安装的微信 SDK 复制。
        /// </summary>
        public static bool TryEnsureTemplate(
            string projectRoot,
            out string templateName,
            out string sourceUsed,
            string overrideTemplateName = null,
            string resolvedUpmPackagePath = null)
        {
            templateName = string.IsNullOrEmpty(overrideTemplateName) ? ResolveTemplateName() : overrideTemplateName;
            sourceUsed = null;

            if (string.IsNullOrEmpty(projectRoot))
                return false;

            if (IsTemplateReady(projectRoot, templateName))
            {
                sourceUsed = "already-present";
                return true;
            }

            string sourceDir = FindSourceTemplateDir(projectRoot, templateName, resolvedUpmPackagePath);
            if (string.IsNullOrEmpty(sourceDir))
                return false;

            string destDir = GetDestinationTemplatePath(projectRoot, templateName);
            CopyDirectoryWithoutMeta(sourceDir, destDir);

            if (!HasValidTemplate(destDir))
                return false;

            sourceUsed = sourceDir;
            return true;
        }

        private static bool HasValidTemplate(string templateDir)
        {
            return !string.IsNullOrEmpty(templateDir)
                && Directory.Exists(templateDir)
                && File.Exists(Path.Combine(templateDir, "index.html"));
        }

        private static void CopyDirectoryWithoutMeta(string sourceDir, string destDir)
        {
            if (!Directory.Exists(destDir))
                Directory.CreateDirectory(destDir);

            string[] files = Directory.GetFiles(sourceDir);
            for (int i = 0; i < files.Length; i++)
            {
                string fileName = Path.GetFileName(files[i]);
                if (ShouldSkipFile(fileName))
                    continue;

                string destFile = Path.Combine(destDir, fileName);
                File.Copy(files[i], destFile, true);
            }

            string[] subDirs = Directory.GetDirectories(sourceDir);
            for (int i = 0; i < subDirs.Length; i++)
            {
                string dirName = Path.GetFileName(subDirs[i]);
                if (string.Equals(dirName, ".git", StringComparison.OrdinalIgnoreCase))
                    continue;

                CopyDirectoryWithoutMeta(subDirs[i], Path.Combine(destDir, dirName));
            }
        }

        private static bool ShouldSkipFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return true;

            if (string.Equals(fileName, ".DS_Store", StringComparison.OrdinalIgnoreCase))
                return true;

            return fileName.EndsWith(".meta", StringComparison.OrdinalIgnoreCase);
        }

        private static bool PathsEqual(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b))
                return false;

            string normA = Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string normB = Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
#if UNITY_EDITOR_WIN
            return string.Equals(normA, normB, StringComparison.OrdinalIgnoreCase);
#else
            return string.Equals(normA, normB, StringComparison.Ordinal);
#endif
        }
    }
}
