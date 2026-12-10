#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>
    /// 抖音侧边栏配置窗口：配置第二步 UI、第三步奖励图标与文案，
    /// 并把配置应用到项目内的侧边栏资源，或把入口脚本加入当前场景。
    /// </summary>
    public class SidebarConfigWindow : EditorWindow
    {
        private SidebarConfig _config;
        private Vector2 _scroll;
        private string _status;
        private MessageType _statusType = MessageType.Info;

        [MenuItem(MGKitEditorPaths.MenuRoot + "一键添加抖音侧边栏", false, 50)]
        public static void Open()
        {
            var window = GetWindow<SidebarConfigWindow>("抖音侧边栏配置");
            window.minSize = new Vector2(460, 460);
            window.Show();
        }

        private void OnEnable()
        {
            _config = SidebarConfig.LoadOrCreate();
        }

        private void OnDisable()
        {
            SaveConfig();
        }

        private void OnGUI()
        {
            if (_config == null)
                _config = SidebarConfig.LoadOrCreate();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUI.BeginChangeCheck();

            DrawConfigAssetSection();
            DrawPlatformSection();
            DrawStep2Section();
            DrawStep3Section();
            DrawActions();

            if (EditorGUI.EndChangeCheck())
                EditorUtility.SetDirty(_config);

            EditorGUILayout.EndScrollView();
        }

        private void DrawConfigAssetSection()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("配置文件", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(SidebarConfig.ConfigAssetPath, EditorStyles.miniLabel);
            if (GUILayout.Button("定位", GUILayout.Width(56)))
                EditorGUIUtility.PingObject(_config);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawPlatformSection()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("当前平台", EditorStyles.boldLabel);

            if (IsDouyinActive())
            {
                EditorGUILayout.HelpBox("当前已启用 DOUYINMINIGAME，可应用配置到项目资源。", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "当前未切换到抖音平台。配置会保存在项目中，但需要切换到抖音后才能应用。",
                    MessageType.Warning);
            }
        }

        private void DrawStep2Section()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("第二步 UI", EditorStyles.boldLabel);
            _config.step2Sprite = EditorGUILayout.ObjectField(
                "展示图", _config.step2Sprite, typeof(Sprite), false) as Sprite;

            if (_config.step2Sprite == null)
                EditorGUILayout.HelpBox("留空则使用预制体默认图片。", MessageType.None);
        }

        private void DrawStep3Section()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("第三步奖励", EditorStyles.boldLabel);
            _config.step3Icon = EditorGUILayout.ObjectField(
                "奖励 Icon", _config.step3Icon, typeof(Sprite), false) as Sprite;
            _config.step3RewardText = EditorGUILayout.TextField("奖励提示语", _config.step3RewardText);
            _config.step3Prompt = EditorGUILayout.TextField("第三步说明", _config.step3Prompt);

            if (_config.step3Icon == null)
                EditorGUILayout.HelpBox("Icon 留空则使用预制体默认图标。", MessageType.None);
        }

        private void DrawActions()
        {
            EditorGUILayout.Space(12);

            if (GUILayout.Button("应用配置到项目资源", GUILayout.Height(30)))
                ApplyConfig();

            if (GUILayout.Button("添加到当前场景", GUILayout.Height(30)))
                AddToScene();

            if (GUILayout.Button("恢复默认值"))
            {
                _config.step2Sprite = null;
                _config.step3Icon = null;
                _config.step3RewardText = "提示道具×1";
                _config.step3Prompt = "3.进入游戏领提示道具";
                EditorUtility.SetDirty(_config);
                _status = "已恢复默认值，点击“应用配置到项目资源”后生效。";
                _statusType = MessageType.Info;
            }

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, _statusType);
        }

        private void ApplyConfig()
        {
            SaveConfig();

            SidebarResourceSync.SyncForCurrentDefines();

            if (!SidebarConfigApplier.TryApplyToProjectCopy(out string error))
            {
                _status = error;
                _statusType = MessageType.Error;
                Debug.LogError($"[MiniGame] 应用抖音侧边栏配置失败：{error}");
                return;
            }

            _status = "已应用到项目内的侧边栏资源。";
            _statusType = MessageType.Info;
            Debug.Log($"[MiniGame] 已应用抖音侧边栏配置：{SidebarResourceSync.ProjectResourceFolder}");
        }

        private void AddToScene()
        {
            if (!SidebarQuickAddMenu.TryAddToActiveScene(out string message))
            {
                _status = message;
                _statusType = MessageType.Warning;
                return;
            }

            _status = message;
            _statusType = MessageType.Info;
        }

        private static bool IsDouyinActive()
        {
            string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(
                EditorUserBuildSettings.selectedBuildTargetGroup);
            return defines.Contains(MGKitScriptingDefines.Douyin);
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

#endif
