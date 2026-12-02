using UnityEngine;
using System.Collections;

public class BreathingText : MonoBehaviour
{
    public float minScale = 1f;     // 最小缩放倍数
    public float maxScale = 1.2f;   // 最大缩放倍数
    public float duration = 2f;     // 完整周期（秒）

    private Vector3 originalScale;

    void Start()
    {
        originalScale = transform.localScale;
        StartCoroutine(BreathingCoroutine());
    }

    IEnumerator BreathingCoroutine()
    {
        while (true)
        {
            // 放大阶段
            yield return StartCoroutine(ScaleOverTime(minScale, maxScale, duration / 2));
            // 缩小阶段
            yield return StartCoroutine(ScaleOverTime(maxScale, minScale, duration / 2));
        }
    }

    IEnumerator ScaleOverTime(float fromScale, float toScale, float time)
    {
        float elapsed = 0;
        while (elapsed < time)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / time;
            // 使用平滑曲线（Sine 缓动）
            float smooth = Mathf.Sin(t * Mathf.PI / 2);
            float currentScale = Mathf.Lerp(fromScale, toScale, smooth);
            transform.localScale = originalScale * currentScale;
            yield return null;
        }
        transform.localScale = originalScale * toScale;
    }
}