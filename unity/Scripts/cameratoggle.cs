using UnityEngine;
using UnityEngine.UI;

public class CameraViewToggle : MonoBehaviour
{
    [Header("相机引用")]
    public Camera firstPersonCamera;
    public Camera thirdPersonCamera;

    [Header("边框设置")]
    public Color borderColor = Color.white;
    public float borderWidth = 5f;

    [Header("视线交互设置")]
    public float gazeDurationToToggle = 1.0f;        // 凝视多久后切换视角（秒）
    public GazeMouseController gazeController;       // 眼动仪控制器（自动查找）
    public GazeClickController gazeClickController;  // 长按状态检测（自动查找）
    public InteractionManager interactionManager;    // 可选，用于检查确认面板等状态

    private Rect fullRect = new Rect(0, 0, 1, 1);
    private Rect smallRect;
    private bool isThirdFull = false;
    private bool isGameStarted = false;
    public bool isSettingsOpen = false;   // 设置面板是否打开

    private Canvas borderCanvas;
    private Image[] borderBars;

    // 凝视计时相关
    private float gazeTimer = 0f;
    private bool wasGazingOnWindow = false;

    void Start()
    {
        smallRect = thirdPersonCamera.rect;

        firstPersonCamera.depth = 0;
        thirdPersonCamera.depth = 1;

        CreateBorderCanvas();
        CreateBorderBars();
        SetBarsActive(false);

        // 自动查找必要的控制器
        if (gazeController == null)
            gazeController = FindObjectOfType<GazeMouseController>();
        if (gazeClickController == null)
            gazeClickController = FindObjectOfType<GazeClickController>();
        if (interactionManager == null)
            interactionManager = FindObjectOfType<InteractionManager>();
    }

    void CreateBorderCanvas()
    {
        borderCanvas = FindObjectOfType<Canvas>();
        if (borderCanvas == null || borderCanvas.gameObject.name != "PersistentBorderCanvas")
        {
            GameObject canvasObj = new GameObject("PersistentBorderCanvas");
            borderCanvas = canvasObj.AddComponent<Canvas>();
            borderCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            DontDestroyOnLoad(canvasObj);
        }
    }

    void CreateBorderBars()
    {
        borderBars = new Image[4];
        string[] names = { "TopBorder", "BottomBorder", "LeftBorder", "RightBorder" };
        for (int i = 0; i < 4; i++)
        {
            GameObject bar = new GameObject(names[i]);
            bar.transform.SetParent(borderCanvas.transform, false);
            Image img = bar.AddComponent<Image>();
            img.color = borderColor;
            img.raycastTarget = false;
            borderBars[i] = img;
        }
    }

    void SetBarsActive(bool active)
    {
        foreach (var bar in borderBars)
            if (bar != null) bar.enabled = active;
    }

    void Update()
    {
        if (!isGameStarted) return;

        UpdateBorder();

        // 鼠标点击（保留作为备用）
        if (Input.GetMouseButtonDown(0) && !isSettingsOpen)
        {
            Camera miniWindowCam = isThirdFull ? firstPersonCamera : thirdPersonCamera;
            if (IsPointerOverCameraRect(miniWindowCam))
            {
                ToggleView();
            }
        }

        // 视线凝视交互
        bool canUseGaze = CanUseGazeInteraction();
        if (canUseGaze)
        {
            HandleGazeToggle();
        }
        else
        {
            ResetGazeTimer();
        }
    }

    private bool CanUseGazeInteraction()
    {
        if (gazeController == null || !gazeController.IsGazeValid())
            return false;
        if (isSettingsOpen)
            return false;
        if (gazeClickController != null && gazeClickController.IsLongPressing())
            return false;
        // 如果 InteractionManager 正在等待确认或执行动作，不允许切换（可选）
        if (interactionManager != null && !interactionManager.isGameActive)
            return false;
        return true;
    }

    private void HandleGazeToggle()
    {
        Vector2 gazePos = gazeController.GetCurrentGazePosition();
        Camera miniWindowCam = isThirdFull ? firstPersonCamera : thirdPersonCamera;
        bool isGazingOnWindow = IsPointerOverCameraRect(miniWindowCam, gazePos);

        if (isGazingOnWindow)
        {
            if (!wasGazingOnWindow)
            {
                gazeTimer = 0f;
                wasGazingOnWindow = true;
            }
            else
            {
                gazeTimer += Time.deltaTime;
                if (gazeTimer >= gazeDurationToToggle)
                {
                    ToggleView();
                    ResetGazeTimer();
                }
            }
        }
        else
        {
            if (wasGazingOnWindow)
                ResetGazeTimer();
        }
    }

    private void ResetGazeTimer()
    {
        gazeTimer = 0f;
        wasGazingOnWindow = false;
    }

    private bool IsPointerOverCameraRect(Camera cam, Vector2 screenPos)
    {
        Rect pixelRect = cam.pixelRect;
        return pixelRect.Contains(screenPos);
    }

    private bool IsPointerOverCameraRect(Camera cam)
    {
        return IsPointerOverCameraRect(cam, Input.mousePosition);
    }

    private void ToggleView()
    {
        if (!isGameStarted) return;

        isThirdFull = !isThirdFull;

        if (isThirdFull)
        {
            thirdPersonCamera.rect = fullRect;
            firstPersonCamera.rect = smallRect;
            thirdPersonCamera.depth = 0;
            firstPersonCamera.depth = 1;
        }
        else
        {
            thirdPersonCamera.rect = smallRect;
            firstPersonCamera.rect = fullRect;
            thirdPersonCamera.depth = 1;
            firstPersonCamera.depth = 0;
        }

        UpdateBorder();
    }

    void UpdateBorder()
    {
        if (!isGameStarted) return;
        if (borderCanvas == null) CreateBorderCanvas();
        if (borderBars == null || borderBars[0] == null) CreateBorderBars();

        Camera miniCamera = isThirdFull ? firstPersonCamera : thirdPersonCamera;
        if (!miniCamera.gameObject.activeInHierarchy)
        {
            SetBarsActive(false);
            return;
        }

        SetBarsActive(true);

        Color targetColor = isSettingsOpen ? new Color(0.5f, 0.5f, 0.5f, 0.8f) : borderColor;
        foreach (var bar in borderBars)
            if (bar != null) bar.color = targetColor;

        Rect rect = miniCamera.pixelRect;
        float x = rect.xMin;
        float y = rect.yMin;
        float w = rect.width;
        float h = rect.height;

        SetBarRect(borderBars[0], x, y + h - borderWidth, w, borderWidth);
        SetBarRect(borderBars[1], x, y, w, borderWidth);
        SetBarRect(borderBars[2], x, y, borderWidth, h);
        SetBarRect(borderBars[3], x + w - borderWidth, y, borderWidth, h);
    }

    void SetBarRect(Image bar, float x, float y, float width, float height)
    {
        RectTransform rt = bar.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
    }

    public void StartGame()
    {
        isGameStarted = true;
        SetBarsActive(true);
        UpdateBorder();
    }
}