#if UNITY_EDITOR

using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MGKit.Editor
{
    /// <summary>
    /// 一键把抖音侧边栏 UI 预制体加入当前场景。
    /// </summary>
    public static class SidebarQuickAddMenu
    {
        private const string PrefabPath =
            "Packages/com.loveminigame.minigamekit/Runtime/UI/Sidebar/SidebarUI.prefab";
        private const string MenuPath = MGKitEditorPaths.MenuRoot + "一键添加抖音侧边栏";

        private static readonly Type CanvasScalerType =
            Type.GetType("UnityEngine.UI.CanvasScaler, UnityEngine.UI");

        private static readonly Type GraphicRaycasterType =
            Type.GetType("UnityEngine.UI.GraphicRaycaster, UnityEngine.UI");

        [MenuItem(MenuPath, false, 50)]
        public static void AddSidebarUI()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("添加抖音侧边栏", $"未找到预制体：\n{PrefabPath}", "确定");
                return;
            }

            var activeScene = SceneManager.GetActiveScene();
            var existing = UnityEngine.Object.FindObjectsOfType<SidebarUI>(true);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i].gameObject.scene != activeScene)
                    continue;

                Selection.activeGameObject = existing[i].gameObject;
                EditorUtility.DisplayDialog("添加抖音侧边栏", "当前场景中已存在侧边栏 UI。", "确定");
                return;
            }

            var canvas = FindOrCreateCanvas();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
            Undo.RegisterCreatedObjectUndo(instance, "添加抖音侧边栏");

            if (instance.GetComponent<RectTransform>() is RectTransform rect)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.localScale = Vector3.one;
            }

            instance.transform.SetAsLastSibling();
            Selection.activeGameObject = instance;

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[MiniGame] 已添加抖音侧边栏 UI：{instance.name}");
        }

        [MenuItem(MenuPath, true)]
        public static bool ValidateAddSidebarUI() => !EditorApplication.isPlaying;

        private static Canvas FindOrCreateCanvas()
        {
            var activeScene = SceneManager.GetActiveScene();
            var canvases = UnityEngine.Object.FindObjectsOfType<Canvas>(true);
            Canvas fallback = null;
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i].gameObject.scene != activeScene)
                    continue;

                if (canvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                    return canvases[i];

                if (fallback == null)
                    fallback = canvases[i];
            }

            if (fallback != null)
                return fallback;

            var go = new GameObject("Canvas", typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(go, "创建 Canvas");

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            if (CanvasScalerType != null)
                go.AddComponent(CanvasScalerType);
            if (GraphicRaycasterType != null)
                go.AddComponent(GraphicRaycasterType);

            return canvas;
        }
    }
}

#endif
