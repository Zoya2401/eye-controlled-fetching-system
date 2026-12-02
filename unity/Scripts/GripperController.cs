using UnityEngine;
using System.Collections;

public class GripperController : MonoBehaviour
{
    [Header("手指关节配置")]
    public Transform[] fingerJoints;
    public float[] openAngles;
    public float[] closeAngles;
    public float gripDuration = 0.3f;

    [Header("旋转轴")]
    public Vector3 rotationAxis = Vector3.right;

    private bool isMoving = false;
    private bool objectContacted = false;
    private bool isClosing = false;

    void Start()
    {
        foreach (var finger in fingerJoints)
        {
            // 确保每个手指都有碰撞体（非Trigger）
            Collider col = finger.GetComponent<Collider>();
            if (col == null)
            {
                col = finger.gameObject.AddComponent<BoxCollider>();
            }
            col.isTrigger = false;
            // 添加检测脚本
            var detector = finger.gameObject.GetComponent<FingerCollisionDetector>();
            if (detector == null)
                detector = finger.gameObject.AddComponent<FingerCollisionDetector>();
            detector.controller = this;
        }
    }

    public IEnumerator CloseGripper()
    {
        yield return StartCoroutine(AnimateGripper(openAngles, closeAngles, true));
    }

    public IEnumerator OpenGripper()
    {
        yield return StartCoroutine(AnimateGripper(closeAngles, openAngles, false));
    }

    private IEnumerator AnimateGripper(float[] fromAngles, float[] toAngles, bool closing)
    {
        if (isMoving) yield break;
        isMoving = true;
        isClosing = closing;
        objectContacted = false;

        float elapsed = 0f;
        while (elapsed < gripDuration && (!closing || !objectContacted))
        {
            float t = elapsed / gripDuration;
            for (int i = 0; i < fingerJoints.Length; i++)
            {
                float angle = Mathf.Lerp(fromAngles[i], toAngles[i], t);
                SetJointAngle(i, angle);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // 如果是因为接触而停止，则保持当前角度；否则完成完整动画
        if (!objectContacted || !closing)
        {
            for (int i = 0; i < fingerJoints.Length; i++)
                SetJointAngle(i, toAngles[i]);
        }

        isMoving = false;
    }

    private void SetJointAngle(int index, float angleDegrees)
    {
        if (fingerJoints[index] == null) return;
        Vector3 euler = rotationAxis.normalized * angleDegrees;
        fingerJoints[index].localRotation = Quaternion.Euler(euler);
    }

    public void OnFingerContact()
    {
        if (isClosing)
            objectContacted = true;
    }
}