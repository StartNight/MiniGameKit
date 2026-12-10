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

        private const string ProjectRootFolder = "Assets/Resources/MiniGameKit";
        private const string LegacyProjectFolder = "Assets/Resources/MGKit";

        private static readonly string[] PrefabNames =
        {
            "SidebarButton.prefab",
            "SidebarWindow.prefab",
            "SidebarRewardTip.prefab"
        };

        /// <summary>按目标平台复制或移除项目内的侧边栏资源。</summary>
        public static void Sync(MiniGamePlatform platform)
        {
            MigrateLegacyFolder();

            if (platform == MiniGamePlatform.DouyinMiniGame)
                CopyToProject();
            else
                RemoveFromProject();
        }

        /// <summary>把旧的 Assets/Resources/MGKit 合并进 Assets/Resources/MiniGameKit。</summary>
        public static void MigrateLegacyFolder()
        {
            if (!AssetDatabase.IsValidFolder(LegacyProjectFolder))
                return;

            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "MiniGameKit");

            string[] entries = Directory.GetFileSystemEntries(Path.GetFullPath(LegacyProjectFolder));
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].EndsWith(".meta"))
                    continue;

                string name = Path.GetFileName(entries[i]);
                string source = LegacyProjectFolder + "/" + name;
                string target = ProjectRootFolder + "/" + name;

                bool targetExists = AssetDatabase.IsValidFolder(target)
                    || AssetDatabase.LoadAssetAtPath<Object>(target) != null;

                if (!targetExists)
                {
                    string error = AssetDatabase.MoveAsset(source, target);
                    if (!string.IsNullOrEmpty(error))
                        Debug.LogWarning($"[SidebarResourceSync] 迁移失败：{source} → {target}：{error}");
                }
                else if (name == "Sidebar" || FilesEqual(source, target))
                {
                    // 与统一目录重复的生成物 / 内容一致的旧资源，直接删除
                    AssetDatabase.DeleteAsset(source);
                }
                else
                {
                    Debug.LogWarning($"[SidebarResourceSync] 目标已存在，保留旧资源：{source}");
                }
            }

            if (IsFolderEmpty(LegacyProjectFolder))
                AssetDatabase.DeleteAsset(LegacyProjectFolder);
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
            EnsureFolder(ProjectRootFolder, "Sidebar");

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

                // 项目副本可能被 SidebarConfig 改过，不能用文件内容直接比较；
                // 这里记录包内模板的哈希，模板未变就保留项目副本。
                string sourceHash = ComputeFileHash(source);
                if (File.Exists(Path.GetFullPath(target)) && GetTemplateHash(PrefabNames[i]) == sourceHash)
                    continue;

                if (AssetDatabase.LoadAssetAtPath<GameObject>(target) != null)
                    AssetDatabase.DeleteAsset(target);

                if (!AssetDatabase.CopyAsset(source, target))
                {
                    Debug.LogError($"[SidebarResourceSync] 复制失败：{source} → {target}");
                    succeeded = false;
                    continue;
                }

                SetTemplateHash(PrefabNames[i], sourceHash);
            }

            AssetDatabase.SaveAssets();

            if (succeeded)
            {
                if (!SidebarConfigApplier.TryApplyToProjectCopy(out string applyError))
                    Debug.LogWarning($"[SidebarResourceSync] 侧边栏展示配置应用失败：{applyError}");

                Debug.Log($"[SidebarResourceSync] 已复制侧边栏资源到 {ProjectResourceFolder}");
            }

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

        private static bool IsFolderEmpty(string assetFolder)
        {
            string folderPath = Path.GetFullPath(assetFolder);
            if (!Directory.Exists(folderPath))
                return true;

            string[] entries = Directory.GetFileSystemEntries(folderPath);
            for (int i = 0; i < entries.Length; i++)
            {
                if (!entries[i].EndsWith(".meta"))
                    return false;
            }

            return true;
        }

        private static string TemplateHashKey(string prefabName)
        {
            return "MGKit.SidebarTemplateHash." + prefabName;
        }

        private static string GetTemplateHash(string prefabName)
        {
            return EditorPrefs.GetString(TemplateHashKey(prefabName), string.Empty);
        }

        private static void SetTemplateHash(string prefabName, string hash)
        {
            EditorPrefs.SetString(TemplateHashKey(prefabName), hash);
        }

        private static string ComputeFileHash(string assetPath)
        {
            string fullPath = Path.GetFullPath(assetPath);
            if (!File.Exists(fullPath))
                return string.Empty;

            byte[] bytes = File.ReadAllBytes(fullPath);
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < bytes.Length; i++)
                {
                    hash ^= bytes[i];
                    hash *= 16777619;
                }

                return hash.ToString("X8") + "_" + bytes.Length;
            }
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
