/****************************************************
 * FileName:		SidebarUI
 * Description:		抖音侧边栏复访入口（必接能力）
 *                  场景中仅挂本脚本；满足条件时用 Resources.Load
 *                  按需加载侧边栏按键和侧边栏窗口两个预制体。
 *
 *****************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MGKit
{
    /// <summary>
    /// 抖音侧边栏复访入口。挂在场景中的空物体上，运行时按需加载 UI。
    /// 奖励逻辑通过 <see cref="onSidebarReward"/> 交给游戏侧处理。
    /// </summary>
    public class SidebarUI : MonoBehaviour
    {
        [Header("资源（Resources 路径，不带扩展名）")]
        [Tooltip("侧边栏浮动按键预制体")]
        public string buttonResourcePath = "MiniGameKit/Sidebar/SidebarButton";
        [Tooltip("侧边栏说明窗口预制体")]
        public string windowResourcePath = "MiniGameKit/Sidebar/SidebarWindow";
        [Tooltip("领奖提示弹窗预制体")]
        public string rewardTipResourcePath = "MiniGameKit/Sidebar/SidebarRewardTip";

        [Header("画布")]
        [Tooltip("运行时创建的 Canvas 排序层级")]
        public int canvasSortingOrder = 100;

        [Header("奖励")]
        [Tooltip("领取记录使用的 PlayerPrefs 键；留空则不记录（每次启动都可领）")]
        public string rewardPlayerPrefsKey = "MGKit.SidebarRewardClaimed";
        [Tooltip("勾选后每天可领一次；不勾选则只领一次")]
        public bool dailyReward;
        [Tooltip("从侧边栏返回并成功领奖时触发，由游戏侧发奖")]
        public UnityEvent onSidebarReward;

        private Canvas _canvas;
        private GameObject _buttonInstance;
        private GameObject _windowInstance;
        private GameObject _rewardTipInstance;
        private bool _subscribed;

        private void OnEnable()
        {
            if (_subscribed)
                return;

            MiniGameKit.OnMiniGameShowWithOptions += OnMiniGameShow;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed)
                return;

            MiniGameKit.OnMiniGameShowWithOptions -= OnMiniGameShow;
            _subscribed = false;
        }

        private void OnDestroy()
        {
            if (_canvas == null)
                return;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                DestroyImmediate(_canvas.gameObject);
                return;
            }
#endif
            Destroy(_canvas.gameObject);
        }

        private void Start()
        {
            if (IsRewardClaimed())
                return;

            // 冷启动即来自首页侧边栏
            if (MiniGameKit.IsFromSidebar())
            {
                GrantReward();
                return;
            }

            if (MiniGameKit.CurrentPlatform != MiniGamePlatform.DouyinMiniGame)
                return;

            MiniGameKit.CheckSidebarSupported(
                supported =>
                {
                    if (supported)
                        LoadSidebarButton();
                },
                null,
                (code, msg) => Debug.LogWarning($"[SidebarUI] 检测侧边栏支持失败：{code} {msg}"));
        }

        private void OnMiniGameShow(Dictionary<string, object> options)
        {
            if (!MiniGameKit.IsFromSidebar(options))
                return;

            GrantReward();
        }

        private void LoadSidebarButton()
        {
            if (this == null || _buttonInstance != null || IsRewardClaimed())
                return;

            var prefab = Resources.Load<GameObject>(buttonResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[SidebarUI] 未找到侧边栏按键资源：Resources/{buttonResourcePath}");
                return;
            }

            var canvas = EnsureCanvas();
            _buttonInstance = Instantiate(prefab, canvas.transform);
            _buttonInstance.name = "SidebarButton";

            var button = _buttonInstance.GetComponentInChildren<Button>(true);
            if (button == null)
            {
                Debug.LogError("[SidebarUI] 侧边栏按键预制体缺少 Button 组件");
                Destroy(_buttonInstance);
                _buttonInstance = null;
                return;
            }

            button.onClick.AddListener(OpenSidebarWindow);
        }

        private void OpenSidebarWindow()
        {
            if (IsRewardClaimed())
            {
                CloseAll();
                return;
            }

            if (_windowInstance != null)
            {
                _windowInstance.SetActive(true);
                HideButton();
                return;
            }

            var prefab = Resources.Load<GameObject>(windowResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[SidebarUI] 未找到侧边栏窗口资源：Resources/{windowResourcePath}");
                return;
            }

            var canvas = EnsureCanvas();
            _windowInstance = Instantiate(prefab, canvas.transform);
            _windowInstance.name = "SidebarWindow";
            _windowInstance.SetActive(true);
            HideButton();

            var view = _windowInstance.GetComponent<SidebarWindow>();
            if (view != null)
            {
                if (view.closeButton != null)
                    view.closeButton.onClick.AddListener(CloseSidebarWindow);
                if (view.openSidebarButton != null)
                    view.openSidebarButton.onClick.AddListener(OpenSidebar);
            }
        }

        private void CloseSidebarWindow()
        {
            if (_windowInstance != null)
                _windowInstance.SetActive(false);

            if (!IsRewardClaimed())
                ShowButton();
        }

        private void OpenSidebar()
        {
            MiniGameKit.NavigateToSidebar(
                () => Debug.Log("[SidebarUI] 已跳转侧边栏"),
                null,
                (code, msg) => Debug.LogWarning($"[SidebarUI] 跳转侧边栏失败：{code} {msg}"));
        }

        private void GrantReward()
        {
            if (IsRewardClaimed())
            {
                CloseAll();
                return;
            }

            MarkRewardClaimed();
            onSidebarReward?.Invoke();
            CloseAll();
            ShowRewardTip();
        }

        private void ShowRewardTip()
        {
            if (_rewardTipInstance != null)
                return;

            var prefab = Resources.Load<GameObject>(rewardTipResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[SidebarUI] 未找到领奖提示弹窗资源：Resources/{rewardTipResourcePath}");
                return;
            }

            var canvas = EnsureCanvas();
            _rewardTipInstance = Instantiate(prefab, canvas.transform);
            _rewardTipInstance.name = "SidebarRewardTip";

            var view = _rewardTipInstance.GetComponent<SidebarRewardTip>();
            var closeButton = view != null && view.closeButton != null
                ? view.closeButton
                : _rewardTipInstance.GetComponentInChildren<Button>(true);

            if (closeButton != null)
                closeButton.onClick.AddListener(CloseRewardTip);
        }

        private void CloseRewardTip()
        {
            if (_rewardTipInstance == null)
                return;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                DestroyImmediate(_rewardTipInstance);
                _rewardTipInstance = null;
                return;
            }
#endif
            Destroy(_rewardTipInstance);
            _rewardTipInstance = null;
        }

        private void CloseAll()
        {
            if (_windowInstance != null)
                _windowInstance.SetActive(false);
            HideButton();
        }

        private void HideButton()
        {
            if (_buttonInstance != null)
                _buttonInstance.SetActive(false);
        }

        private void ShowButton()
        {
            if (_buttonInstance != null)
                _buttonInstance.SetActive(true);
        }

        private Canvas EnsureCanvas()
        {
            if (_canvas != null)
                return _canvas;

            var go = new GameObject("SidebarCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = canvasSortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            return _canvas;
        }

        private bool IsRewardClaimed()
        {
            if (string.IsNullOrEmpty(rewardPlayerPrefsKey))
                return false;

            string saved = PlayerPrefs.GetString(rewardPlayerPrefsKey, string.Empty);
            if (string.IsNullOrEmpty(saved))
                return false;

            return !dailyReward || saved == TodayKey();
        }

        private void MarkRewardClaimed()
        {
            if (string.IsNullOrEmpty(rewardPlayerPrefsKey))
                return;

            PlayerPrefs.SetString(rewardPlayerPrefsKey, dailyReward ? TodayKey() : "1");
            PlayerPrefs.Save();
        }

        private static string TodayKey() => DateTime.Now.ToString("yyyy" + "MM" + "dd");
    }
}
