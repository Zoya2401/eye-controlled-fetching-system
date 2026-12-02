using UnityEngine;
using UnityEngine.UI;

public class CameraControlMode : MonoBehaviour
{
    [Header("摄像机设置")]
    public Camera playerCamera;
    public float mouseSensitivity = 2f;
    public bool invertY = false;

    [Header("UI 设置")]
    public GameObject countdownUIPrefab;
    public Canvas targetCanvas;
    public GameObject moveControlPanel;
    public GameObject modeTip;

    [Header("静止检测")]
    public float idleDelay = 1.5f;
    public float countdownDuration = 2f;

    [Header("眼动仪设置")]
    public bool enableEyeTracking = true;
    public float gazeSmoothTime = 0.05f;
    public GazeMouseController gazeController;

    [Header("视线停止优化")]
    public float movementDeadZone = 2.5f;
    public float speedThreshold = 1.2f;
    public float stopSensitivity = 0.95f;

    private RobotController robotController;
    private bool isModeActive = false;
    private bool isCountingDown = false;
    private float idleTimer = 0f;
    private float countdownTimer = 0f;

    private Vector2 lastMousePos;
    private Vector2 lastGazePos;
    private Vector2 currentGazePos;
    private Vector2 gazeVelocity;
    private float lastDeltaTime;

    private GameObject countdownUIInstance;
    private Image countdownImage;
    private GameObject countdownTextObj;

    private float xRotation = 0f;
    private float yRotation = 0f;
    private float initialXRotation;
    private float initialYRotation;

    public bool IsModeActive => isModeActive;

    void Start()
    {
        robotController = GetComponent<RobotController>();
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (targetCanvas == null)
            targetCanvas = FindObjectOfType<Canvas>();

        Vector3 localEuler = playerCamera.transform.localEulerAngles;
        xRotation = localEuler.x;
        yRotation = localEuler.y;
        initialXRotation = xRotation;
        initialYRotation = yRotation;

        if (enableEyeTracking && gazeController == null)
            gazeController = FindObjectOfType<GazeMouseController>();

        if (gazeController == null && enableEyeTracking)
        {
            Debug.LogWarning("未找到 GazeMouseController，眼动控制将不可用，将使用鼠标控制。");
            enableEyeTracking = false;
        }

        lastMousePos = Input.mousePosition;
        if (enableEyeTracking && gazeController != null)
            lastGazePos = gazeController.GetCurrentGazePosition();
        else
            lastGazePos = lastMousePos;

        currentGazePos = lastGazePos;
        lastDeltaTime = Time.unscaledDeltaTime;
    }

    void Update()
    {
        if (!isModeActive) return;

        Vector2 delta = GetControlDelta();

        float deadZonePixels = movementDeadZone;
        if (Mathf.Abs(delta.x) < deadZonePixels && Mathf.Abs(delta.y) < deadZonePixels)
        {
            idleTimer += Time.deltaTime;
            if (!isCountingDown && idleTimer >= idleDelay)
                StartCountdown();
        }
        else
        {
            yRotation += delta.x * mouseSensitivity;
            xRotation -= delta.y * mouseSensitivity * (invertY ? -1 : 1);
            xRotation = Mathf.Clamp(xRotation, -80f, 80f);
            playerCamera.transform.localRotation = Quaternion.Euler(xRotation, yRotation, 0f);

            idleTimer = 0f;
            if (isCountingDown)
                StopCountdown();
        }

        if (isCountingDown)
        {
            countdownTimer -= Time.deltaTime;
            if (countdownImage != null)
                countdownImage.fillAmount = countdownTimer / countdownDuration;

            if (countdownTimer <= 0f)
                ExitMode();
        }
    }

    Vector2 GetControlDelta()
    {
        Vector2 currentPos;
        bool useGaze = enableEyeTracking && gazeController != null && gazeController.IsGazeValid();

        if (useGaze)
        {
            Vector2 rawGazePos = gazeController.GetCurrentGazePosition();
            currentGazePos = Vector2.SmoothDamp(currentGazePos, rawGazePos, ref gazeVelocity, gazeSmoothTime);
            currentPos = currentGazePos;
        }
        else
        {
            currentPos = Input.mousePosition;
        }

        Vector2 rawDelta;
        if (useGaze)
        {
            rawDelta = currentPos - lastGazePos;
            lastGazePos = currentPos;
        }
        else
        {
            rawDelta = currentPos - lastMousePos;
            lastMousePos = currentPos;
        }

        float dt = Time.unscaledDeltaTime;
        if (dt < 0.001f) dt = 0.016f;
        Vector2 velocity = rawDelta / dt;

        if (Mathf.Abs(velocity.x) < speedThreshold)
            velocity.x = 0f;
        if (Mathf.Abs(velocity.y) < speedThreshold)
            velocity.y = 0f;

        velocity.x *= stopSensitivity;
        velocity.y *= stopSensitivity;

        Vector2 finalDelta = velocity * dt;

        if (Mathf.Abs(finalDelta.x) < movementDeadZone)
            finalDelta.x = 0f;
        if (Mathf.Abs(finalDelta.y) < movementDeadZone)
            finalDelta.y = 0f;

        return finalDelta;
    }

    void StartCountdown()
    {
        isCountingDown = true;
        countdownTimer = countdownDuration;

        if (countdownUIPrefab != null && targetCanvas != null)
        {
            // 获取当前控制位置（视线优先，鼠标回退）
            Vector2 controlPos = GetCurrentControlPosition();

            countdownUIInstance = Instantiate(countdownUIPrefab, targetCanvas.transform);
            RectTransform rect = countdownUIInstance.GetComponent<RectTransform>();
            Vector2 localPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)targetCanvas.transform,
                controlPos,
                targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : targetCanvas.worldCamera,
                out localPoint);
            rect.anchoredPosition = localPoint;

            Transform fillTransform = countdownUIInstance.transform.Find("Fill");
            if (fillTransform != null)
                countdownImage = fillTransform.GetComponent<Image>();
            else
                countdownImage = countdownUIInstance.GetComponentInChildren<Image>();

            if (countdownImage != null)
                countdownImage.raycastTarget = false;

            var rootImage = countdownUIInstance.GetComponent<Image>();
            if (rootImage != null) rootImage.raycastTarget = false;

            countdownImage.fillAmount = 1f;

            Transform textTransform = countdownUIInstance.transform.Find("Text");
            if (textTransform != null)
            {
                countdownTextObj = textTransform.gameObject;
                countdownTextObj.SetActive(true);
                var textImage = countdownTextObj.GetComponent<Image>();
                if (textImage != null) textImage.raycastTarget = false;
            }
            else
            {
                Debug.LogWarning("预制体中没有名为 'Text' 的子物体，无法显示提示文字");
            }
        }
        else
        {
            Debug.LogWarning("未设置 countdownUIPrefab 或 targetCanvas，无法显示进度条");
        }
    }

    private Vector2 GetCurrentControlPosition()
    {
        if (enableEyeTracking && gazeController != null && gazeController.IsGazeValid())
        {
            return gazeController.GetCurrentGazePosition();
        }
        else
        {
            return Input.mousePosition;
        }
    }

    void StopCountdown()
    {
        isCountingDown = false;
        if (countdownUIInstance != null)
        {
            if (countdownTextObj != null)
                countdownTextObj.SetActive(false);
            Destroy(countdownUIInstance);
            countdownUIInstance = null;
            countdownImage = null;
            countdownTextObj = null;
        }
    }

    void ExitMode()
    {
        StopCountdown();
        isModeActive = false;

        if (robotController != null)
            robotController.SetRotationInputEnabled(true);

        if (moveControlPanel != null)
            moveControlPanel.SetActive(true);
        if (modeTip != null)
            modeTip.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("已退出自由视角模式");
    }

    public void EnterMode()
    {
        if (isModeActive) return;

        isModeActive = true;
        idleTimer = 0f;
        StopCountdown();

        if (enableEyeTracking && gazeController != null && gazeController.IsGazeValid())
        {
            lastGazePos = gazeController.GetCurrentGazePosition();
            currentGazePos = lastGazePos;
        }
        else
        {
            lastMousePos = Input.mousePosition;
        }

        if (robotController != null)
            robotController.SetRotationInputEnabled(false);

        if (moveControlPanel != null)
            moveControlPanel.SetActive(false);
        if (modeTip != null)
            modeTip.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("已进入自由视角模式（眼动控制：" + (enableEyeTracking ? "启用" : "鼠标") + "）");
    }

    public void ResetAndExitMode()
    {
        xRotation = initialXRotation;
        yRotation = initialYRotation;
        playerCamera.transform.localRotation = Quaternion.Euler(xRotation, yRotation, 0f);

        if (isModeActive)
            ExitMode();
    }

    public void ManualExit()
    {
        if (isModeActive)
            ExitMode();
    }
}