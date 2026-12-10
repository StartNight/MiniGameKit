#if UNITY_EDITOR

using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>把 <see cref="LoadingPageConfig"/> 应用到微信小游戏模板（game.js 与 Logo）。</summary>
    public static class WeChatLoadingPagePatchTool
    {
        private const string TargetLogoPath = "Assets/WX-WASM-SDK-V2/Runtime/wechat-default/images/unity_logo.png";
        private const string GameJsPath = "Assets/WX-WASM-SDK-V2/Runtime/wechat-default/game.js";

        private const string PlaceholderOrNumber = @"(?:\$[A-Z0-9_]+|\d+)";

        private static readonly Regex TextStyleRegex = new Regex(
            $@"(// 文字样式\s*\n\s*style:\s*\{{\s*)bottom:\s*{PlaceholderOrNumber},\s*height:\s*{PlaceholderOrNumber},\s*width:\s*{PlaceholderOrNumber},\s*lineHeight:\s*{PlaceholderOrNumber},\s*color:\s*'[^']*',\s*fontSize:\s*\d+,",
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
            if (!File.Exists(ToFullPath(sourceLogo)))
            {
                error = $"源 Logo 不存在：{sourceLogo}";
                return false;
            }

            if (!File.Exists(ToFullPath(TargetLogoPath)))
            {
                error = $"目标 Logo 不存在：{TargetLogoPath}";
                return false;
            }

            if (!File.Exists(ToFullPath(GameJsPath)))
            {
                error = $"game.js 不存在：{GameJsPath}";
                return false;
            }

            string gameJsFullPath = ToFullPath(GameJsPath);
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

            CopyLogoIfNeeded(sourceLogo, TargetLogoPath);

            AssetDatabase.ImportAsset(TargetLogoPath);
            AssetDatabase.ImportAsset(GameJsPath);
            AssetDatabase.Refresh();
            return true;
        }

        private static bool TryPatchTextStyle(ref string content, LoadingPageConfig config, out string error)
        {
            error = null;
            var match = TextStyleRegex.Match(content);
            if (!match.Success)
            {
                error = "game.js 中未找到 textConfig 文字样式块，请检查 WX SDK 模板是否已变更。";
                return false;
            }

            var replacement =
                $"{match.Groups[1].Value}bottom: {config.textBottom},\n                        height: {config.textHeight},\n                        width: {config.textWidth},\n                        lineHeight: {config.textLineHeight},\n                        color: '{config.TextColorHex}',\n                        fontSize: {config.textFontSize},";
            content = TextStyleRegex.Replace(content, replacement, 1);
            return true;
        }

        private static bool TryPatchBarStyle(ref string content, LoadingPageConfig config, out string error)
        {
            error = null;
            var match = BarStyleRegex.Match(content);
            if (!match.Success)
            {
                error = "game.js 中未找到 barConfig 进度条样式块，请检查 WX SDK 模板是否已变更。";
                return false;
            }

            var replacement =
                $"{match.Groups[1].Value}width: {config.barWidth},\n                        height: {config.barHeight},\n                        padding: {config.barPadding},\n                        bottom: {config.barBottom},\n                        backgroundColor: '{config.BarColorHex}',";
            content = BarStyleRegex.Replace(content, replacement, 1);
            return true;
        }

        private static bool TryPatchIconStyle(ref string content, LoadingPageConfig config, out string error)
        {
            error = null;
            var match = IconStyleRegex.Match(content);
            if (!match.Success)
            {
                error = "game.js 中未找到 iconConfig.style 配置，请检查 WX SDK 模板是否已变更。";
                return false;
            }

            var replacement =
                $"{match.Groups[1].Value}width: {config.iconWidth},\n                        height: {config.iconHeight},\n                        bottom: {config.iconBottom},";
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
                error = "game.js 中的目标文案未完全匹配，请检查 WX SDK 模板是否已变更。";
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
            string source = Path.GetFullPath(ToFullPath(sourceAssetPath));
            string target = Path.GetFullPath(ToFullPath(targetAssetPath));
            if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
                return;

            File.Copy(source, target, true);
        }

        private static string ToFullPath(string assetPath)
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        }
    }
}

#endif
