using System.Diagnostics;
using Tobii.Gaming;
using UnityEngine;
using UnityEngine.UI;
using static System.Net.Mime.MediaTypeNames;

public class GazeMouseController : MonoBehaviour
{
    [Header("光标设置")]
    public UnityEngine.UI.Image gazeCursor; // UI Image作为自定义光标
    public float cursorSize = 20f;

    [Header("移动设置")]
    public float smoothTime = 0.1f; // 平滑移动参数
    public float sensitivity = 1.0f; // 灵敏度

    private Vector2 _currentGazePosition;
    private Vector2 _velocity;
    private RectTransform _cursorRect;

    void Start()
    {
        // 初始化光标
        if (gazeCursor != null)
        {
            _cursorRect = gazeCursor.GetComponent<RectTransform>();
            _cursorRect.sizeDelta = new Vector2(cursorSize, cursorSize);

            // 隐藏系统光标
            Cursor.visible = false;
        }

        UnityEngine.Debug.Log("Gaze Mouse Controller 初始化");
    }

    void Update()
    {
        if (!TobiiAPI.IsConnected)
        {
            UnityEngine.Debug.LogWarning("Tobii眼动仪未连接");
            return;
        }

        UpdateGazeCursorPosition();
    }

    void UpdateGazeCursorPosition()
    {
        GazePoint gazePoint = TobiiAPI.GetGazePoint();

        if (gazePoint.IsValid && _cursorRect != null)
        {
            // 获取视线坐标
            Vector2 targetPosition = gazePoint.Screen;

            // 应用灵敏度
            targetPosition.x *= sensitivity;
            targetPosition.y *= sensitivity;

            // 平滑移动
            _currentGazePosition = Vector2.SmoothDamp(
                _currentGazePosition,
                targetPosition,
                ref _velocity,
                smoothTime
            );

            // 限制在屏幕范围内
            _currentGazePosition.x = Mathf.Clamp(_currentGazePosition.x, 0, Screen.width);
            _currentGazePosition.y = Mathf.Clamp(_currentGazePosition.y, 0, Screen.height);

            // 更新光标位置
            _cursorRect.position = _currentGazePosition;

            // 显示光标
            gazeCursor.enabled = true;
        }
        else
        {
            // 视线数据无效时隐藏光标
            if (gazeCursor != null)
                gazeCursor.enabled = false;
        }
    }

    // 获取当前视线位置（供其他脚本使用）
    public Vector2 GetCurrentGazePosition()
    {
        return _currentGazePosition;
    }

    // 检查视线是否有效
    public bool IsGazeValid()
    {
        return TobiiAPI.IsConnected && TobiiAPI.GetGazePoint().IsValid;
    }
}
