/****************************************************
 * FileName:		SidebarUI
 * Description:		抖音侧边栏复访入口（必接能力）
 *                  仅在支持侧边栏的宿主显示；从首页侧边栏返回时触发奖励事件。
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
    /// 抖音侧边栏复访入口。挂在 SidebarUI.prefab 根节点。
    /// 奖励逻辑通过 <see cref="onSidebarReward"/> 交给游戏侧处理。
    /// </summary>
    public class SidebarUI : MonoBehaviour
    {
        [Header("UI")]
        [Tooltip("点击后跳转抖音侧边栏的按钮")]
        public Button openSidebarBut;

        [Header("奖励")]
        [Tooltip("领取记录使用的 PlayerPrefs 键；留空则不记录（每次启动都可领）")]
        public string rewardPlayerPrefsKey = "MGKit.SidebarRewardClaimed";
        [Tooltip("勾选后每天可领一次；不勾选则只领一次")]
        public bool dailyReward;
        [Tooltip("从侧边栏返回并成功领奖时触发，由游戏侧发奖")]
        public UnityEvent onSidebarReward;

        private bool _subscribed;

        private void Awake()
        {
            if (openSidebarBut != null)
                openSidebarBut.onClick.AddListener(OpenSidebar);
        }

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

        private void Start()
        {
            if (IsRewardClaimed())
            {
                Hide();
                return;
            }

            // 冷启动即来自首页侧边栏
            if (MiniGameKit.IsFromSidebar())
            {
                GrantReward();
                return;
            }

            MiniGameKit.CheckSidebarSupported(supported =>
            {
                if (!supported)
                    Hide();
            });
        }

        private void OnMiniGameShow(Dictionary<string, object> options)
        {
            if (!MiniGameKit.IsFromSidebar(options))
                return;

            GrantReward();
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
                Hide();
                return;
            }

            MarkRewardClaimed();
            onSidebarReward?.Invoke();
            Hide();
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

        private static string TodayKey() => DateTime.Now.ToString("yyyyMMdd");

        private void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
