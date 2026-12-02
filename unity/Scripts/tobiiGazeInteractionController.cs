using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GazeClickController : MonoBehaviour
{
    [Header("点击设置")]
    public float dwellTimeForClick = 2.0f;
    public KeyCode manualClickKey = KeyCode.Space;

    [Header("长按按钮设置")]
    public GameObject[] longPressButtons = new GameObject[4];
    public float dwellTimeBeforeLongPress = 0.5f;   // 凝视多久后开始长按（秒）
    public Color longPressColor = Color.green;
    [Tooltip("预长按阶段按钮的缩放倍数（例如1.05表示放大5%）")]
    public float preLongPressScale = 1.05f;

    [Header("视觉反馈")]
    public Image progressIndicator;
    public Color normalColor = Color.white;
    public Color hoverColor = Color.yellow;
    public Color clickColor = Color.red;

    private GameObject _currentGazedObject;
    private float _gazeTimer;
    private Vector2 _lastGazePosition;
    private bool _isGazingAtObject = false;

    // 长按相关状态
    private bool _isLongPressing = false;
    private GameObject _currentLongPressTarget;
    private bool _isPreLongPressing = false;
    private float _preLongPressTimer = 0f;

    // 存储原始缩放
    private Dictionary<GameObject, Vector3> _originalScales = new Dictionary<GameObject, Vector3>();

    private GazeMouseController _gazeController;
    private Dictionary<GameObject, Color> _originalColors = new Dictionary<GameObject, Color>();

    void Start()
    {
        _gazeController = FindObjectOfType<GazeMouseController>();
        if (_gazeController == null)
            Debug.LogError("未找到GazeMouseController脚本！");

        if (progressIndicator != null)
        {
            progressIndicator.fillAmount = 0f;
            progressIndicator.color = normalColor;
        }
    }

    void Update()
    {
        if (_gazeController == null || !_gazeController.IsGazeValid())
        {
            ResetGazeState();
            return;
        }

        Vector2 currentGazePosition = _gazeController.GetCurrentGazePosition();
        DetectGazedObject(currentGazePosition);

        HandlePreLongPress();
        HandleGazeClick();

        if (Input.GetKeyDown(manualClickKey))
            TriggerClick();

        _lastGazePosition = currentGazePosition;
    }

    void DetectGazedObject(Vector2 gazePosition)
    {
        if (EventSystem.current == null) return;

        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = gazePosition;
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        GameObject newGazedObject = null;
        foreach (RaycastResult result in results)
        {
            if (result.gameObject.GetComponent<Button>() != null ||
                result.gameObject.GetComponent<IPointerClickHandler>() != null)
            {
                newGazedObject = result.gameObject;
                break;
            }
        }

        if (newGazedObject != _currentGazedObject)
        {
            // 离开旧对象
            if (_currentGazedObject != null)
            {
                if (IsLongPressButton(_currentGazedObject))
                {
                    if (_isLongPressing)
                        EndLongPress(_currentGazedObject);
                    else if (_isPreLongPressing)
                        CancelPreLongPress();
                }
                OnGazeExit(_currentGazedObject);
            }

            _currentGazedObject = newGazedObject;
            _gazeTimer = 0f;

            // 进入新对象
            if (_currentGazedObject != null)
            {
                OnGazeEnter(_currentGazedObject);
                if (IsLongPressButton(_currentGazedObject))
                {
                    StartPreLongPress(_currentGazedObject);
                }
            }
        }

        _isGazingAtObject = (_currentGazedObject != null);
    }

    private void StartPreLongPress(GameObject target)
    {
        if (_isPreLongPressing || _isLongPressing) return;
        _isPreLongPressing = true;
        _preLongPressTimer = 0f;

        // 记录原始缩放并放大
        RectTransform rt = target.GetComponent<RectTransform>();
        if (rt != null)
        {
            if (!_originalScales.ContainsKey(target))
                _originalScales[target] = rt.localScale;
            rt.localScale = _originalScales[target] * preLongPressScale;
        }
        Debug.Log($"预长按开始: {target.name}");
    }

    private void CancelPreLongPress()
    {
        if (!_isPreLongPressing) return;
        // 恢复缩放
        if (_currentGazedObject != null)
        {
            RectTransform rt = _currentGazedObject.GetComponent<RectTransform>();
            if (rt != null && _originalScales.TryGetValue(_currentGazedObject, out Vector3 originalScale))
                rt.localScale = originalScale;
        }
        _isPreLongPressing = false;
        _preLongPressTimer = 0f;
        Debug.Log("预长按取消");
    }

    private void HandlePreLongPress()
    {
        if (!_isPreLongPressing) return;

        _preLongPressTimer += Time.deltaTime;
        if (_preLongPressTimer >= dwellTimeBeforeLongPress)
        {
            CancelPreLongPress(); // 清除预长按状态，但不恢复缩放（因为马上要进入长按，长按会自行处理缩放）
            StartLongPress(_currentGazedObject);
        }
    }

    private bool IsLongPressButton(GameObject obj)
    {
        if (obj == null || longPressButtons == null) return false;
        foreach (GameObject btn in longPressButtons)
            if (btn == obj) return true;
        return false;
    }

    private void StartLongPress(GameObject target)
    {
        if (_isLongPressing) return;
        Debug.Log($"开始长按: {target.name}");

        _isLongPressing = true;
        _currentLongPressTarget = target;

        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = _gazeController.GetCurrentGazePosition();
        ExecuteEvents.Execute(target, pointerData, ExecuteEvents.pointerDownHandler);

        Button btn = target.GetComponent<Button>();
        if (btn != null && btn.targetGraphic != null)
        {
            btn.targetGraphic.color = longPressColor;
        }

        // 长按时保持放大效果（可选：也可以恢复原始大小，这里为了视觉连贯，保持放大）
        // 如果需要长按时恢复原始大小，可以取消注释以下代码：
        // RectTransform rt = target.GetComponent<RectTransform>();
        // if (rt != null && _originalScales.TryGetValue(target, out Vector3 originalScale))
        //     rt.localScale = originalScale;
    }

    private void EndLongPress(GameObject target)
    {
        if (!_isLongPressing || target != _currentLongPressTarget) return;
        Debug.Log($"结束长按: {target.name}");

        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = _gazeController.GetCurrentGazePosition();
        ExecuteEvents.Execute(target, pointerData, ExecuteEvents.pointerUpHandler);

        Button btn = target.GetComponent<Button>();
        if (btn != null && btn.targetGraphic != null)
        {
            if (_originalColors.TryGetValue(target, out Color original))
                btn.targetGraphic.color = original;
            else
                Debug.LogWarning($"未找到长按按钮 {target.name} 的原始颜色，无法恢复");
        }

        // 恢复缩放
        RectTransform rt = target.GetComponent<RectTransform>();
        if (rt != null && _originalScales.TryGetValue(target, out Vector3 originalScale))
            rt.localScale = originalScale;

        _isLongPressing = false;
        _currentLongPressTarget = null;
    }

    void HandleGazeClick()
    {
        if (_isGazingAtObject && IsLongPressButton(_currentGazedObject))
            return;

        if (_isGazingAtObject)
        {
            _gazeTimer += Time.deltaTime;
            UpdateProgressIndicator();

            if (_gazeTimer >= dwellTimeForClick)
            {
                TriggerClick();
                _gazeTimer = 0f;
            }
        }
        else
        {
            ResetGazeState();
        }
    }

    void UpdateProgressIndicator()
    {
        if (progressIndicator != null && _isGazingAtObject && !IsLongPressButton(_currentGazedObject))
        {
            float progress = _gazeTimer / dwellTimeForClick;
            progressIndicator.fillAmount = progress;

            if (progress < 0.5f)
                progressIndicator.color = hoverColor;
            else if (progress < 1f)
                progressIndicator.color = Color.Lerp(hoverColor, clickColor, (progress - 0.5f) * 2f);
            else
                progressIndicator.color = clickColor;
        }
    }

    void ResetGazeState()
    {
        if (_isLongPressing && _currentLongPressTarget != null)
            EndLongPress(_currentLongPressTarget);
        if (_isPreLongPressing)
            CancelPreLongPress();

        if (_currentGazedObject != null)
            OnGazeExit(_currentGazedObject);

        _currentGazedObject = null;
        _isGazingAtObject = false;
        _gazeTimer = 0f;

        if (progressIndicator != null)
        {
            progressIndicator.fillAmount = 0f;
            progressIndicator.color = normalColor;
        }
    }

    void OnGazeEnter(GameObject target)
    {
        if (target == null) return;
        Debug.Log($"视线进入: {target.name}");

        Button button = target.GetComponent<Button>();
        if (button != null)
        {
            if (!_originalColors.ContainsKey(target))
            {
                _originalColors[target] = button.image.color;
                Debug.Log($"记录按钮 {target.name} 原始颜色: {button.image.color}");
            }

            if (!IsLongPressButton(target))
                button.image.color = hoverColor;
        }
    }

    void OnGazeExit(GameObject target)
    {
        if (target == null) return;
        Debug.Log($"视线离开: {target.name}");

        Button button = target.GetComponent<Button>();
        if (button != null && !IsLongPressButton(target))
        {
            if (_originalColors.TryGetValue(target, out Color original))
                button.image.color = original;
            else
                Debug.LogWarning($"未找到按钮 {target.name} 的原始颜色，保持当前颜色");
        }
    }

    void TriggerClick()
    {
        if (_currentGazedObject != null && EventSystem.current != null)
        {
            if (IsLongPressButton(_currentGazedObject)) return;
            Debug.Log($"触发点击: {_currentGazedObject.name}");
            ExecuteEvents.Execute(_currentGazedObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            StartCoroutine(ClickFeedback());
        }
    }

    IEnumerator ClickFeedback()
    {
        if (progressIndicator != null)
        {
            Color originalColor = progressIndicator.color;
            progressIndicator.color = clickColor;
            yield return new WaitForSeconds(0.2f);
            progressIndicator.color = originalColor;
            progressIndicator.fillAmount = 0f;
        }
    }

    public bool IsGazingAtObject() => _isGazingAtObject;
    public GameObject GetCurrentGazedObject() => _currentGazedObject;
    public float GetGazeProgress() => IsLongPressButton(_currentGazedObject) ? 0f : _gazeTimer / dwellTimeForClick;
    public bool IsLongPressing() => _isLongPressing;
}