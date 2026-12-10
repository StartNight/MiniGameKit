#if UNITY_ADDRESSABLES
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>
    /// 按平台自动选择 Addressables Provider：
    /// 微信小游戏 → WX 系列；抖音小游戏 → TT 系列；其它平台 → Unity 默认。
    /// 项目未启用 Addressables（没有 <c>AddressableAssetSettings</c>）时全部跳过。
    /// </summary>
    public static class AddressablesPlatformProvider
    {
        /// <summary>项目是否启用了 Addressables（存在 Settings 资产）。</summary>
        public static bool IsEnabled => AddressableAssetSettingsDefaultObject.Settings != null;

        public static AddressablesProviderMode ResolveMode(MiniGamePlatform platform)
        {
            switch (platform)
            {
                case MiniGamePlatform.WeChatMiniGame:
                    return AddressablesProviderMode.WeChat;
                case MiniGamePlatform.DouyinMiniGame:
                    return AddressablesProviderMode.Douyin;
                default:
                    return AddressablesProviderMode.Default;
            }
        }

        public static string GetModeLabel(AddressablesProviderMode mode)
        {
            switch (mode)
            {
                case AddressablesProviderMode.WeChat:
                    return "微信";
                case AddressablesProviderMode.Douyin:
                    return "抖音";
                default:
                    return "Unity 默认";
            }
        }

        /// <summary>
        /// 将工程内的 Addressables 分组切换到平台对应的 Provider。
        /// </summary>
        /// <param name="platform">目标平台。</param>
        /// <param name="context">日志上下文（如「平台切换」「抖音构建」）。</param>
        /// <returns>
        /// 已切换或无需切换返回 true；项目未启用 Addressables 时也返回 true（跳过）。
        /// Provider 类型不可用或写入失败返回 false。
        /// </returns>
        public static bool TryApply(MiniGamePlatform platform, string context) =>
            TryApply(ResolveMode(platform), context);

        /// <summary>
        /// 将工程内的 Addressables 分组切换到指定 Provider。
        /// </summary>
        /// <param name="mode">目标 Provider。</param>
        /// <param name="context">日志上下文（如「平台切换」「抖音构建」）。</param>
        /// <returns>
        /// 已切换或无需切换返回 true；项目未启用 Addressables 时也返回 true（跳过）。
        /// Provider 类型不可用或写入失败返回 false。
        /// </returns>
        public static bool TryApply(AddressablesProviderMode mode, string context)
        {
            if (!IsEnabled)
            {
                Debug.Log($"[Addressables] 当前项目未启用 Addressables，跳过 Provider 切换（{context}）。");
                return true;
            }

            if (mode == AddressablesProviderMode.Douyin
                && !AddressablesWeChatBuildMenu.AreDouyinProviderTypesAvailable())
            {
                Debug.LogWarning(
                    "[Addressables] 抖音 TT Provider 类型不可用（需要 DOUYINMINIGAME 宏与 StarkSDK），" +
                    $"无法切换 Provider（{context}）。");
                return false;
            }

            if (!AddressablesWeChatBuildMenu.ApplyProviders(mode))
            {
                Debug.LogWarning(
                    $"[Addressables] 切换为{GetModeLabel(mode)} Provider 失败（{context}）。");
                return false;
            }

            Debug.Log($"[Addressables] 已按平台切换为{GetModeLabel(mode)} Provider（{context}）。");
            return true;
        }
    }
}
#endif
