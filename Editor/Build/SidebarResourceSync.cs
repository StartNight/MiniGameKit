#if UNITY_EDITOR

using System.IO;
using UnityEditor;
using UnityEngine;

namespace MGKit.Editor
{
    /// <summary>
    /// 侧边栏 UI 资源同步：
    /// 包内只保留预制体副本；切到抖音时复制到项目 Resources，
    /// 其它平台则从项目 Resources 移除，避免打进无关平台包体。
    /// </summary>
    public static class SidebarResourceSync
    {
        public const string PackagePrefabFolder =
            "Packages/com.loveminigame.minigamekit/Runtime/UI/Sidebar/Prefabs";

        public const string ProjectResourceFolder = "Assets/Resources/MiniGameKit/Sidebar";

        private static readonly string[] PrefabNames =
        {
            "SidebarButton.prefab",
            "SidebarWindow.prefab"
        };

        /// <summary>按目标平台复制或移除项目内的侧边栏资源。</summary>
        public static void Sync(MiniGamePlatform platform)
        {
            if (platform == MiniGamePlatform.DouyinMiniGame)
                CopyToProject();
            else
                RemoveFromProject();
        }

        /// <summary>按当前脚本宏（DOUYINMINIGAME）同步。</summary>
        public static void SyncForCurrentDefines()
        {
            string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(
                EditorUserBuildSettings.selectedBuildTargetGroup);

            Sync(defines.Contains(MGKitScriptingDefines.Douyin)
                ? MiniGamePlatform.DouyinMiniGame
                : MiniGamePlatform.Editor);
        }

        public static bool CopyToProject()
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "MiniGameKit");
            EnsureFolder("Assets/Resources/MiniGameKit", "Sidebar");

            bool succeeded = true;
            for (int i = 0; i < PrefabNames.Length; i++)
            {
                string source = PackagePrefabFolder + "/" + PrefabNames[i];
                string target = ProjectResourceFolder + "/" + PrefabNames[i];

                if (AssetDatabase.LoadAssetAtPath<GameObject>(source) == null)
                {
                    Debug.LogError($"[SidebarResourceSync] 缺少包内预制体：{source}");
                    succeeded = false;
                    continue;
                }

                // 内容一致就不重写，保持目标资源 GUID 稳定
                if (FilesEqual(source, target))
                    continue;

                if (AssetDatabase.LoadAssetAtPath<GameObject>(target) != null)
                    AssetDatabase.DeleteAsset(target);

                if (!AssetDatabase.CopyAsset(source, target))
                {
                    Debug.LogError($"[SidebarResourceSync] 复制失败：{source} → {target}");
                    succeeded = false;
                }
            }

            AssetDatabase.SaveAssets();

            if (succeeded)
                Debug.Log($"[SidebarResourceSync] 已复制侧边栏资源到 {ProjectResourceFolder}");

            return succeeded;
        }

        public static void RemoveFromProject()
        {
            if (!AssetDatabase.IsValidFolder(ProjectResourceFolder))
                return;

            AssetDatabase.DeleteAsset(ProjectResourceFolder);
            Debug.Log($"[SidebarResourceSync] 已从项目 Resources 移除侧边栏资源：{ProjectResourceFolder}");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static bool FilesEqual(string sourceAssetPath, string targetAssetPath)
        {
            string sourcePath = Path.GetFullPath(sourceAssetPath);
            string targetPath = Path.GetFullPath(targetAssetPath);
            if (!File.Exists(sourcePath) || !File.Exists(targetPath))
                return false;

            byte[] sourceBytes = File.ReadAllBytes(sourcePath);
            byte[] targetBytes = File.ReadAllBytes(targetPath);
            if (sourceBytes.Length != targetBytes.Length)
                return false;

            for (int i = 0; i < sourceBytes.Length; i++)
            {
                if (sourceBytes[i] != targetBytes[i])
                    return false;
            }

            return true;
        }
    }
}

#endif
