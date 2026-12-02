using UnityEngine;
using System.Collections;
using System;

public class RobotGraspController : MonoBehaviour
{
    public static RobotGraspController Instance;

    [Header("升降柱")]
    public Transform liftColumn;
    public float liftUpHeight = 0.5f;
    public float liftDownHeight = 0f;
    public float liftSpeed = 1f;
    private float liftInitialY;

    [Header("IK 目标点")]
    public Transform ikTarget;
    public float ikMoveSpeed = 2f;

    [Header("夹爪控制器")]
    public GripperController gripper;

    [Header("抓取吸附")]
    public Transform gripperParent;         // 必须是夹爪根部的空物体，位于夹爪中心
    public Vector3 grabOffset = Vector3.zero; // 书本相对于 gripperParent 的局部偏移（例如向上微调）

    [Header("复位设置")]
    public Transform homePosition;           // 机械臂初始姿态对应的 ikTarget 位置（创建一个空物体放到合适位置）
    public float returnHomeSpeed = 2f;       // 复位时 ikTarget 移动速度

    // 内部引用 IK 组件
    private MonoBehaviour ikComponent;
    private System.Reflection.FieldInfo targetField;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (liftColumn != null)
            liftInitialY = liftColumn.localPosition.y;
        SetupIKComponent();
        if (gripperParent != null)
            Debug.Log($"gripperParent 世界位置: {gripperParent.position}, 局部位置: {gripperParent.localPosition}");
    }

    private void SetupIKComponent() { /* 保持原样，此处省略重复代码 */ }

    public void GrabObject(GameObject targetObj, Action onComplete = null)
    {
        if (targetObj == null) { onComplete?.Invoke(); return; }
        StartCoroutine(GrabSequence(targetObj, onComplete));
    }

    public void PlaceObjectAt(Transform targetPlace, Action onComplete = null)
    {
        if (targetPlace == null || gripperParent.childCount == 0) { onComplete?.Invoke(); return; }
        StartCoroutine(PlaceSequence(targetPlace, onComplete));
    }

    /// <summary>
    /// 公共方法：手动让机械臂回到初始姿态
    /// </summary>
    public void ReturnToHomePosition(Action onComplete = null)
    {
        StartCoroutine(ReturnToHomeCoroutine(onComplete));
    }

    private IEnumerator ReturnToHomeCoroutine(Action onComplete)
    {
        yield return ReturnToHome();
        onComplete?.Invoke();
    }

    // ------------------------------ 抓取协程 ------------------------------
    private IEnumerator GrabSequence(GameObject obj, Action onComplete)
    {
        yield return MoveLift(liftUpHeight);

        Vector3 grabPoint = CalculateGrabPoint(obj);
        yield return MoveIKTarget(grabPoint);

        // 关键：先等待一个物理帧，确保碰撞检测完成
        yield return new WaitForFixedUpdate();

        // 立刻锁定物体
        Rigidbody rb = obj.GetComponent<Rigidbody>();
        Collider col = obj.GetComponent<Collider>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            Debug.Log("物体物理已锁定");
        }
        if (col != null) col.enabled = false;

        // 让 IK 稍微稳定一下（此时物体已锁，不会掉落）
        yield return new WaitForSeconds(0.05f);

        // 闭合夹爪
        yield return StartCoroutine(gripper.CloseGripper());

        // 再短暂等待，让夹爪完全到位
        yield return new WaitForSeconds(0.03f);

        // 吸附物体
        obj.transform.SetParent(gripperParent, worldPositionStays: false);
        obj.transform.localPosition = grabOffset;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;

        Debug.Log("物体已吸附");

        yield return MoveLift(liftDownHeight);
        yield return ReturnToHome();

        onComplete?.Invoke();
    }

    // ------------------------------ 放置协程 ------------------------------
    private IEnumerator PlaceSequence(Transform targetPlace, Action onComplete)
    {
        Transform heldObj = gripperParent.childCount > 0 ? gripperParent.GetChild(0) : null;
        if (heldObj == null) { onComplete?.Invoke(); yield break; }

        // 获取桌子组件
        Table table = targetPlace.GetComponent<Table>();
        if (table == null)
        {
            Debug.LogError("目标物体不是桌子，或缺少 Table 组件");
            onComplete?.Invoke();
            yield break;
        }

        yield return MoveLift(liftUpHeight);

        Vector3 placePoint = table.GetPlacePoint();
        yield return MoveIKTarget(placePoint);

        yield return null;
        yield return null;

        yield return StartCoroutine(gripper.OpenGripper());

        heldObj.SetParent(null);
        Rigidbody rb = heldObj.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;

        Collider col = heldObj.GetComponent<Collider>();
        if (col != null) col.enabled = true;

        yield return MoveLift(liftDownHeight);

        // ********** 新增：放置完成后机械臂复位 **********
        yield return ReturnToHome();

        onComplete?.Invoke();
    }

    // ------------------------------ 辅助方法 ------------------------------
    private Vector3 CalculateGrabPoint(GameObject obj)
    {
        Renderer renderer = obj.GetComponentInChildren<Renderer>();
        if (renderer != null)
        {
            Bounds bounds = renderer.bounds;
            // 返回物体中心，适合两侧抓取的夹爪
            return bounds.center;
        }
        return obj.transform.position;
    }

    private IEnumerator MoveLift(float targetHeight)
    {
        if (liftColumn == null) yield break;
        float startY = liftColumn.localPosition.y;
        float duration = Mathf.Abs(targetHeight - startY) / liftSpeed;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float y = Mathf.Lerp(startY, targetHeight, t);
            liftColumn.localPosition = new Vector3(liftColumn.localPosition.x, y, liftColumn.localPosition.z);
            elapsed += Time.deltaTime;
            yield return null;
        }
        liftColumn.localPosition = new Vector3(liftColumn.localPosition.x, targetHeight, liftColumn.localPosition.z);
        yield break;
    }

    private IEnumerator MoveIKTarget(Vector3 worldTarget)
    {
        if (ikTarget == null)
        {
            Debug.LogError("MoveIKTarget: ikTarget 为空！");
            yield break;
        }

        Debug.Log($"开始移动 IK 目标点，从 {ikTarget.position} 到 {worldTarget}，速度 {ikMoveSpeed}");

        float distance = Vector3.Distance(ikTarget.position, worldTarget);
        if (distance < 0.02f)
        {
            Debug.Log("目标点距离很近，直接设置位置。");
            ikTarget.position = worldTarget;
            yield break;
        }

        int maxFrames = 600;
        int frameCount = 0;

        while (Vector3.Distance(ikTarget.position, worldTarget) > 0.01f && frameCount < maxFrames)
        {
            ikTarget.position = Vector3.MoveTowards(ikTarget.position, worldTarget, ikMoveSpeed * Time.deltaTime);
            frameCount++;
            if (frameCount % 60 == 0)
            {
                Debug.Log($"移动进度: 距离 {Vector3.Distance(ikTarget.position, worldTarget):F3}");
            }
            yield return null;
        }

        if (frameCount >= maxFrames)
            Debug.LogWarning("MoveIKTarget 超时，强制设置目标位置");

        ikTarget.position = worldTarget;
        Debug.Log("IK 目标点移动完成");
        yield break;
    }

    private IEnumerator ReturnToHome()
    {
        if (homePosition == null)
        {
            Debug.LogWarning("ReturnToHome: homePosition 未设置，跳过复位");
            yield break;
        }
        Debug.Log("开始返回初始姿态...");
        float originalSpeed = ikMoveSpeed;
        ikMoveSpeed = returnHomeSpeed;
        yield return MoveIKTarget(homePosition.position);
        ikMoveSpeed = originalSpeed;
        Debug.Log("返回初始姿态完成");
    }
}