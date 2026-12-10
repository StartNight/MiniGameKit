using UnityEditor;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>
    /// 应用加载页配置窗口：选择平台后，把 Logo、文案与颜色应用到对应小游戏模板。
    /// </summary>
    public class LoadingPageConfigWindow : EditorWindow
    {
        private static readonly string[] PlatformLabels = { "抖音小游戏", "微信小游戏" };

        private LoadingPageConfig _config;
        private int _platformIndex;
        private Vector2 _scroll;
        private bool _showStyleSizes;
        private string _status;
        private MessageType _statusType = MessageType.Info;

        [MenuItem(MGKitEditorPaths.LoadingPageMenu, false, 50)]
        public static void Open()
        {
            var window = GetWindow<LoadingPageConfigWindow>("应用加载页配置");
            window.minSize = new Vector2(460, 560);
            window.Show();
        }

        private void OnEnable()
        {
            _config = LoadingPageConfig.LoadOrCreate();
        }

        private void OnDisable()
        {
            SaveConfig();
        }

        private void OnGUI()
        {
            if (_config == null)
                _config = LoadingPageConfig.LoadOrCreate();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUI.BeginChangeCheck();

            DrawPlatformSection();
            DrawConfigAssetSection();
            DrawLogoSection();
            DrawTextSection();
            DrawColorSection();
            DrawSizeSection();
            DrawActions();

            if (EditorGUI.EndChangeCheck())
                EditorUtility.SetDirty(_config);

            EditorGUILayout.EndScrollView();
        }

        private void DrawPlatformSection()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("目标平台", EditorStyles.boldLabel);
            _platformIndex = EditorGUILayout.Popup("平台", _platformIndex, PlatformLabels);
        }

        private void DrawConfigAssetSection()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("配置文件", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(LoadingPageConfig.ConfigAssetPath, EditorStyles.miniLabel);
            if (GUILayout.Button("定位", GUILayout.Width(56)))
                EditorGUIUtility.PingObject(_config);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawLogoSection()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("Logo", EditorStyles.boldLabel);

            // 用 Object 接收：Assets/WebGLTemplates 下的图片会被 Unity 以 DefaultAsset 导入，
            // 不能直接拖进 Texture2D 字段。
            var current = LoadLogoObject();
            var picked = EditorGUILayout.ObjectField("Logo 资源", current, typeof(Object), false);
            if (picked != current)
            {
                string pickedPath = picked == null ? string.Empty : AssetDatabase.GetAssetPath(picked);
                if (picked != null && !IsSupportedImage(pickedPath))
                {
                    _status = "请选择项目内的 PNG/JPG 图片资源。";
                    _statusType = MessageType.Error;
                }
                else
                {
                    _config.logoPath = pickedPath;
                    EditorUtility.SetDirty(_config);
                }
            }

            _config.logoPath = EditorGUILayout.TextField("资源路径", _config.logoPath);

            if (string.IsNullOrEmpty(_config.logoPath))
            {
                EditorGUILayout.HelpBox(
                    $"未指定 Logo，将使用默认资源：\n{LoadingPageConfig.DefaultLogoAssetPath}",
                    MessageType.None);
            }
            else
            {
                EditorGUILayout.HelpBox($"将复制：{_config.logoPath}", MessageType.None);
            }
        }

        private Object LoadLogoObject()
        {
            if (string.IsNullOrEmpty(_config.logoPath))
                return null;

            return AssetDatabase.LoadAssetAtPath<Object>(_config.logoPath);
        }

        private static bool IsSupportedImage(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return false;

            string ext = System.IO.Path.GetExtension(assetPath).ToLowerInvariant();
            return ext == ".png" || ext == ".jpg" || ext == ".jpeg";
        }

        private void DrawTextSection()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("文案", EditorStyles.boldLabel);
            _config.firstStartText = EditorGUILayout.TextField("首次加载", _config.firstStartText);
            _config.initText = EditorGUILayout.TextField("初始化中", _config.initText);
            _config.completeText = EditorGUILayout.TextField("加载完成", _config.completeText);
        }

        private void DrawColorSection()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("颜色", EditorStyles.boldLabel);
            _config.textColor = EditorGUILayout.ColorField("文字颜色", _config.textColor);
            _config.barColor = EditorGUILayout.ColorField("进度条颜色", _config.barColor);
        }

        private void DrawSizeSection()
        {
            EditorGUILayout.Space(6);
            _showStyleSizes = EditorGUILayout.Foldout(_showStyleSizes, "样式尺寸（可选）", true);
            if (!_showStyleSizes)
                return;

            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("文字", EditorStyles.miniBoldLabel);
            _config.textWidth = EditorGUILayout.IntField("宽度", _config.textWidth);
            _config.textHeight = EditorGUILayout.IntField("高度", _config.textHeight);
            _config.textBottom = EditorGUILayout.IntField("底部距离", _config.textBottom);
            _config.textFontSize = EditorGUILayout.IntField("字号", _config.textFontSize);
            _config.textLineHeight = EditorGUILayout.IntField("行高（微信）", _config.textLineHeight);

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("进度条", EditorStyles.miniBoldLabel);
            _config.barWidth = EditorGUILayout.IntField("宽度", _config.barWidth);
            _config.barHeight = EditorGUILayout.IntField("高度", _config.barHeight);
            _config.barPadding = EditorGUILayout.IntField("内边距", _config.barPadding);
            _config.barBottom = EditorGUILayout.IntField("底部距离", _config.barBottom);

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("图标", EditorStyles.miniBoldLabel);
            _config.iconWidth = EditorGUILayout.IntField("宽度", _config.iconWidth);
            _config.iconHeight = EditorGUILayout.IntField("高度", _config.iconHeight);
            _config.iconBottom = EditorGUILayout.IntField("底部距离", _config.iconBottom);
            EditorGUI.indentLevel--;
        }

        private void DrawActions()
        {
            EditorGUILayout.Space(12);

            if (GUILayout.Button("应用配置", GUILayout.Height(30)))
                ApplyToPlatform();

            if (GUILayout.Button("恢复默认值"))
            {
                _config.ResetToDefaults();
                EditorUtility.SetDirty(_config);
                _status = "已恢复默认值（尚未应用）。";
                _statusType = MessageType.Info;
            }

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, _statusType);
        }

        private void ApplyToPlatform()
        {
            SaveConfig();

            bool ok;
            string error;
            if (_platformIndex == 0)
                ok = DouyinLoadingPagePatchTool.TryApply(_config, out error);
            else
                ok = WeChatLoadingPagePatchTool.TryApply(_config, out error);

            if (ok)
            {
                _status = $"已应用到{PlatformLabels[_platformIndex]}。";
                _statusType = MessageType.Info;
                Debug.Log($"[MiniGame] 已应用{PlatformLabels[_platformIndex]}加载页配置。");
            }
            else
            {
                _status = error;
                _statusType = MessageType.Error;
                Debug.LogError($"[MiniGame] 应用{PlatformLabels[_platformIndex]}加载页配置失败：{error}");
            }
        }

        private void SaveConfig()
        {
            if (_config == null)
                return;

            EditorUtility.SetDirty(_config);
            AssetDatabase.SaveAssets();
        }
    }
}
