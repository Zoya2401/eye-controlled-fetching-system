using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 书籍交互脚本：配合 InteractionManager 和 RobotGraspController 使用。
/// 负责记录书籍是否被抓取、提供抓取/放置状态变更方法。
/// </summary>
public class Book : MonoBehaviour
{
    [Header("抓取状态")]
    public bool isHeld = false;          // 是否被机器人抓着

    // 可选：高亮组件引用（如果使用 Outline 组件）
    public Outline outlineComponent;      // 需要时拖入

    // 事件：可用于 UI 更新或音效
    public event Action<Book> OnPickup;
    public event Action<Book> OnPlace;

    private void Start()
    {
        // 如果未手动拖拽 outline 组件，尝试自动获取
        if (outlineComponent == null)
            outlineComponent = GetComponent<Outline>();
        // 初始状态未被抓取
        isHeld = false;
    }

    /// <summary>
    /// 由机器人抓取时调用（机器人动画完成后）
    /// </summary>
    public void PickupByRobot()
    {
        isHeld = true;
        // 关闭高亮（如果之前高亮着）
        if (outlineComponent != null)
            outlineComponent.enabled = false;
        // 触发拾取事件
        OnPickup?.Invoke(this);
        Debug.Log($"Book {name} 被机器人抓取");
    }

    /// <summary>
    /// 由机器人放置时调用（机器人放置动画完成后）
    /// </summary>
    public void Place()
    {
        isHeld = false;
        // 可在此处添加放置后的位置微调或特效
        OnPlace?.Invoke(this);
        Debug.Log($"Book {name} 被放置");
    }

    /// <summary>
    /// 可选：手动清除抓取状态（用于异常重置）
    /// </summary>
    public void ResetState()
    {
        isHeld = false;
        if (outlineComponent != null)
            outlineComponent.enabled = false;
    }
}