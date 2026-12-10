/****************************************************
 * FileName:		MiniGameKit
 * CompanyName:		苏州微游科技有限公司
 * Author:			Felix/李康康
 * Email:			kangkang.li@outlook.com
 * CreateTime:		2025-01-04 14:12:28
 * Version:			2.1
 * UnityVersion:	2022.3.43f1c1
 * Description:		兼容微信和抖音的小游戏工具包，广告逻辑委托给AdManager
 *
 *****************************************************/

using System;
using System.Collections.Generic;
using System.Threading;
using MGKit.Analytics;
using UnityEngine;

/// <summary>
/// 兼容微信和抖音的小游戏工具包
/// </summary>
namespace MGKit
{
    public class MiniGameKit : Singleton<MiniGameKit>
    {
        private IPlatformSDK _currentPlatform => AdManager.Instance.PlatformSDK;
        private bool isDestroyed = false;
        private string _bannerAdUnitId;

        // 小游戏生命周期事件，方便各业务系统订阅
        public static event Action OnMiniGameShow;

        public static event Action OnMiniGameHide;

        /// <summary>带启动参数的 OnShow（抖音侧边栏复访等场景使用）。</summary>
        public static event Action<Dictionary<string, object>> OnMiniGameShowWithOptions;

        /// <summary>当前运行平台；首次访问会完成 AdManager 初始化。</summary>
        public static MiniGamePlatform CurrentPlatform
        {
            get
            {
                EnsurePlatformSdk();
                return AdManager.Instance.CurrentPlatform;
            }
        }

        public override void AwakeOf()
        {
            base.AwakeOf();
            AdManager.Instance.Initialize();

            if (_currentPlatform != null)
            {
                _currentPlatform.OnShow += () => OnMiniGameShow?.Invoke();
                _currentPlatform.OnHide += () => OnMiniGameHide?.Invoke();
                _currentPlatform.OnShowWithOptions += options => OnMiniGameShowWithOptions?.Invoke(options);
            }

            OnMiniGameHide += GameAnalytics.TrackSessionEnd;
        }

        private void Start()
        {
            Debug.Log("[MGKit] Start");
            // 初始化移到了 AwakeOf 的 _currentPlatform.Initialize()
        }

        #region 广告接口 - 委托给 AdManager

        /// <summary>
        /// 显示插屏广告
        /// </summary>
        public void ShowInterstitialAd(string adId)
        {
            AdManager.Instance.ShowAd(AdType.Interstitial, adId);
        }

        /// <summary>
        /// 统一的激励视频展示接口（不干涉 Time.timeScale）
        /// </summary>
        public void ShowRewardedVideo(string adId, Action<bool> onRewardResult, Action onAdDisplayed = null, CancellationToken cancellationToken = default)
        {
            AdManager.Instance.ShowRewardedVideo(adId, onRewardResult, onAdDisplayed, cancellationToken);
        }

        /// <summary>
        /// 创建并加载 Banner 广告
        /// </summary>
        public void CreateBannerAd(string adId, int left = 0, int top = 1620, int width = 1080, int height = 300)
        {
            _bannerAdUnitId = adId;
            if (AdManager.Instance.IsInitialized)
            {
                AdManager.Instance.Config.SetAdUnitId(AdType.Banner, AdManager.Instance.CurrentPlatform, adId);
            }

            int bannerLeft = 0, bannerTop = 0, bannerWidth = 0, bannerHeight = 0;
            _currentPlatform?.GetBannerRect(left, top, width, height, out bannerLeft, out bannerTop, out bannerWidth, out bannerHeight);

            var banner = AdManager.Instance.LoadAd(AdType.Banner, adId);
            if (banner is IBannerAdUnit bannerUnit)
            {
                bannerUnit.SetPosition(bannerLeft, bannerTop);
                bannerUnit.SetSize(bannerWidth, bannerHeight);
            }
            else
            {
                Debug.LogWarning($"[MiniGameKit] Banner 广告不可用: adId={adId}, platform={AdManager.Instance.CurrentPlatform}");
            }
        }

        /// <summary>
        /// 显示Banner广告
        /// </summary>
        public void BannerAdShow(string adId = null)
        {
            AdManager.Instance.ShowAd(AdType.Banner, adId ?? _bannerAdUnitId);
        }

        /// <summary>
        /// 隐藏Banner广告
        /// </summary>
        public void BannerAdHide(string adId = null)
        {
            AdManager.Instance.HideAd(AdType.Banner, adId ?? _bannerAdUnitId);
        }

        /// <summary>
        /// 显示自定义广告
        /// </summary>
        public void ShowCustomAd()
        {
            AdManager.Instance.ShowAd(AdType.Custom);
        }

        #endregion 广告接口 - 委托给 AdManager

        #region 分享与平台功能

        /// <summary>
        /// 分享 App，直接调出分享界面
        /// </summary>
        public void ShareApp(string title = "", string query = "key1=val1&key2=val2", string analyticsEntry = "unknown", string titleKey = "")
        {
            if (string.IsNullOrEmpty(title))
            {
                title = Application.productName;
            }
            GameAnalytics.TrackShareInvoke(analyticsEntry, string.IsNullOrEmpty(titleKey) ? "default" : titleKey);
            _currentPlatform?.ShareApp(title, query);
        }

        /// <summary>
        /// 打开微信客服会话
        /// </summary>
        public void OpenCustomerService()
        {
            _currentPlatform?.OpenCustomerService();
        }

        /// <summary>
        /// 预加载推荐组件（微信 createPageManager）。
        /// </summary>
        public void PreloadRecommendPage(Action onComplete = null)
        {
            _currentPlatform?.PreloadRecommendPage(onComplete);
        }

        /// <summary>
        /// 拉起推荐组件。
        /// </summary>
        public void ShowRecommendPage(Action onSuccess = null, Action<RecommendPageError> onFail = null)
        {
            _currentPlatform?.ShowRecommendPage(onSuccess, onFail);
        }

        /// <summary>
        /// 拉起推荐组件；用户完成推荐后执行 onRecommended。
        /// </summary>
        public void ShowRecommendPageWithReward(
            Action onRecommended,
            Action onSuccess = null,
            Action<RecommendPageError> onFail = null)
        {
            _currentPlatform?.ShowRecommendPageWithReward(onRecommended, onSuccess, onFail);
        }

        /// <summary>
        /// 打开特定业务场景面板（如客服会话、游戏评星等）
        /// </summary>
        public void OpenBusinessView(string businessType = "servicecommentpage", Action<string> fail = null, Action<string> success = null)
        {
            _currentPlatform?.OpenBusinessView(businessType, fail, success);
        }

        /// <summary>检测是否支持侧边栏（抖音 CheckScene）。</summary>
        public static void CheckSidebarSupported(
            Action<bool> onResult,
            Action onComplete = null,
            Action<int, string> onError = null)
        {
            var platform = EnsurePlatformSdk();
            if (platform == null)
            {
                onResult?.Invoke(false);
                onComplete?.Invoke();
                return;
            }

            platform.CheckSidebarSupported(onResult, onComplete, onError);
        }

        /// <summary>跳转到侧边栏（抖音 NavigateToScene）。</summary>
        public static void NavigateToSidebar(
            Action onSuccess = null,
            Action onComplete = null,
            Action<int, string> onError = null)
        {
            EnsurePlatformSdk()?.NavigateToSidebar(onSuccess, onComplete, onError);
        }

        /// <summary>
        /// 是否从首页侧边栏卡片进入。
        /// options 为 null 时使用冷启动环境参数。
        /// </summary>
        public static bool IsFromSidebar(IReadOnlyDictionary<string, object> options = null)
        {
            var platform = EnsurePlatformSdk();
            if (platform != null)
                return platform.IsFromSidebar(options);

#if DOUYINMINIGAME
            if (options != null)
                return PlatformSidebarSupport.IsFromSidebarOptions(options);

            var env = DouyinEarlyInit.Env;
            return env != null
                && env.GetLaunchFrom() == "homepage"
                && env.GetLocation() == "sidebar_card";
#else
            return false;
#endif
        }

        static IPlatformSDK EnsurePlatformSdk()
        {
            var adManager = AdManager.Instance;
            if (adManager == null)
                return null;

            if (!adManager.IsInitialized)
                adManager.Initialize();

            return adManager.PlatformSDK;
        }

        #endregion 分享与平台功能

        #region 震动接口

        /// <summary>
        /// 短震动（轻微震动反馈）
        /// </summary>
        public void VibrateShort()
        {
            _currentPlatform?.VibrateShort();
        }

        /// <summary>
        /// 长震动（明显震动反馈）
        /// </summary>
        public void VibrateLong()
        {
            _currentPlatform?.VibrateLong();
        }

        #endregion 震动接口

        #region 平台兼容保留接口

        /// <summary>
        /// 上报进入可玩状态（微信 ReportGameStart / CrazyGames GameplayStart 等）
        /// </summary>
        public void ReportGameStart()
        {
            _currentPlatform?.ReportGameStart();
        }

        /// <summary>
        /// 会话开始 + 微信 ReportGameStart（合并重复调用入口）
        /// </summary>
        public void ReportSessionStart(int level, bool isNewUser)
        {
            ReportGameStart();
            GameAnalytics.TrackSessionStart(level, isNewUser);
        }

        /// <summary>
        /// 上报离开可玩状态（如 CrazyGames GameplayStop）
        /// </summary>
        public void ReportGameStop()
        {
#if CRAZYGAMES
            if (_currentPlatform is CrazyGamesPlatform crazyPlatform)
            {
                crazyPlatform.ReportGameStop();
            }
#endif
        }

        /// <summary>
        /// 小游戏 OnShow 事件注册 (已废弃，请直接订阅 MiniGameKit.OnMiniGameShow 事件)
        /// </summary>
        [Obsolete("Use MiniGameKit.OnMiniGameShow event instead")]
        public void WXOnShow()
        {
        }

        #endregion 平台兼容保留接口

        private void OnDestroy()
        {
            OnMiniGameHide -= GameAnalytics.TrackSessionEnd;
            isDestroyed = true;
            // PlatformSDK is now disposed by AdManager
        }
    }
}