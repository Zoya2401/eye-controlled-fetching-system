using UnityEngine;
using System;

/// <summary>
/// 桌子交互脚本：配合 InteractionManager 和 RobotGraspController 使用。
/// 放置书籍时由 RobotGraspController 执行动画，本脚本负责验证放置位置和处理后续逻辑。
/// </summary>
public class Table : MonoBehaviour
{
    [Header("放置点偏移")]
    public Vector3 placeOffset = new Vector3(0, 0.05f, 0);   // 书籍放置在桌面上方的偏移量

    [Header("当前放置的书籍（可选）")]
    public Book currentBookOnTable;  // 如果桌子只能放一本书，可以记录

    // 事件：可用于 UI 更新
    public event Action<Table, Book> OnBookPlaced;
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(GetPlacePoint(), 0.05f);
    }

    private void Start()
    {
        // 初始没有书籍
        currentBookOnTable = null;
    }

    /// <summary>
    /// 由 InteractionManager 在确认放置后调用（机器人动画前）
    /// 实际放置动作由 RobotGraspController 完成，此方法仅验证并记录
    /// </summary>
    public void PlaceBookByRobot(Book book)
    {
        if (book == null)
        {
            Debug.LogWarning("PlaceBookByRobot: 传入的 Book 为空");
            return;
        }

        // 如果桌子已经有一本书，可以选择覆盖或拒绝（这里简单处理：直接替换）
        if (currentBookOnTable != null)
        {
            Debug.Log($"Table {name} 已经有一本书，将替换为 {book.name}");
        }

        // 更新书本状态（由书本自身标记为未抓取）
        ((Book)book).Place();   // 调用 Book 的 Place 方法，将 isHeld 设为 false

        currentBookOnTable = book;

        // 触发放置事件，可传递桌子引用和书籍
        OnBookPlaced?.Invoke(this, book);
        Debug.Log($"Table: {name} 接收到书籍 {book.name} 的放置");
    }

    /// <summary>
    /// 获取一个合适的放置点（世界坐标），用于机器人 IK 目标点
    /// 注意：RobotGraspController 的 PlaceSequence 中会使用目标位置的上方偏移，所以此处返回桌面上的点即可。
    /// </summary>
    public Vector3 GetPlacePoint()
    {
        return transform.position + placeOffset;
    }

    /// <summary>
    /// 可选：清除桌子上的书籍引用（当书籍被拿走时调用）
    /// </summary>
    public void ClearBook()
    {
        currentBookOnTable = null;
        Debug.Log($"Table {name} 上的书籍已被移除");
    }
}