using UnityEngine;

[RequireComponent(typeof(Camera))]
public class OutlineEffect : MonoBehaviour
{
    public Camera outlineCamera;           // 描边专用相机
    public Material expandMaterial;        // 膨胀材质（ExpandMat）
    public Material compositeMaterial;     // 合成材质（CompositeMat）
    public Color outlineColor = Color.yellow;

    private Camera mainCamera;

    void Start()
    {
        mainCamera = GetComponent<Camera>();

        // 如果没有指定 outlineCamera，则动态创建
        if (outlineCamera == null)
        {
            GameObject camObj = new GameObject("OutlineCamera");
            outlineCamera = camObj.AddComponent<Camera>();
            outlineCamera.enabled = false;
        }

        // 强制同步主相机的所有参数
        SyncOutlineCamera();

        // 确保 outlineCamera 不会干扰场景（如音频、UI 等）
        outlineCamera.gameObject.hideFlags = HideFlags.HideAndDontSave;
    }

    void LateUpdate()
    {
        // 如果主相机可能移动（如第一人称），每帧同步变换
        SyncOutlineCamera();
    }

    void SyncOutlineCamera()
    {
        if (mainCamera == null || outlineCamera == null) return;

        // 复制相机参数
        outlineCamera.CopyFrom(mainCamera);
        outlineCamera.clearFlags = CameraClearFlags.SolidColor;
        outlineCamera.backgroundColor = Color.black;

        // 设置只渲染 Outline 图层
        int outlineLayer = LayerMask.NameToLayer("Outline");
        if (outlineLayer != -1)
            outlineCamera.cullingMask = 1 << outlineLayer;
        else
            Debug.LogError("场景中未找到 'Outline' 图层！");

        // 重要：强制同步 GameObject 变换（位置/旋转）
        outlineCamera.transform.position = mainCamera.transform.position;
        outlineCamera.transform.rotation = mainCamera.transform.rotation;

        // 如果主相机使用非标准投影（如物理相机），也需要复制投影矩阵
        outlineCamera.projectionMatrix = mainCamera.projectionMatrix;

        // 可选：关闭不必要的组件
        var audioListener = outlineCamera.GetComponent<AudioListener>();
        if (audioListener != null) Destroy(audioListener);
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (outlineCamera == null || expandMaterial == null || compositeMaterial == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        // 每帧渲染前再次同步，确保变换最新
        SyncOutlineCamera();

        int width = source.width;
        int height = source.height;

        RenderTexture outlineRT = RenderTexture.GetTemporary(width, height, 24);
        RenderTexture tempRT = RenderTexture.GetTemporary(width, height, 0);

        // 1. 渲染 Outline 物体到 outlineRT
        outlineCamera.targetTexture = outlineRT;
        outlineCamera.Render();
        outlineCamera.targetTexture = null;

        // 2. 膨胀处理（生成轮廓遮罩）
        Graphics.Blit(outlineRT, tempRT, expandMaterial);

        // 3. 合成：将原图与轮廓遮罩混合
        compositeMaterial.SetTexture("_OutlineTex", tempRT);
        compositeMaterial.SetColor("_OutlineColor", outlineColor);
        Graphics.Blit(source, destination, compositeMaterial);

        RenderTexture.ReleaseTemporary(outlineRT);
        RenderTexture.ReleaseTemporary(tempRT);
    }
}