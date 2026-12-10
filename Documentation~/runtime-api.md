# 运行时 API

## MiniGameKit

`MiniGameKit` 继承 `Singleton<MiniGameKit>`，是面向业务的**平台能力门面**。广告相关方法统一委托给 `AdManager`。

### 生命周期事件

```csharp
public static event Action OnMiniGameShow;
public static event Action OnMiniGameHide;
public static event Action<Dictionary<string, object>> OnMiniGameShowWithOptions;
```

微信/抖音在 `Start` 中注册 `WX.OnShow` / `TT.OnShow` 等并转发到上述事件。旧 API `WXOnShow()` 已废弃，请订阅事件。`OnMiniGameShowWithOptions` 额外携带宿主返回的参数（抖音侧边栏复访判断依赖其中的 `launch_from` / `location`）。

### 抖音侧边栏

| 方法 | 说明 |
|------|------|
| `CheckSidebarSupported(Action<bool> onResult, ...)` | 检测宿主是否支持侧边栏（抖音 `tt.checkScene`）；不支持时回调 `false` |
| `NavigateToSidebar(Action onSuccess = null, ...)` | 跳转侧边栏（抖音 `tt.navigateToScene({ scene: 'sidebar' })`） |
| `IsFromSidebar(IReadOnlyDictionary<string, object> options = null)` | 是否从首页侧边栏卡片进入；`options` 为空时读取冷启动启动参数 |

非抖音平台 `CheckSidebarSupported` 恒为 `false`、`IsFromSidebar` 恒为 `false`，可直接跨平台调用。

### 广告（委托 AdManager）

| 方法 | 说明 |
|------|------|
| `ShowInterstitialAd(string adId)` | 展示插屏 |
| `ShowRewardedVideo(string adId, Action<bool> onRewardResult)` | 激励视频；`true` 表示完整观看 |
| `CreateBannerAd(adId, left, top, width, height)` | 创建 Banner 并设置位置/尺寸后加载 |
| `BannerAdShow()` / `BannerAdHide()` | 显示/隐藏当前 Banner |
| `ShowCustomAd()` | 自定义广告 |

**已废弃**（内部转调 `ShowRewardedVideo`）：

- `ShowRewardedVideoAd`
- `CreateRewardedVideoAd`

**v2.1 行为**：激励视频**不会**修改 `Time.timeScale`；暂停游戏请在回调中自行处理。

### 分享与微信能力

| 方法 | 平台 | 说明 |
|------|------|------|
| `ShareApp(title, query)` | 微信/抖音 | `query` 默认 `"key1=val1&key2=val2"`，用于渠道参数 |
| `OpenCustomerService()` | 微信 | 打开客服会话 |
| `OpenBusinessView(businessType, fail, success)` | 微信 | 打开业务场景，默认 `servicecommentpage` |
| `WXReportGameStart()` | 微信 | 上报游戏开始 |

抖音 `Start` 时会调用 `TT.InitSDK()`；微信会 `ShowShareMenu`。

### 振动

| 方法 | 说明 |
|------|------|
| `VibrateShort()` | 短震；微信/抖音/WebGL/原生各有实现 |
| `VibrateLong()` | 长震 |

WebGL 非 Editor 通过 `__Internal` 的 `Vibrate(ms)`；Android/iOS 使用 `Handheld.Vibrate()`。

### 使用示例

```csharp
// 分享带渠道参数
MiniGameKit.Instance.ShareApp("来一局！", "from=lobby&uid=123");

// 激励视频
MiniGameKit.Instance.ShowRewardedVideo(rewardAdId, ok =>
{
    if (ok) GrantCoins(100);
});

// 前后台
void OnEnable()
{
    MiniGameKit.OnMiniGameHide += PauseGame;
    MiniGameKit.OnMiniGameShow += ResumeGame;
}
```

---

## AdManager

完整广告 API 见 [广告系统](ad-system.md)。常用入口：

```csharp
AdManager.Instance.Initialize();
AdManager.Instance.ShowRewardedVideo(adId, isRewarded => { });
AdManager.Instance.ShowAd(AdType.Banner);
AdManager.Instance.SetEnableAd(false); // 全局关闭
```

`SetEnableAd(false)` 时，`ShowRewardedVideo` 会直接回调 `true`（便于无广告环境测试）。

---

## Singleton&lt;T&gt;

```csharp
public class Singleton<T> : MonoBehaviour where T : Singleton<T>
```

- 首次访问 `Instance` 时 `FindFirstObjectByType`（Unity 2022+），找不到则新建 GameObject。
- `Awake` 中去重、`DontDestroyOnLoad`（可通过 `protected virtual bool DontDestroy` 关闭）。
- 子类重写 `AwakeOf()` 做初始化（`MiniGameKit` 在 `AwakeOf` 中调用 `TT.InitSDK()`）。

---

## MiniGameInit

简单 `MonoBehaviour`：在 `Start` 中于微信平台调用 `WX.ReportGameStart()`。可挂在启动场景任意物体上。

---

## SkipUnityLogo

非 Editor 构建时通过 `RuntimeInitializeOnLoadMethod(BeforeSplashScreen)` 尽快停止 Unity Splash：

- **WebGL**：监听 `Application.focusChanged` 后 `SplashScreen.Stop`
- **其它平台**：后台线程调用 `SplashScreen.Stop`

无需在场景中挂载组件。

---

## SidebarUI（抖音侧边栏入口）

场景中只需挂 `MGKit.SidebarUI` 脚本（**`Tools/Minigame/一键添加抖音侧边栏`** 会创建一个空的 `SidebarUI` 对象并挂上脚本）。按键与窗口都在运行时按需用 `Resources.Load` 加载：

| 资源 | Resources 路径 | 包内副本 |
|------|----------------|----------|
| 按键预制体 | `MiniGameKit/Sidebar/SidebarButton` | `Runtime/UI/Sidebar/Prefabs/SidebarButton.prefab` |
| 窗口预制体 | `MiniGameKit/Sidebar/SidebarWindow` | `Runtime/UI/Sidebar/Prefabs/SidebarWindow.prefab` |
| 领奖弹窗 | `MiniGameKit/Sidebar/SidebarRewardTip` | `Runtime/UI/Sidebar/Prefabs/SidebarRewardTip.prefab` |

包内只保存预制体副本。切换到抖音平台（或构建抖音包）时，`SidebarResourceSync` 会把上述预制体复制到项目 `Assets/Resources/MiniGameKit/Sidebar`；切换到其它平台时删除该子目录，避免资源进入无关平台的包体。项目级 Resources 资源统一放在 `Assets/Resources/MiniGameKit` 下（旧 `MGKit` 目录会自动合并）。

`SidebarUI` 字段：

| 字段 | 说明 |
|------|------|
| `buttonResourcePath` / `windowResourcePath` / `rewardTipResourcePath` | 上述预制体的 Resources 路径 |
| `canvasSortingOrder` | 运行时创建 Canvas 的排序层级 |
| `rewardPlayerPrefsKey` | 领取记录键，默认 `MGKit.SidebarRewardClaimed`；留空则每次启动都可领 |
| `dailyReward` | 勾选后每天可领一次，否则只领一次 |
| `onSidebarReward` | 从侧边栏返回且成功领奖时触发，由游戏侧发奖 |

`SidebarWindow` 字段：`closeButton`（关闭窗口）、`openSidebarButton`（调用 `NavigateToSidebar`）。

行为：

- `Start` 时已领过奖励 → 不加载；冷启动即来自侧边栏 → 直接发奖；非抖音平台 → 不加载。
- 抖音平台下调用 `CheckSidebarSupported`，支持才加载浮动按键。
- 点击浮动按键 → 加载窗口；窗口关闭后恢复按键。
- 运行中从后台回到前台时监听 `OnMiniGameShowWithOptions`，`IsFromSidebar(options)` 为真则发奖并关闭全部入口。
- 领奖时加载 `SidebarRewardTip` 弹窗提示「奖励提示道具一次」，**不发放实际道具**；需要真实发奖时监听 `onSidebarReward`。
- Editor 中平台为 `Editor`，不会加载 UI；请在各平台真机/开发者工具中验证。
