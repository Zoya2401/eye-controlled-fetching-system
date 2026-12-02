using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InteractionManager : MonoBehaviour
{
    // 游戏是否处于活跃状态（开始界面已完全消失）
    public bool isGameActive = false;

    private bool isExecutingRobotAction = false;

    [Header("射线设置")]
    public float rayDistance = 5f;
    public LayerMask interactableLayer;     // 必须同时包含 Interactable 和 Outline 图层

    [Header("图层设置")]
    public string defaultLayerName = "Interactable";
    public string outlineLayerName = "Outline";

    [Header("引用")]
    public Camera playerCamera;
    public GameObject confirmPanel;
    public Button confirmButton;
    public Button cancelButton;
    public CameraControlMode cameraControlMode;

    [Header("确认时隐藏的UI")]
    public GameObject controlCanvas;

    [Header("视线交互设置")]
    public float dwellTimeToInteract = 1.5f;      // 凝视多久触发交互（秒）
    public GazeMouseController gazeController;    // 眼动仪控制器
    public GazeClickController gazeClickController; // 长按状态检测

    private Book heldBook = null;
    private GameObject pendingObject;
    private bool isAwaitingConfirm = false;

    private GameObject currentHoverObject;       // 当前高亮的物体（基于视线）
    private GameObject currentGazeObject;        // 当前凝视的物体（用于计时）
    private float gazeTimer = 0f;

    private int defaultLayer;
    private int outlineLayer;

    void Start()
    {
        Debug.Log("=== InteractionManager 启动（视线交互 + 长按冲突避免）===");

        if (playerCamera == null)
            Debug.LogError("playerCamera 未赋值！");
        if (confirmPanel == null)
            Debug.LogError("confirmPanel 未赋值！");
        else
            confirmPanel.SetActive(false);

        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirm);
        if (cancelButton != null)
            cancelButton.onClick.AddListener(OnCancel);

        defaultLayer = LayerMask.NameToLayer(defaultLayerName);
        outlineLayer = LayerMask.NameToLayer(outlineLayerName);
        if (defaultLayer == -1) Debug.LogError($"图层 {defaultLayerName} 不存在！");
        if (outlineLayer == -1) Debug.LogError($"图层 {outlineLayerName} 不存在！");

        // 自动查找眼动仪控制器
        if (gazeController == null)
            gazeController = FindObjectOfType<GazeMouseController>();
        if (gazeController == null)
            Debug.LogWarning("未找到 GazeMouseController，视线交互将不可用（将使用鼠标回退）");

        // 自动查找长按控制器
        if (gazeClickController == null)
            gazeClickController = FindObjectOfType<GazeClickController>();
        if (gazeClickController == null)
            Debug.LogWarning("未找到 GazeClickController，无法检测长按状态");

        // 检查图层配置
        if (!((interactableLayer.value & (1 << defaultLayer)) != 0))
            Debug.LogWarning("interactableLayer 未包含默认图层！");
        if (!((interactableLayer.value & (1 << outlineLayer)) != 0))
            Debug.LogWarning("interactableLayer 未包含 Outline 图层！");

        if (cameraControlMode == null)
            cameraControlMode = FindObjectOfType<CameraControlMode>();
    }

    void Update()
    {
        // 游戏未激活（开始界面未完全消失）时，不进行任何交互
        if (!isGameActive)
            return;

        // 1. 获取当前控制坐标（视线优先，鼠标回退）
        Vector2 controlPosition = GetControlPosition();

        // 2. 更新高亮（基于视线位置，但长按时禁止高亮）
        UpdateHover(controlPosition);

        // 3. 处理凝视交互（需满足：未等待确认、未执行机械臂动作、不在自由视角模式、且不在长按状态）
        if (!isAwaitingConfirm && !isExecutingRobotAction &&
            (cameraControlMode == null || !cameraControlMode.IsModeActive))
        {
            // 长按激活时完全禁止视线交互
            bool isLongPressing = gazeClickController != null && gazeClickController.IsLongPressing();
            if (!isLongPressing)
            {
                HandleGazeInteraction(controlPosition);
            }
            else
            {
                // 长按时重置凝视计时，避免退出长按后残留计时
                ResetGazeTimer();
            }
        }
    }

    /// <summary>
    /// 获取当前交互坐标：优先眼动仪视线，否则鼠标位置
    /// </summary>
    private Vector2 GetControlPosition()
    {
        if (gazeController != null && gazeController.IsGazeValid())
            return gazeController.GetCurrentGazePosition();
        else
            return Input.mousePosition;
    }

    /// <summary>
    /// 基于屏幕坐标进行射线检测，并更新高亮物体（长按时不清除已有点击颜色，但禁止新的高亮）
    /// </summary>
    private void UpdateHover(Vector2 screenPos)
    {
        if (isAwaitingConfirm)
        {
            ClearHover();
            return;
        }
        // 自由视角模式或长按激活时，不显示高亮
        if ((cameraControlMode != null && cameraControlMode.IsModeActive) ||
            (gazeClickController != null && gazeClickController.IsLongPressing()))
        {
            ClearHover();
            return;
        }

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            ClearHover();
            return;
        }

        if (playerCamera == null) return;

        Ray ray = playerCamera.ScreenPointToRay(screenPos);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, rayDistance, interactableLayer))
        {
            GameObject hitObject = hit.collider.gameObject;
            if (hitObject.CompareTag("Book") || hitObject.CompareTag("Table"))
            {
                if (currentHoverObject != hitObject)
                {
                    ClearHover();
                    hitObject.layer = outlineLayer;
                    currentHoverObject = hitObject;
                }
            }
            else
            {
                ClearHover();
            }
        }
        else
        {
            ClearHover();
        }
    }

    private void ClearHover()
    {
        if (currentHoverObject != null)
        {
            currentHoverObject.layer = defaultLayer;
            currentHoverObject = null;
        }
    }

    private void ResetGazeTimer()
    {
        currentGazeObject = null;
        gazeTimer = 0f;
    }

    /// <summary>
    /// 凝视计时逻辑：视线停留在可交互物体上超过 dwellTimeToInteract 则触发交互
    /// </summary>
    private void HandleGazeInteraction(Vector2 screenPos)
    {
        if (playerCamera == null) return;

        // 射线检测当前凝视的物体
        Ray ray = playerCamera.ScreenPointToRay(screenPos);
        RaycastHit hit;
        GameObject gazedObject = null;
        if (Physics.Raycast(ray, out hit, rayDistance, interactableLayer))
            gazedObject = hit.collider.gameObject;

        // 检查物体是否可交互（Book 或 Table）
        bool isValidTarget = (gazedObject != null) &&
                             (gazedObject.CompareTag("Book") || gazedObject.CompareTag("Table"));

        if (isValidTarget)
        {
            // 如果凝视对象发生变化，重置计时器
            if (gazedObject != currentGazeObject)
            {
                currentGazeObject = gazedObject;
                gazeTimer = 0f;
            }
            else
            {
                gazeTimer += Time.deltaTime;
                if (gazeTimer >= dwellTimeToInteract)
                {
                    // 触发交互，并根据当前状态显示确认面板
                    TryStartInteraction(currentGazeObject);
                    gazeTimer = 0f;          // 重置，避免重复触发
                }
            }
        }
        else
        {
            // 没有凝视有效物体，重置状态
            currentGazeObject = null;
            gazeTimer = 0f;
        }
    }

    /// <summary>
    /// 尝试开始交互：拿起书或放置书
    /// </summary>
    private void TryStartInteraction(GameObject target)
    {
        if (target == null) return;
        if (isAwaitingConfirm || isExecutingRobotAction) return;

        if (heldBook == null && target.CompareTag("Book"))
        {
            Book book = target.GetComponent<Book>();
            if (book != null && !book.isHeld)
            {
                pendingObject = target;
                ShowConfirmPanel("确认要拿起这本书吗？");
            }
        }
        else if (heldBook != null && target.CompareTag("Table"))
        {
            Table table = target.GetComponent<Table>();
            if (table != null)
            {
                pendingObject = target;
                ShowConfirmPanel("确认要将书放在这里吗？");
            }
        }
    }

    private void ShowConfirmPanel(string message)
    {
        confirmPanel.SetActive(true);
        isAwaitingConfirm = true;
        if (controlCanvas != null)
            controlCanvas.SetActive(false);
        Debug.Log($"显示确认面板：{message}");
    }

    private void OnConfirm()
    {
        if (!isAwaitingConfirm) return;
        if (pendingObject == null)
        {
            CloseConfirmPanel();
            return;
        }

        GameObject cachedPending = pendingObject;

        if (heldBook == null && cachedPending.CompareTag("Book"))
        {
            Book book = cachedPending.GetComponent<Book>();
            if (book != null && !book.isHeld)
            {
                isExecutingRobotAction = true;
                Book cachedBook = book;
                RobotGraspController.Instance.GrabObject(cachedPending, () =>
                {
                    if (cachedBook != null)
                    {
                        cachedBook.PickupByRobot();
                        heldBook = cachedBook;
                        Debug.Log($"机械臂抓取完成：{cachedPending.name}");
                    }
                    isExecutingRobotAction = false;
                    CloseConfirmPanel();
                });
                return;
            }
        }
        else if (heldBook != null && cachedPending.CompareTag("Table"))
        {
            Table table = cachedPending.GetComponent<Table>();
            if (table != null)
            {
                isExecutingRobotAction = true;
                Book cachedHeldBook = heldBook;
                RobotGraspController.Instance.PlaceObjectAt(cachedPending.transform, () =>
                {
                    if (table != null && cachedHeldBook != null)
                    {
                        table.PlaceBookByRobot(cachedHeldBook);
                        heldBook = null;
                        Debug.Log($"机械臂放置完成到：{cachedPending.name}");
                    }
                    isExecutingRobotAction = false;
                    CloseConfirmPanel();
                });
                return;
            }
        }

        CloseConfirmPanel();
    }

    private void OnCancel()
    {
        Debug.Log("取消操作");
        CloseConfirmPanel();
    }

    private void CloseConfirmPanel()
    {
        if (isExecutingRobotAction) return;
        confirmPanel.SetActive(false);
        isAwaitingConfirm = false;
        pendingObject = null;
        if (controlCanvas != null)
            controlCanvas.SetActive(true);
    }

    void OnDestroy()
    {
        if (confirmButton != null)
            confirmButton.onClick.RemoveListener(OnConfirm);
        if (cancelButton != null)
            cancelButton.onClick.RemoveListener(OnCancel);
    }
}