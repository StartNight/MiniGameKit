#if UNITY_EDITOR

using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>
    /// 把 <see cref="LoadingPageConfig"/> 应用到抖音小游戏加载页（StarkSDK DefaultTemplate），
    /// Logo、文案与样式与微信工具保持一致。
    /// </summary>
    public static class DouyinLoadingPagePatchTool
    {
        private const string StarkDefaultTemplateRel = "DefaultTemplate";
        private const string GameJsFileName = "game.js";
        private const string LogoRelPath = "images/unity_logo.png";

        private const string PlaceholderOrNumber = @"(?:\$[A-Z0-9_]+|\d+)";

        private static readonly Regex TextStyleRegex = new Regex(
            $@"(// 文字样式\s*\n\s*style:\s*\{{\s*)bottom:\s*{PlaceholderOrNumber},\s*height:\s*{PlaceholderOrNumber},\s*width:\s*{PlaceholderOrNumber},\s*color:\s*'[^']*',\s*fontSize:\s*\d+,",
            RegexOptions.Singleline);

        private static readonly Regex BarStyleRegex = new Regex(
            $@"(barConfig:\s*\{{\s*style:\s*\{{\s*)width:\s*{PlaceholderOrNumber},\s*height:\s*{PlaceholderOrNumber},\s*padding:\s*{PlaceholderOrNumber},\s*bottom:\s*{PlaceholderOrNumber},\s*backgroundColor:\s*'[^']*',",
            RegexOptions.Singleline);

        private static readonly Regex IconStyleRegex = new Regex(
            $@"(iconConfig:\s*\{{\s*visible:\s*true,\s*style:\s*\{{\s*)width:\s*{PlaceholderOrNumber},\s*height:\s*{PlaceholderOrNumber},\s*bottom:\s*{PlaceholderOrNumber},",
            RegexOptions.Singleline);

        private static readonly Regex FirstStartTextRegex = new Regex(@"firstStartText:\s*'[^']*'");
        private static readonly Regex InitTextRegex = new Regex(@"initText:\s*'[^']*'");
        private static readonly Regex CompleteTextRegex = new Regex(@"completeText:\s*'[^']*'");

        public static bool TryApply(LoadingPageConfig config, out string error)
        {
            error = null;

            string sourceLogo = config.ResolveLogoAssetPath();
            if (!File.Exists(MGKitEditorPaths.ToFullPath(sourceLogo)))
            {
                error = $"源 Logo 不存在：{sourceLogo}";
                return false;
            }

            if (!TryResolveStarkTemplatePaths(out string gameJsPath, out string logoPath))
            {
                error = "未找到 StarkSDK DefaultTemplate。请切换到「抖音小游戏」平台并确保 StarkSDK 已安装" +
                        "（Assets/Plugins/ByteGame 或 SDKs/Douyin 归档）。";
                return false;
            }

            string gameJsFullPath = MGKitEditorPaths.ToFullPath(gameJsPath);
            string content = File.ReadAllText(gameJsFullPath);
            string updated = content;

            if (!TryPatchTextStyle(ref updated, config, out error))
                return false;

            if (!TryPatchBarStyle(ref updated, config, out error))
                return false;

            if (!TryPatchIconStyle(ref updated, config, out error))
                return false;

            if (!TryPatchTexts(ref updated, config, out error))
                return false;

            if (updated != content)
                File.WriteAllText(gameJsFullPath, updated);

            CopyLogoIfNeeded(sourceLogo, logoPath);

            ImportIfAsset(logoPath);
            ImportIfAsset(gameJsPath);
            AssetDatabase.Refresh();
            return true;
        }

        private static bool TryResolveStarkTemplatePaths(out string gameJsPath, out string logoPath)
        {
            gameJsPath = null;
            logoPath = null;

            var candidates = new[]
            {
                Path.Combine(DouyinSdkBootstrap.StarkSdkActiveRelPath, StarkDefaultTemplateRel),
                Path.Combine(DouyinSdkBootstrap.ArchiveRelPath, DouyinSdkBootstrap.StarkSdkFolderName, StarkDefaultTemplateRel)
            };

            foreach (var templateRoot in candidates)
            {
                var gameJsAsset = Path.Combine(templateRoot, GameJsFileName).Replace('\\', '/');
                var logoAsset = Path.Combine(templateRoot, LogoRelPath).Replace('\\', '/');
                if (File.Exists(MGKitEditorPaths.ToFullPath(gameJsAsset)))
                {
                    gameJsPath = gameJsAsset;
                    logoPath = logoAsset;
                    return true;
                }
            }

            return false;
        }

        private static bool TryPatchTextStyle(ref string content, LoadingPageConfig config, out string error)
        {
            error = null;
            var match = TextStyleRegex.Match(content);
            if (!match.Success)
            {
                error = "game.js 中未找到 textConfig 文字样式块，请检查 StarkSDK DefaultTemplate 是否已变更。";
                return false;
            }

            var replacement =
                $"{match.Groups[1].Value}bottom: {config.textBottom},\n          height: {config.textHeight},\n          width: {config.textWidth},\n          color: '{config.TextColorHex}',\n          fontSize: {config.textFontSize},";
            content = TextStyleRegex.Replace(content, replacement, 1);
            return true;
        }

        private static bool TryPatchBarStyle(ref string content, LoadingPageConfig config, out string error)
        {
            error = null;
            var match = BarStyleRegex.Match(content);
            if (!match.Success)
            {
                error = "game.js 中未找到 barConfig 进度条样式块，请检查 StarkSDK DefaultTemplate 是否已变更。";
                return false;
            }

            var replacement =
                $"{match.Groups[1].Value}width: {config.barWidth},\n          height: {config.barHeight},\n          padding: {config.barPadding},\n          bottom: {config.barBottom},\n          backgroundColor: '{config.BarColorHex}',";
            content = BarStyleRegex.Replace(content, replacement, 1);
            return true;
        }

        private static bool TryPatchIconStyle(ref string content, LoadingPageConfig config, out string error)
        {
            error = null;
            var match = IconStyleRegex.Match(content);
            if (!match.Success)
            {
                error = "game.js 中未找到 iconConfig.style 配置，请检查 StarkSDK DefaultTemplate 是否已变更。";
                return false;
            }

            var replacement =
                $"{match.Groups[1].Value}width: {config.iconWidth},\n          height: {config.iconHeight},\n          bottom: {config.iconBottom},";
            content = IconStyleRegex.Replace(content, replacement, 1);
            return true;
        }

        private static bool TryPatchTexts(ref string content, LoadingPageConfig config, out string error)
        {
            error = null;
            if (!FirstStartTextRegex.IsMatch(content)
                || !InitTextRegex.IsMatch(content)
                || !CompleteTextRegex.IsMatch(content))
            {
                error = "game.js 中的目标文案未完全匹配，请检查 StarkSDK DefaultTemplate 是否已变更。";
                return false;
            }

            content = FirstStartTextRegex.Replace(content,
                _ => "firstStartText: '" + EscapeJs(config.firstStartText) + "'");
            content = InitTextRegex.Replace(content,
                _ => "initText: '" + EscapeJs(config.initText) + "'");
            content = CompleteTextRegex.Replace(content,
                _ => "completeText: '" + EscapeJs(config.completeText) + "'");
            return true;
        }

        private static string EscapeJs(string value) =>
            (value ?? string.Empty).Replace("\\", "\\\\").Replace("'", "\\'");

        private static void CopyLogoIfNeeded(string sourceAssetPath, string targetAssetPath)
        {
            string source = Path.GetFullPath(MGKitEditorPaths.ToFullPath(sourceAssetPath));
            string target = Path.GetFullPath(MGKitEditorPaths.ToFullPath(targetAssetPath));
            if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
                return;

            File.Copy(source, target, true);
        }

        private static void ImportIfAsset(string assetPath)
        {
            if (assetPath != null && assetPath.Replace('\\', '/').StartsWith("Assets/", StringComparison.Ordinal))
                AssetDatabase.ImportAsset(assetPath);
        }
    }
}

#endif
