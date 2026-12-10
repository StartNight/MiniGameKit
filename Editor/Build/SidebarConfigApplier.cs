#if UNITY_EDITOR

using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MGKit.Editor
{
    /// <summary>
    /// 把 SidebarConfig 里的第二步 / 第三步展示数据应用到项目内的侧边栏窗口副本。
    /// 未配置的字段回退到包内模板的默认值；包内模板保持不变，平台切换重新复制后会自动再次应用。
    /// </summary>
    public static class SidebarConfigApplier
    {
        private const string Step2NodeName = "2";
        private const string Step3NodeName = "3";
        private const string Step3RewardTextNode = "3/Text (TMP)";
        private const string Step3PromptNodeName = "Text (TMP) (2)";

        public static bool TryApplyToProjectCopy(out string error)
        {
            error = null;

            var config = SidebarConfig.LoadIfExists();

            string prefabPath = SidebarResourceSync.ProjectResourceFolder + "/SidebarWindow.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                error = $"未找到项目内的侧边栏窗口副本：{prefabPath}\n请先切换到抖音平台以同步资源。";
                return false;
            }

            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null)
            {
                error = $"无法加载预制体：{prefabPath}";
                return false;
            }

            var drawer = FindDrawer(contents.transform);
            if (drawer == null)
            {
                PrefabUtility.UnloadPrefabContents(contents);
                error = "侧边栏窗口预制体缺少第二步 / 第三步节点。";
                return false;
            }

            Sprite step2Sprite = config != null ? config.step2Sprite : null;
            Sprite step3Icon = config != null ? config.step3Icon : null;
            string step3RewardText = config != null ? config.step3RewardText : null;
            string step3Prompt = config != null ? config.step3Prompt : null;

            // 未配置的字段回退到包内模板默认值，保证清空配置后能恢复原始展示。
            if (step2Sprite == null || step3Icon == null ||
                string.IsNullOrEmpty(step3RewardText) || string.IsNullOrEmpty(step3Prompt))
            {
                Sprite defaultStep2;
                Sprite defaultStep3;
                string defaultRewardText;
                string defaultPrompt;
                if (TryGetTemplateDefaults(out defaultStep2, out defaultStep3, out defaultRewardText, out defaultPrompt))
                {
                    if (step2Sprite == null)
                        step2Sprite = defaultStep2;
                    if (step3Icon == null)
                        step3Icon = defaultStep3;
                    if (string.IsNullOrEmpty(step3RewardText))
                        step3RewardText = defaultRewardText;
                    if (string.IsNullOrEmpty(step3Prompt))
                        step3Prompt = defaultPrompt;
                }
            }

            bool changed = false;

            if (step2Sprite != null && ApplySprite(drawer, Step2NodeName, step2Sprite))
                changed = true;

            if (step3Icon != null && ApplySprite(drawer, Step3NodeName, step3Icon))
                changed = true;

            if (ApplyText(drawer, Step3RewardTextNode, step3RewardText))
                changed = true;

            if (ApplyText(drawer, Step3PromptNodeName, step3Prompt))
                changed = true;

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                AssetDatabase.SaveAssets();
            }

            PrefabUtility.UnloadPrefabContents(contents);

            if (changed)
                Debug.Log($"[SidebarConfig] 已应用侧边栏展示配置：{prefabPath}");

            return true;
        }

        private static Transform FindDrawer(Transform root)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                var child = root.GetChild(i);
                if (child.name == "BG" && child.childCount > 0)
                    return child;
            }

            return null;
        }

        private static bool ApplySprite(Transform drawer, string nodeName, Sprite sprite)
        {
            var image = FindImage(drawer, nodeName);
            if (image == null)
                return false;

            if (image.sprite == sprite)
                return false;

            image.sprite = sprite;
            return true;
        }

        private static bool ApplyText(Transform drawer, string nodePath, string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            var label = FindLabel(drawer, nodePath);
            if (label == null)
                return false;

            if (label.text == text)
                return false;

            label.text = text;
            return true;
        }

        private static Image FindImage(Transform drawer, string nodeName)
        {
            var node = drawer.Find(nodeName);
            if (node == null)
            {
                Debug.LogWarning($"[SidebarConfig] 缺少节点：{nodeName}");
                return null;
            }

            var image = node.GetComponent<Image>();
            if (image == null)
            {
                Debug.LogWarning($"[SidebarConfig] 节点缺少 Image：{nodeName}");
                return null;
            }

            return image;
        }

        private static TMP_Text FindLabel(Transform drawer, string nodePath)
        {
            var node = drawer.Find(nodePath);
            if (node == null)
            {
                Debug.LogWarning($"[SidebarConfig] 缺少节点：{nodePath}");
                return null;
            }

            var label = node.GetComponent<TMP_Text>();
            if (label == null)
            {
                Debug.LogWarning($"[SidebarConfig] 节点缺少 TMP_Text：{nodePath}");
                return null;
            }

            return label;
        }

        private static bool TryGetTemplateDefaults(
            out Sprite step2Sprite,
            out Sprite step3Icon,
            out string step3RewardText,
            out string step3Prompt)
        {
            step2Sprite = null;
            step3Icon = null;
            step3RewardText = null;
            step3Prompt = null;

            string templatePath = SidebarResourceSync.PackagePrefabFolder + "/SidebarWindow.prefab";
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(templatePath);
            var drawer = template == null ? null : FindDrawer(template.transform);
            if (drawer == null)
            {
                Debug.LogWarning($"[SidebarConfig] 未找到包内模板：{templatePath}");
                return false;
            }

            step2Sprite = GetSprite(drawer, Step2NodeName);
            step3Icon = GetSprite(drawer, Step3NodeName);
            step3RewardText = GetText(drawer, Step3RewardTextNode);
            step3Prompt = GetText(drawer, Step3PromptNodeName);
            return true;
        }

        private static Sprite GetSprite(Transform drawer, string nodeName)
        {
            var node = drawer.Find(nodeName);
            var image = node == null ? null : node.GetComponent<Image>();
            return image == null ? null : image.sprite;
        }

        private static string GetText(Transform drawer, string nodePath)
        {
            var node = drawer.Find(nodePath);
            var label = node == null ? null : node.GetComponent<TMP_Text>();
            return label == null ? null : label.text;
        }
    }
}

#endif
