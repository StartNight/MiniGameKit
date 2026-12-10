#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MGKit.Editor
{
    /// <summary>
    /// 一键在当前场景添加抖音侧边栏入口脚本（不放置任何预制体）。
    /// </summary>
    public static class SidebarQuickAddMenu
    {
        private const string MenuPath = MGKitEditorPaths.MenuRoot + "一键添加抖音侧边栏";
        private const string ObjectName = "SidebarUI";

        [MenuItem(MenuPath, false, 50)]
        public static void AddSidebarUI()
        {
            var activeScene = SceneManager.GetActiveScene();
            var existing = Object.FindObjectsOfType<SidebarUI>(true);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i].gameObject.scene != activeScene)
                    continue;

                Selection.activeGameObject = existing[i].gameObject;
                EditorUtility.DisplayDialog("添加抖音侧边栏", "当前场景中已存在侧边栏入口脚本。", "确定");
                return;
            }

            var go = new GameObject(ObjectName);
            Undo.RegisterCreatedObjectUndo(go, "添加抖音侧边栏");
            Undo.AddComponent<SidebarUI>(go);

            SidebarResourceSync.SyncForCurrentDefines();

            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log($"[MiniGame] 已添加侧边栏入口脚本：{ObjectName}（运行时按需加载 UI）");
        }

        [MenuItem(MenuPath, true)]
        public static bool ValidateAddSidebarUI() => !EditorApplication.isPlaying;
    }
}

#endif
