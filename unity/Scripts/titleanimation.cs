using UnityEngine;
using TMPro;

public class TitleEffect : MonoBehaviour
{
    public float scaleSpeed = 0.5f;
    public float scaleAmount = 0.05f;
    public float colorSpeed = 1f;
    public Color colorA = Color.white;
    public Color colorB = Color.cyan;

    private TextMeshProUGUI tmp;
    private Vector3 originalScale;

    void Start()
    {
        tmp = GetComponent<TextMeshProUGUI>();
        originalScale = transform.localScale;
    }

    void Update()
    {
        // 缩放呼吸效果
        float scale = 1 + Mathf.Sin(Time.time * scaleSpeed) * scaleAmount;
        transform.localScale = originalScale * scale;

        // 颜色渐变效果
        float t = (Mathf.Sin(Time.time * colorSpeed) + 1) / 2;
        tmp.color = Color.Lerp(colorA, colorB, t);
    }
}