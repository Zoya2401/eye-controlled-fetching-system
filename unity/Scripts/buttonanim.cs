using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;  // 可选，使用 DOTween 简化动画

public class HoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image iconImage;       // 图标 Image
    public Image glowImage;       // 光晕 Image
    public float scaleFactor = 1.2f;    // 放大倍数
    public float fadeDuration = 0.3f;   // 淡入淡出时长
    public float scaleDuration = 0.3f;  // 缩放动画时长

    private Vector3 originalScale;
    private float originalAlpha;

    void Start()
    {
        originalScale = iconImage.transform.localScale;
        originalAlpha = glowImage.color.a;
        glowImage.color = new Color(glowImage.color.r, glowImage.color.g, glowImage.color.b, 0);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // 图标缩放动画
        iconImage.transform.DOScale(originalScale * scaleFactor, scaleDuration);
        // 光晕淡入
        glowImage.DOFade(originalAlpha, fadeDuration);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // 图标恢复原始大小
        iconImage.transform.DOScale(originalScale, scaleDuration);
        // 光晕淡出
        glowImage.DOFade(0, fadeDuration);
    }
}
