using UnityEngine;

public class RobotController : MonoBehaviour
{
    public float moveSpeed = 5f;      // 移动速度
    public float rotateSpeed = 180f;  // 旋转速度（度/秒）

    private CharacterController controller;

    // 方向状态
    private bool moveForward;
    private bool moveBackward;
    private bool rotateLeft;
    private bool rotateRight;

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

 
    private bool rotationInputEnabled = true;  // 新增

    public void SetRotationInputEnabled(bool enabled)
    {
        rotationInputEnabled = enabled;
        // 如果禁用，则立即清除旋转状态，防止残留
        if (!enabled)
        {
            rotateLeft = false;
            rotateRight = false;
        }
    }

    void Update()
    {
        // 根据按钮状态计算输入值
        float vertical = (moveForward ? 1 : 0) - (moveBackward ? 1 : 0);
        float horizontal = 0f;
        if (rotationInputEnabled)
            horizontal = (rotateRight ? 1 : 0) - (rotateLeft ? 1 : 0);

        // 旋转（绕 Y 轴）—— 仅在启用旋转输入时执行
        if (rotationInputEnabled)
            transform.Rotate(0, horizontal * rotateSpeed * Time.deltaTime, 0);

        // 移动（始终有效，这样在视角控制模式下仍可移动）
        Vector3 moveDirection = transform.forward * vertical;
        controller.SimpleMove(moveDirection * moveSpeed);
    }

    // ----- 供 UI 按钮调用的公共方法（需配合 EventTrigger 使用）-----
    public void StartMoveForward() { moveForward = true; }
    public void StopMoveForward() { moveForward = false; }

    public void StartMoveBackward() { moveBackward = true; }
    public void StopMoveBackward() { moveBackward = false; }

    public void StartRotateLeft() { rotateLeft = true; }
    public void StopRotateLeft() { rotateLeft = false; }

    public void StartRotateRight() { rotateRight = true; }
    public void StopRotateRight() { rotateRight = false; }
}