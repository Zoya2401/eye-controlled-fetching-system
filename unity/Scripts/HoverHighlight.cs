using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class HoverHighlight : MonoBehaviour
{
    [ColorUsage(true, true)]
    public Color highlightColor = Color.yellow;
    private Material originalMaterial;
    private Material highlightMaterial;
    private Renderer rend;
    private bool isHighlighted = false;

    void Start()
    {
        rend = GetComponent<Renderer>();
        originalMaterial = rend.material;
        // 创建高亮材质实例（复制原始材质）
        highlightMaterial = new Material(originalMaterial);
        highlightMaterial.EnableKeyword("_EMISSION");
        highlightMaterial.SetColor("_EmissionColor", highlightColor);
    }

    public void SetHighlight(bool highlight)
    {
        if (highlight == isHighlighted) return;
        isHighlighted = highlight;
        if (highlight)
        {
            rend.material = highlightMaterial;
        }
        else
        {
            rend.material = originalMaterial;
        }
    }

    void OnDestroy()
    {
        if (highlightMaterial != null)
            Destroy(highlightMaterial);
    }
}