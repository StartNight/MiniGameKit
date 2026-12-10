/****************************************************
 * FileName:		SidebarRewardTip
 * Description:		侧边栏复访奖励弹窗，仅负责关闭按钮引用。
 *
 *****************************************************/

using UnityEngine;
using UnityEngine.UI;

namespace MGKit
{
    /// <summary>
    /// 挂在 SidebarRewardTip 预制体根节点，声明关闭/确认按钮。
    /// </summary>
    public class SidebarRewardTip : MonoBehaviour
    {
        [Tooltip("关闭弹窗按钮")]
        public Button closeButton;
    }
}
