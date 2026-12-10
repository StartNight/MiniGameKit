/****************************************************
 * FileName:		MiniGameBuildPipeline
 * CompanyName:		苏州微游科技有限公司
 * Author:			Felix/李康康
 * Email:			kangkang.li@outlook.com
 * CreateTime:		2026-05-18 10:00:00
 * Version:			2.0
 * UnityVersion:	2022.3.43f1c1
 * Description:		通用构建流程，Editor窗口和CI共用
 *               	微信小游戏构建等同于插件"生成并转换"流程
 *
*****************************************************/

#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using MGKit;

namespace MGKit.Editor
{
    

    public class BuildConfig
    {
        public MiniGamePlatform Platform = MiniGamePlatform.WebGL;
        public bool ApplyWebGLOptimizations = false;
        public bool BuildAddressables = false;
        public bool SwitchBuildTarget = true;
        public bool AutoRun = false;
        public bool DevelopmentBuild = false;
        public bool Interactive = true;
        public string OutputPath = "";
        public string DefaultOutputDir = "build/WebGL";

        public static BuildConfig Create(MiniGamePlatform platform)
        {
            var config = new BuildConfig { Platform = platform };

            switch (platform)
            {
                case MiniGamePlatform.WeChatMiniGame:
                    // 勿默认开启：ApplyReleaseSizeOptimizations 会关闭 debugSymbolMode，导致微信 preprocessSymbols 失败
                    config.ApplyWebGLOptimizations = false;
                    config.DefaultOutputDir = "build/WeChatMiniGame";
#if UNITY_ADDRESSABLES
                    config.BuildAddressables = true;
#endif
                    break;
                case MiniGamePlatform.DouyinMiniGame:
                    config.DefaultOutputDir = "build/DouyinMiniGame";
#if UNITY_ADDRESSABLES
                    config.BuildAddressables = true;
#endif
                    break;
                case MiniGamePlatform.WebGL:
                    config.ApplyWebGLOptimizations = true;
                    config.DefaultOutputDir = "build/WebGL";
#if UNITY_ADDRESSABLES
                    config.BuildAddressables = true;
#endif
                    break;
                case MiniGamePlatform.Android:
                    config.DefaultOutputDir = "build/Android";
                    break;
                case MiniGamePlatform.iOS:
                    config.DefaultOutputDir = "build/iOS";
                    break;
            }

            return config;
        }

        public BuildTarget GetBuildTarget()
        {
            return Platform switch
            {
                MiniGamePlatform.WeChatMiniGame => BuildTarget.WebGL,
                MiniGamePlatform.DouyinMiniGame => BuildTarget.WebGL,
                MiniGamePlatform.WebGL => BuildTarget.WebGL,
                MiniGamePlatform.Android => BuildTarget.Android,
                MiniGamePlatform.iOS => BuildTarget.iOS,
                _ => BuildTarget.WebGL
            };
        }

        public BuildTargetGroup GetBuildTargetGroup()
        {
            return Platform switch
            {
                MiniGamePlatform.WeChatMiniGame => BuildTargetGroup.WebGL,
                MiniGamePlatform.DouyinMiniGame => BuildTargetGroup.WebGL,
                MiniGamePlatform.WebGL => BuildTargetGroup.WebGL,
                MiniGamePlatform.Android => BuildTargetGroup.Android,
                MiniGamePlatform.iOS => BuildTargetGroup.iOS,
                _ => BuildTargetGroup.WebGL
            };
        }

        public string GetPlatformLabel()
        {
            return Platform switch
            {
                MiniGamePlatform.WeChatMiniGame => "微信小游戏",
                MiniGamePlatform.DouyinMiniGame => "抖音小游戏",
                MiniGamePlatform.WebGL => "WebGL",
                MiniGamePlatform.Android => "Android",
                MiniGamePlatform.iOS => "iOS",
                _ => Platform.ToString()
            };
        }
    }

    public static class MiniGameBuildPipeline
    {
        public static event Action<string> OnLog;
        public static event Action<float, string> OnProgress;

        static void Log(string message)
        {
            Debug.Log($"[Build] {message}");
            OnLog?.Invoke(message);
        }

        static void LogError(string message)
        {
            Debug.LogError($"[Build] {message}");
            OnLog?.Invoke($"[ERROR] {message}");
        }

        public static BuildReport Run(BuildConfig config)
        {
            var label = config.GetPlatformLabel();
            var target = config.GetBuildTarget();
            var group = config.GetBuildTargetGroup();

            Log($"===== 开始构建: {label} =====");

            // ── 微信小游戏：调用插件完整「生成并转换」流程 ─────────────────
            if (config.Platform == MiniGamePlatform.WeChatMiniGame)
            {
                RunWeChatBuild(config);
                return null;
            }

            if (config.Platform == MiniGamePlatform.DouyinMiniGame)
            {
                RunDouyinBuild(config);
                return null;
            }

            SidebarResourceSync.Sync(config.Platform);

            using (BuildEnvironmentScope.Begin(config.Platform, group))
            {
                OnProgress?.Invoke(0.1f, "切换构建平台...");
                if (config.SwitchBuildTarget && !EnsureBuildTarget(target, group, label, config.Interactive))
                {
                    LogError("切换构建平台失败");
                    return null;
                }

#if UNITY_ADDRESSABLES
                var providerMode = AddressablesPlatformProvider.ResolveMode(config.Platform);
                OnProgress?.Invoke(0.2f,
                    $"切换 Addressables 为{AddressablesPlatformProvider.GetModeLabel(providerMode)} Provider...");
                if (config.BuildAddressables)
                {
                    if (!AddressablesPlatformProvider.TryApply(config.Platform, $"{label} 构建"))
                    {
                        LogError("切换 Addressables Provider 失败");
                        return null;
                    }

                    OnProgress?.Invoke(0.4f, "构建Addressables内容...");
                    if (!AddressablesWeChatBuildMenu.BuildAddressablesContent())
                    {
                        LogError("Addressables构建失败");
                        return null;
                    }
                }
#else
                if (config.BuildAddressables)
                {
                    Log("未安装 Addressables，已跳过 Addressables 构建（本项目使用 Resources 等资源方案）。");
                }
#endif

                if (config.ApplyWebGLOptimizations && target == BuildTarget.WebGL)
                {
                    OnProgress?.Invoke(0.5f, "应用WebGL发布设置...");
                    WebGLCiBuild.ApplyReleaseSizeOptimizations();
                    TextureAstcOptimizer.OptimizeForWebGL();
                }

                var outputPath = ResolveOutputPath(config, target);
                Log($"输出路径: {outputPath}");

                OnProgress?.Invoke(0.6f, "构建Player...");
                var scenes = GetEnabledScenes();
                if (scenes == null)
                {
                    LogError("无可用构建场景");
                    return null;
                }

                var outputDir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
                if (!string.IsNullOrEmpty(outputDir))
                    Directory.CreateDirectory(outputDir);

                var options = BuildOptions.None;
                if (config.DevelopmentBuild)
                    options |= BuildOptions.Development;
                if (config.AutoRun)
                    options |= BuildOptions.AutoRunPlayer;

                var buildPlayerOptions = new BuildPlayerOptions
                {
                    scenes = scenes,
                    target = target,
                    targetGroup = group,
                    locationPathName = outputPath,
                    options = options
                };

                Log($"BuildPlayer → {buildPlayerOptions.locationPathName}");
                var report = BuildPipeline.BuildPlayer(buildPlayerOptions);

                OnProgress?.Invoke(1f, "构建完成");

                if (report != null)
                {
                    Log($"构建结果: {report.summary.result} | 耗时: {report.summary.totalTime} | 大小: {report.summary.totalSize} bytes");
                }

                return report;
            }
        }

        /// <summary>
        /// 微信小游戏专用构建入口（返回 bool 而非 BuildReport）。
        /// 1. 切换 Addressables 为微信 Provider 并构建内容
        /// 2. 调用 WXConvertCore.DoExport()（等同于插件「生成并转换」）
        /// </summary>
        public static bool RunWeChatBuild(BuildConfig config)
        {
            var group = config.GetBuildTargetGroup();
            SidebarResourceSync.Sync(MiniGamePlatform.WeChatMiniGame);

            using (BuildEnvironmentScope.Begin(MiniGamePlatform.WeChatMiniGame, group))
            {
                if (config.SwitchBuildTarget
                    && !EnsureBuildTarget(BuildTarget.WebGL, group, "微信小游戏", config.Interactive))
                {
                    LogError("切换 WebGL 平台失败");
                    return false;
                }

                OnProgress?.Invoke(0.05f, "准备微信导出 PlayerSettings（External 调试符号）...");
                WebGLCiBuild.EnsureWeChatExportPlayerSettings();
                if (WeChatTemplateBootstrap.TryEnsureTemplate(
                        MGKitEditorPaths.ProjectRoot,
                        out string wxTemplateName,
                        out string wxTemplateSrc)
                    && wxTemplateSrc != "already-present")
                {
                    AssetDatabase.Refresh();
                    Log($"已自动复制缺失的微信模板 {wxTemplateName}（来源: {wxTemplateSrc}）");
                }
                if (config.ApplyWebGLOptimizations)
                {
                    Log(
                        "已忽略「WebGL 发布优化」：该选项会关闭 Debug Symbols 并切换 H5 模板，与微信「生成并转换」冲突。");
                }

#if UNITY_ADDRESSABLES
                if (config.BuildAddressables)
                {
                    OnProgress?.Invoke(0.1f, "切换 Addressables 为微信 Provider...");
                    if (!AddressablesPlatformProvider.TryApply(MiniGamePlatform.WeChatMiniGame, "微信构建"))
                    {
                        LogError("切换 Addressables Provider 失败");
                        return false;
                    }

                    OnProgress?.Invoke(0.2f, "构建 Addressables 内容...");
                    if (!AddressablesWeChatBuildMenu.BuildAddressablesContent())
                    {
                        LogError("Addressables 构建失败");
                        return false;
                    }

                    Log("Addressables 构建完成（微信 Provider）");
                }
#else
                if (config.BuildAddressables)
                {
                    Log("未安装 Addressables，已跳过 Addressables 构建（本项目使用 Resources 等资源方案）。");
                }
#endif

                OnProgress?.Invoke(0.4f, "执行微信小游戏「生成并转换」...");
                Log("调用 WXConvertCore.DoExport()（等同于插件面板「生成并转换」）");

                if (!TryRunWeChatExport(out var exportError))
                {
                    Log("未检测到微信导出 API（WXConvertCore），回退为标准 WebGL 构建流程。");
                    var fallbackOutputPath = string.IsNullOrEmpty(config.OutputPath)
                        ? ResolveOutputPath(config, BuildTarget.WebGL)
                        : config.OutputPath;
                    if (!TryRunWebGLFallbackBuild(fallbackOutputPath))
                    {
                        LogError("WebGL 回退构建失败。");
                        return false;
                    }

                    OnProgress?.Invoke(1f, "构建完成（WebGL 回退）");
                    var fallbackArtifactDir = BuildArtifactPaths.ResolveArtifactDirectory(MiniGamePlatform.WeChatMiniGame, config);
                    BuildArtifactPaths.WriteCiOutputMarker(MiniGamePlatform.WeChatMiniGame, fallbackArtifactDir);
                    BuildCiManifest.Write(MiniGamePlatform.WeChatMiniGame, fallbackArtifactDir);
                    return true;
                }

                OnProgress?.Invoke(1f, "构建完成");

                if (!string.Equals(exportError, "SUCCEED", StringComparison.OrdinalIgnoreCase))
                {
                    LogError($"微信小游戏「生成并转换」失败，错误码: {exportError}，请查看 Console。");
                    return false;
                }

                Log("微信小游戏「生成并转换」完成");
                var artifactDir = BuildArtifactPaths.ResolveArtifactDirectory(MiniGamePlatform.WeChatMiniGame, config);
                BuildArtifactPaths.WriteCiOutputMarker(MiniGamePlatform.WeChatMiniGame, artifactDir);
                BuildCiManifest.Write(MiniGamePlatform.WeChatMiniGame, artifactDir);
                return true;
            }
        }

        /// <summary>
        /// 抖音小游戏：TTSDK 官方构建 API + 环境快照还原。
        /// </summary>
        public static bool RunDouyinBuild(BuildConfig config)
        {
            var group = config.GetBuildTargetGroup();
            SidebarResourceSync.Sync(MiniGamePlatform.DouyinMiniGame);

            using (BuildEnvironmentScope.Begin(MiniGamePlatform.DouyinMiniGame, group))
            {
                if (config.SwitchBuildTarget
                    && !EnsureBuildTarget(BuildTarget.WebGL, group, "抖音小游戏", config.Interactive))
                {
                    LogError("切换 WebGL 平台失败");
                    return false;
                }

#if UNITY_ADDRESSABLES
                if (config.BuildAddressables)
                {
                    // 构建期按平台切换到 TT Provider，构建结束由 BuildEnvironmentScope 还原工程原配置。
                    OnProgress?.Invoke(0.15f, "切换 Addressables 为抖音 Provider...");
                    if (!AddressablesPlatformProvider.TryApply(MiniGamePlatform.DouyinMiniGame, "抖音构建"))
                    {
                        LogError("切换 Addressables Provider 失败（抖音 TT Provider 不可用）");
                        return false;
                    }

                    OnProgress?.Invoke(0.2f, "构建 Addressables 内容...");
                    if (!AddressablesWeChatBuildMenu.BuildAddressablesContent())
                    {
                        LogError("Addressables 构建失败");
                        return false;
                    }
                }
#else
                if (config.BuildAddressables)
                {
                    Log("未安装 Addressables，已跳过 Addressables 构建（本项目使用 Resources 等资源方案）。");
                }
#endif

                OnProgress?.Invoke(0.5f, "应用抖音 CDN/StreamingAssets 配置...");
                var douyinContext = DouyinPostBuild.Prepare();

                OnProgress?.Invoke(0.6f, "调用 TTSDK 构建...");
                var buildPath = string.IsNullOrEmpty(config.OutputPath)
                    ? ResolveOutputPath(config, BuildTarget.WebGL)
                    : config.OutputPath;

                if (!DouyinBuildBackend.TryBuild(buildPath, out var outputPath, out var error))
                {
                    LogError($"抖音小游戏构建失败: {error}");
                    return false;
                }

                OnProgress?.Invoke(0.95f, "抖音产物后处理（符号表/CDN 镜像）...");
                DouyinPostBuild.Process(outputPath, douyinContext);

                Log($"抖音小游戏构建完成: {outputPath}");
                BuildArtifactPaths.WriteCiOutputMarker(MiniGamePlatform.DouyinMiniGame, outputPath);
                BuildCiManifest.Write(MiniGamePlatform.DouyinMiniGame, outputPath);
                return true;
            }
        }

        // ── Scripting Define Symbols 辅助方法 ──────────────────────────────

        /// <summary>
        /// 平台专属宏定义映射表。
        /// 每个平台只添加自己的宏，构建结束后通过 RestoreScriptingDefines 恢复原状。
        /// </summary>
        private static readonly Dictionary<MiniGamePlatform, string> PlatformDefines = new Dictionary<MiniGamePlatform, string>
        {
            { MiniGamePlatform.WeChatMiniGame, MGKitScriptingDefines.WeChat },
            { MiniGamePlatform.DouyinMiniGame, MGKitScriptingDefines.Douyin },
        };

        private static readonly string[] LegacyPlatformMacros =
        {
            MGKitScriptingDefines.LegacyWeChatPluginMacro,
        };

        /// <summary>
        /// 为指定平台写入对应的 Scripting Define Symbol，并返回修改前的原始定义列表（用于事后还原）。
        /// 对于没有专属宏的平台（WebGL / Android / iOS），此方法会移除所有平台专属宏。
        /// </summary>
        public static string ApplyScriptingDefines(MiniGamePlatform platform, BuildTargetGroup group)
        {
            PlayerSettings.GetScriptingDefineSymbolsForGroup(group, out var currentDefines);
            var defineList = new List<string>(currentDefines);
            var originalDefines = string.Join(";", defineList);

            // 移除所有平台专属宏及与微信插件冲突的废弃宏
            foreach (var define in PlatformDefines.Values.Concat(LegacyPlatformMacros))
                defineList.Remove(define);

            // 添加当前平台对应的宏
            if (PlatformDefines.TryGetValue(platform, out var targetDefine))
            {
                // CI 环境可能缺少平台 SDK 程序集（例如 WeChatWASM）。此时写入宏会触发编译错误（CS0246）。
                if (platform == MiniGamePlatform.WeChatMiniGame && !IsWeChatWasmAvailable())
                {
                    Log($"未检测到 WeChatWASM 程序集，跳过写入 {MGKitScriptingDefines.WeChat} 宏（将使用 WebGL 回退构建）。");
                }
                else
                {
                if (!defineList.Contains(targetDefine))
                    defineList.Add(targetDefine);
                Log($"已添加 Scripting Define: {targetDefine}");
                }
            }

            PlayerSettings.SetScriptingDefineSymbolsForGroup(group, defineList.ToArray());
            return originalDefines;
        }

        public static bool IsWeChatWasmAvailable()
        {
            // 只做存在性判断，避免直接引用 WeChatWASM 导致编译依赖。
            // 注意：插件（com.qq.weixin.minigame）把 WXConvertCore 编译进独立程序集 WxEditor，
            // 不带程序集名的 Type.GetType 只会在调用方程序集里查找，永远找不到，所以必须遍历已加载程序集。
            if (Type.GetType("WeChatWASM.WX, Assembly-CSharp") != null
                || Type.GetType("WeChatWASM.WX, Assembly-CSharp-Editor") != null
                || Type.GetType("WeChatWASM.WXConvertCore, Assembly-CSharp-Editor") != null
                || Type.GetType("WeChatWASM.WXConvertCore") != null)
                return true;

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                if (assemblies[i].GetType("WeChatWASM.WXConvertCore") != null)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 将 Scripting Define Symbols 还原为 ApplyScriptingDefines 调用前保存的原始值。
        /// </summary>
        public static void RestoreScriptingDefines(string previousDefines, BuildTargetGroup group)
        {
            if (previousDefines == null) return;
            PlayerSettings.SetScriptingDefineSymbolsForGroup(group, previousDefines.Split(';'));
            Log($"已还原 Scripting Define Symbols: {previousDefines}");
        }

        public static string ResolveOutputPath(BuildConfig config, BuildTarget target)
        {
            if (!string.IsNullOrEmpty(config.OutputPath))
                return config.OutputPath;

            var projectRoot = Path.GetDirectoryName(Application.dataPath);
            var dir = Path.Combine(projectRoot, config.DefaultOutputDir);
            Directory.CreateDirectory(dir);

            var productName = PlayerSettings.productName;
            if (target == BuildTarget.Android)
                return Path.Combine(dir, $"{productName}.apk");
            if (target == BuildTarget.iOS)
                return dir;

            return dir;
        }

        public static bool EnsureBuildTarget(
            BuildTarget target,
            BuildTargetGroup group,
            string label,
            bool interactive = true)
        {
            if (EditorUserBuildSettings.activeBuildTarget == target)
                return true;

            if (interactive)
            {
                var msg = $"当前平台不是 {label}，构建前需要切换。\n是否现在切换？";
                if (!EditorUtility.DisplayDialog("切换构建平台", msg, "切换", "取消"))
                    return false;
            }
            else
            {
                Log($"自动切换构建平台 → {label}");
            }

            if (EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
                return true;

            if (interactive)
                EditorUtility.DisplayDialog("切换失败", $"无法切换到 {label}。", "确定");
            else
                LogError($"无法切换到 {label}。");
            return false;
        }

        public static string[] GetEnabledScenes()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[Build] EditorBuildSettings 中无可用场景。");
                return null;
            }
            return scenes;
        }

        /// <summary>
        /// 判断某次构建是否是微信小游戏「生成并转换」成功（流程正常结束但无 BuildReport）。
        /// 用法：RunWeChatMiniGame 成功时返回 WeChatMiniGameSuccessReport（值为 null），
        /// 失败时返回 null 且日志已输出错误；所以需要额外标志位区分两种 null。
        /// 改进：通过返回一个静态 dummy 报告对象来区分「成功无报告」与「流程中断」，
        /// 但 BuildReport 无公开构造，改用 bool 标志位方案通过 ShowWeChatBuildResult。
        /// </summary>
        public static void ShowBuildResult(string label, BuildReport report)
        {
            if (report == null)
            {
                EditorUtility.DisplayDialog($"{label} 构建", "构建流程中断，请查看Console。", "确定");
                return;
            }

            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog($"{label} 构建完成",
                    $"产物目录：\n{report.summary.outputPath}\n\n耗时: {report.summary.totalTime}",
                    "确定");
            }
            else
            {
                EditorUtility.DisplayDialog($"{label} 构建失败",
                    $"结果：{report.summary.result}\n错误数：{report.summary.totalErrors}\n请查看 Console。",
                    "确定");
            }
        }

        /// <summary>
        /// 微信小游戏「生成并转换」专用结果弹窗。
        /// </summary>
        public static void ShowWeChatBuildResult(bool succeeded)
        {
            if (succeeded)
            {
                var dstPath = TryGetWeChatExportDst() ?? "（请查看微信小游戏插件配置中的导出路径）";
                EditorUtility.DisplayDialog("微信小游戏 构建完成",
                    $"生成并转换已完成。\n导出目录：\n{dstPath}\n\n请用微信开发者工具打开该目录。",
                    "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("微信小游戏 构建失败",
                    "生成并转换失败，请查看 Console 日志。",
                    "确定");
            }
        }

        public static void DiagnoseEnvironment()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("===== 构建环境诊断 =====");
            sb.AppendLine($"当前平台: {EditorUserBuildSettings.activeBuildTarget}");
            sb.AppendLine($"产品名: {PlayerSettings.productName}");
            sb.AppendLine($"包名: {PlayerSettings.applicationIdentifier}");
            sb.AppendLine($"Unity版本: {Application.unityVersion}");
            sb.AppendLine($"构建场景数: {EditorBuildSettings.scenes.Count(s => s.enabled)}");
#if UNITY_ADDRESSABLES
            AddressablesWeChatBuildMenu.LogProviderDiagnostics();
#else
            sb.AppendLine("Addressables: 未安装 (com.unity.addressables)");
#endif
            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// 通过反射调用微信导出 API，避免依赖编译期宏 MGKIT_WECHAT。
        /// </summary>
        static bool TryRunWeChatExport(out string exportError)
        {
            exportError = "UNKNOWN";
            var wxConvertCoreType = FindWeChatConvertCoreType();
            if (wxConvertCoreType == null)
                return false;

            var refreshMethod = wxConvertCoreType.GetMethod("RefreshEnableRenderThread",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            refreshMethod?.Invoke(null, null);

            var doExportMethod = wxConvertCoreType.GetMethod("DoExport",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (doExportMethod == null)
                return false;

            var result = doExportMethod.Invoke(null, new object[] { true });
            exportError = result?.ToString() ?? "NULL";
            return true;
        }

        /// <summary>
        /// 查找插件中的 WXConvertCore 类型。插件的类型位于 WxEditor 程序集，
        /// 无程序集名的 Type.GetType 找不到，因此遍历已加载程序集兜底。
        /// </summary>
        static Type FindWeChatConvertCoreType()
        {
            var type = Type.GetType("WeChatWASM.WXConvertCore, Assembly-CSharp-Editor")
                ?? Type.GetType("WeChatWASM.WXConvertCore");
            if (type != null)
                return type;

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                type = assemblies[i].GetType("WeChatWASM.WXConvertCore");
                if (type != null)
                    return type;
            }

            return null;
        }

        static bool TryRunWebGLFallbackBuild(string outputPath)
        {
            var scenes = GetEnabledScenes();
            if (scenes == null || scenes.Length == 0)
                return false;

            var outputDir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(outputDir))
                Directory.CreateDirectory(outputDir);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                locationPathName = outputPath,
                options = BuildOptions.None
            });

            return report != null && report.summary.result == BuildResult.Succeeded;
        }

        internal static string TryGetWeChatExportDst()
        {
            var wxConvertCoreType = Type.GetType("WeChatWASM.WXConvertCore, WxEditor")
                ?? Type.GetType("WeChatWASM.WXConvertCore, Assembly-CSharp-Editor")
                ?? Type.GetType("WeChatWASM.WXConvertCore");
            if (wxConvertCoreType == null)
                return null;

            var configField = wxConvertCoreType.GetField("config",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            var config = configField?.GetValue(null);
            if (config == null)
                return null;

            var projectConf = config.GetType().GetField("ProjectConf")?.GetValue(config);
            var dst = projectConf?.GetType().GetField("DST")?.GetValue(projectConf) as string;
            return string.IsNullOrEmpty(dst) ? null : dst;
        }
    }
}

#endif
