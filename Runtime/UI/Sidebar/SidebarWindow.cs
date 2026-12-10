/****************************************************
 * FileName:		SidebarWindow
 * Description:		侧边栏说明窗口的按钮引用，供 SidebarUI 在运行时绑定。
 *
 *****************************************************/

using UnityEngine;
using UnityEngine.UI;

namespace MGKit
{
    /// <summary>
    /// 挂在 SidebarWindow 预制体根节点，声明窗口内的关闭与跳转按钮。
    /// </summary>
    public class SidebarWindow : MonoBehaviour
    {
        [Tooltip("关闭窗口按钮")]
        public Button closeButton;
        [Tooltip("跳转抖音侧边栏按钮")]
        public Button openSidebarButton;
    }
}
