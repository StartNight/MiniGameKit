# Editor 工具

所有菜单挂在 **`Tools/Minigame/`** 下。路径常量定义于 `MiniGameKit.Editor.MiniGameKitEditorPaths`，可通过 **`Tools/Minigame/项目设置`** 覆盖部分默认值（EditorPrefs，键前缀 `MiniGameKit.`）。

---

## 项目设置

| 菜单 | 说明 |
|------|------|
| `Tools/Minigame/项目设置` | 本地化 / 字体 / Android 签名三页签 |

### 可配置项

| 键 | 默认值 | 用途 |
|----|--------|------|
| I2 CSV | `Assets/Localization/I2UITable.csv` | CSV 导入源 |
| LanguageSource Asset | `Assets/Resources/I2Languages.asset` | I2 语言源 |
| 静态 TTF | `Assets/Fonts/simhei.ttf` | 字符写入目标字体 |
| 字符集输出目录 | `Assets/Fonts/FontSubsetPack` | 导出 txt / TMP 子集 |
| 本地化扫描目录 | `Assets/Localization` | 收集文案字符 |
| Prefab 扫描根 | `Assets` | TMP 分字体导出 |
| 脚本扫描目录 | `Assets/Scripts`（分号分隔多个） | C# 字符串字面量扫描 |
| Android Keystore | 空（可回退 `key/user.keystore`） | 签名路径与密码 |

---

## 本地化

| 菜单 | 类 | 说明 |
|------|-----|------|
| `Tools/Minigame/本地化/导入 I2 CSV` | `I2LocalizationCsvImporter` | 反射调用 I2，将 CSV 写入 LanguageSource；失败写 `I2ImportError.txt` |
| `Tools/Minigame/本地化/自动绑定 Localize 组件` | `I2LocalizeAutoBindWindow` | 扫描场景/Prefab 文本，按内容匹配 I2 词条并挂 `Localize` |

**依赖**：项目需安装 I2 Localization（未安装会弹窗提示）。

---

## UI

| 菜单 | 类 | 说明 |
|------|-----|------|
| `Tools/Minigame/UI/Text 转 TextMeshPro` | `TextToTextMeshProConverterWindow` | 批量将 Prefab 内 `UnityEngine.UI.Text` 换为 `TextMeshProUGUI`，尽量保留布局与引用 |
| `Tools/Minigame/一键添加抖音侧边栏` | `SidebarConfigWindow` | 打开「抖音侧边栏配置」窗口：配置第二步 UI、第三步奖励图标与文案，并可把配置应用到项目资源，或把 `SidebarUI` 脚本加入当前场景（**不放置任何预制体**）；运行时再按需 `Resources.Load` 按键与窗口。 |

### 侧边栏展示配置

「抖音侧边栏配置」窗口用于调整项目内 `SidebarWindow.prefab` 的展示内容，配置缓存在工程中：

| 配置项 | 字段 | 说明 |
|--------|------|------|
| 第二步 UI | `step2Sprite` | 第二步节点 `2` 的展示图 |
| 第三步奖励图标 | `step3Icon` | 第三步节点 `3` 的奖励图标 |
| 第三步奖励提示语 | `step3RewardText` | 节点 `3/Text (TMP)` 的文案 |
| 第三步说明 | `step3Prompt` | 节点 `Text (TMP) (2)` 的文案 |

- 配置文件：`Assets/Editor/MiniGameKit/SidebarConfig.asset`（`SidebarConfig`），首次打开窗口时自动创建，随工程提交。
- 留空的字段回退到包内模板默认值；「恢复默认值」会把配置清空，再点击「应用配置到项目资源」即可还原。
- 「应用配置到项目资源」由 `SidebarConfigApplier` 写入 `Assets/Resources/MiniGameKit/Sidebar/SidebarWindow.prefab`；包内模板保持不变，切换平台重新复制后会自动再次应用。
- 「添加到当前场景」由 `SidebarQuickAddMenu.TryAddToActiveScene` 创建空 `SidebarUI` 对象并挂脚本；支持 Undo，当前场景已有则选中并提示，Play Mode 下禁用。
- 配置修改不会影响包内模板，也不会触发资源重新复制（模板哈希不变时保持项目副本 GUID 稳定）。

### 侧边栏资源同步

预制体只在包内保存副本（`Runtime/UI/Sidebar/Prefabs`），由 `SidebarResourceSync` 按平台复制到项目 Resources：

| 时机 | 行为 |
|------|------|
| 切换到抖音平台 / 构建抖音小游戏 | 复制 `SidebarButton.prefab`、`SidebarWindow.prefab`、`SidebarRewardTip.prefab` 到 `Assets/Resources/MiniGameKit/Sidebar` |
| 切换到其它平台 / 构建其它平台 | 删除 `Assets/Resources/MiniGameKit/Sidebar`，避免资源打进无关包体 |
| 首次升级到新路径 | 自动把旧的 `Assets/Resources/MGKit` 内容合并到 `Assets/Resources/MiniGameKit` |
| 打开配置窗口 / 应用配置 / 添加到当前场景 | 按当前 `DOUYINMINIGAME` 宏执行上述同步，并在复制后应用展示配置 |
| 打开工程 / 域重载后 | 按当前 `DOUYINMINIGAME` 宏自动校正；包内模板哈希未变时不重新复制，保持项目副本 GUID 稳定 |

---

## 字体

| 菜单 | 类 | 说明 |
|------|-----|------|
| `Tools/Minigame/字体/收集全项目字符并写入 TTF` | `FontCharacterCollector` | 扫描脚本、本地化、Prefab 文本 → 去重 → 写入配置的 TTF + `字符.txt` |
| `Tools/Minigame/字体/按 TMP 字体导出字符集` | `FontCharacterCollector` | 按 Prefab 中 `TMP_Text.font` 分组导出字符集；**合并** `Assets/Localization` 下 CSV 与 `I2Languages.asset` 中**全部语言**译文 |

---

## 广告

| 菜单 | 类 | 说明 |
|------|-----|------|
| `Editor 工具栏右上角 / Platform Switcher` | `PlatformSwitchTool` | 下拉切换平台：微信 / 抖音 BGDT 通过增删 `Packages/manifest.json` 的 UPM 依赖（微信 `com.qq.weixin.minigame`；抖音 `com.bytedance.bgdt`，默认 `https://github.com/StartNight/com.bytedance.bgdt.git#v3.0.271`）。`Assets/Plugins/ByteGame`、CrazyGames 等非 UPM SDK 在 Active↔`SDKs/` 之间一律**复制**（恢复时保留归档；隔离时先复制再删 Active）。抖音仅在 UPM 不可用且无本地备份时，才 interactive 导入 MiniGameKit 内置 `.unitypackage`（离线兜底）。同步 Build Target 与宏。 |
| `Tools/Minigame/广告/广告管理器调试` | `AdManagerEditorWindow` | Play Mode 下测试 Banner/插屏/激励视频 |

---

## 构建

详见 [构建管线](build-pipeline.md)。Addressables Provider 三态切换见下文。

| 菜单 | 说明 |
|------|------|
| `构建/构建窗口` | 图形化 `BuildConfig` |
| `构建/构建当前平台 (...)` | 根据 Platform Switcher 激活的平台动态显示本地构建选项 |
| `构建/构建并运行当前平台 (Android)` | APK + 运行 (仅限 Android 平台可见) |
| `构建/诊断当前构建环境` | 环境诊断 |
| `构建/一键性能护航构建 (微信小游戏)` | 优化 + Addressables |
| `构建/优化/剥离 TrueShadow...` | UI 性能 |
| `构建/优化/批量关闭 UI 贴图 MipMaps` | 微信包体 |
| `构建/光照/将所有烘焙贴图加入 Addressables` | 光照贴图进组 |
| `构建/Addressables/*` | Provider 三态切换与构建（见下节） |

---

## Addressables Provider（微信 / 抖音 / Unity 默认）

菜单根路径：**`Tools/Minigame/构建/Addressables/`**（类 `AddressablesWeChatBuildMenu`）。

对所有含 `BundledAssetGroupSchema` 的分组（含 Localization 只读分组上的 schema）写入 AssetBundle Provider 与 Bundled Asset Provider；当前生效项在菜单上显示勾选。

### 三态切换

| 菜单 | Provider | 前置条件 |
|------|----------|----------|
| `切换到微信 Provider` | `WXAssetBundleProvider` + `WXBundledAssetProvider` | 需已切微信平台且 `MGKIT_WECHAT` 可用；否则弹窗拒绝 |
| `切换到抖音 Provider` | `TTAssetBundleProvider` + `TTBundledAssetProvider` | 需 StarkSDK 就绪且 `DOUYINMINIGAME` 可用；否则弹窗拒绝。同时写入 `Use AssetBundle Cache = false`、`Use AssetBundle CRC = Disabled` |
| `切换到 Unity 默认 Provider` | `AssetBundleProvider` + `BundledAssetProvider` | 始终可用 |

### 诊断与构建

| 菜单 | 说明 |
|------|------|
| `诊断 Provider 状态（输出到 Console）` | 列出各分组当前 Provider 与抖音 Cache/CRC 设置 |
| `构建内容（不切换 Provider）` | 保持当前 Provider，仅执行 `BuildPlayerContent` |
| `切换为微信并构建内容` | 切微信 Provider 后构建 |
| `切换为抖音并构建内容` | 切抖音 Provider 后构建 |
| `切换为默认并构建内容` | 切 Unity 默认 Provider 后构建 |

### CI 入口（无菜单）

| 方法 | 用途 |
|------|------|
| `BatchWeChat` | 切微信 Provider 并构建 |
| `BatchDouyin` | 切抖音 Provider 并构建 |
| `BatchDefault` | 切默认 Provider 并构建 |
| `BatchDiagnoseProviders` | 输出诊断到 Console |

示例：`-executeMethod MGKit.Editor.AddressablesWeChatBuildMenu.BatchDouyin`

### Platform Switcher 联动

Platform Switcher 切入平台成功后，会自动切换 Addressables Provider：

| 切入平台 | Addressables 行为 |
|----------|-------------------|
| 微信小游戏 | 自动 `ApplyWeChatProviders()` |
| 抖音小游戏且 StarkSDK 就绪 | 自动 `ApplyDouyinProviders()` |
| 其它平台，或抖音但 StarkSDK 未就绪 | 自动 `ApplyDefaultProviders()` |

Provider 切换失败时仅 `LogWarning`，**不回滚**已成功的平台宏 / SDK 切换。

### 抖音官方注意项

使用 TTAssetBundle 时，除切换 Provider 外还需在工程侧完成以下配置（MiniGameKit **不会**自动修改）：

1. **缓存资源域名**：在抖音开放平台 / 小游戏后台配置 Addressables 远程资源的缓存域名。详见官方文档 [使用 TTAssetBundle 优化内存](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/guide/performance-optimization-both/unity/startup/sc-webgl-tt-ab)。
2. **`StarkBuilderSettings` → Asset Bundle FS Enabled**：构建抖音小游戏前，请在 StarkSDK 构建设置中手动勾选 **Asset Bundle FS Enabled**。
3. **`TTUnload`**：TT Bundle 卸载须调用 `TTUnload`（非 Unity 默认 `Unload`）。`TTAssetBundleProvider` 内已在释放路径调用 `TTUnload`，无需业务层额外处理。

### 抖音导出后处理（DouyinPostBuild）

`MiniGameBuildPipeline.RunDouyinBuild` 在 TTSDK 构建前后会自动执行以下处理：

| 时机 | 行为 |
|------|------|
| 构建前 | 读取 `Assets/Editor/StarkBuilderSetting.asset` 的 `CDN` 字段。非空时规范化为 `<CDN 根>/tt/vX.Y`（版本取 `bundleVersion` 前两段），并开启 `UseDataCDNAsStreamingAssetsUrl`、`ClearStreamingAssets`；为空则保持包内 StreamingAssets 的本地模式。 |
| 构建后 | 把 `tt-minigame/webgl.symbols.json` 移到 `build/DouyinMiniGame/symbols/`，不进入小游戏包体（保留用于错误堆栈还原上传）。 |
| 构建后（CDN 模式） | 把 Addressables 产物镜像到 `ServerData/<ProductName>/tt/vX.Y/StreamingAssets/`，并移除包内 StreamingAssets。该镜像目录需整体上传到 `CDN` 指向的地址。 |

> 启用 CDN 模式后，需在抖音开放平台把 CDN 域名加入 **request 合法域名**，否则真机/模拟器无法拉取资源。完整小游戏工程仍输出在 `build/DouyinMiniGame/tt-minigame/`。

---

## Android

| 菜单 | 类 | 说明 |
|------|-----|------|
| `Tools/Minigame/Android/应用签名配置` | `AndroidKeystoreConfigurator` | 打开项目设置 Android 页 |
| `Tools/Minigame/Android/立即应用签名配置` | | 写入 `PlayerSettings.Android.*` |

`InitializeOnLoad` 会在 Editor 启动时自动 `ApplyIfConfigured()`。

---

## 其它 Editor 脚本

| 脚本 | 说明 |
|------|------|
| `ScriptHeaderProcessor` | 新 C# 文件自动插入标准文件头（公司/作者/版本等） |
| `CsvLineParser` | I2 CSV 行解析 |
| `ReflectionTypeUtility` | 按类型名反射查找 I2 等第三方类型 |
| `WebGLEmscriptenArgsPreprocessor` | WebGL 构建前处理 Emscripten 参数 |

---

## 文件头规范

新脚本默认头格式（与 README 一致）：

```csharp
/****************************************************
 * FileName:        {文件名}
 * CompanyName:     苏州微游科技有限公司
 * Author:          {作者}
 * ...
*****************************************************/
```

由 `ScriptHeaderProcessor` 在创建 `.cs` 时注入。
