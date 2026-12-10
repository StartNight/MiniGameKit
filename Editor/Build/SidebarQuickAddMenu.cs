#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MGKit.Editor
{
    /// <summary>
    /// 在当前场景创建侧边栏入口脚本对象（由配置窗口调用）。
    /// </summary>
    public static class SidebarQuickAddMenu
    {
        private const string ObjectName = "SidebarUI";

        public static bool TryAddToActiveScene(out string message)
        {
            message = null;
            if (EditorApplication.isPlaying)
            {
                message = "Play Mode 下不能添加侧边栏入口。";
                return false;
            }

            var activeScene = SceneManager.GetActiveScene();
            var existing = Object.FindObjectsOfType<SidebarUI>(true);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i].gameObject.scene != activeScene)
                    continue;

                Selection.activeGameObject = existing[i].gameObject;
                message = "当前场景中已存在侧边栏入口脚本。";
                return false;
            }

            var go = new GameObject(ObjectName);
            Undo.RegisterCreatedObjectUndo(go, "添加抖音侧边栏");
            Undo.AddComponent<SidebarUI>(go);

            SidebarResourceSync.SyncForCurrentDefines();

            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(activeScene);
            message = $"已添加侧边栏入口脚本：{ObjectName}（运行时按需加载 UI）";
            Debug.Log($"[MiniGame] {message}");
            return true;
        }
    }
}

#endif
