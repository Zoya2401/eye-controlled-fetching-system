using UnityEngine;
using System.Collections;

public class StartMenuManager : MonoBehaviour
{
    public CanvasGroup startCanvasGroup;
    public CanvasGroup controlCanvasGroup;
    public float fadeDuration = 0.5f;
    public CanvasGroup cameracontrolCanvasGroup;
    public GameObject settingsPanel;

    private CameraViewToggle cameraViewToggle;
    private InteractionManager interactionManager;

    void Start()
    {
        cameraViewToggle = FindObjectOfType<CameraViewToggle>();
        if (cameraViewToggle == null)
            Debug.LogWarning("未找到 CameraViewToggle 组件！");

        interactionManager = FindObjectOfType<InteractionManager>();
        if (interactionManager == null)
            Debug.LogWarning("未找到 InteractionManager 组件！");

        startCanvasGroup.alpha = 1f;
        startCanvasGroup.interactable = true;
        startCanvasGroup.blocksRaycasts = true;

        controlCanvasGroup.alpha = 0f;
        controlCanvasGroup.interactable = false;
        controlCanvasGroup.blocksRaycasts = false;

        cameracontrolCanvasGroup.alpha = 0f;
        cameracontrolCanvasGroup.interactable = false;
        cameracontrolCanvasGroup.blocksRaycasts = false;

        // 开始界面未消失前，禁止所有游戏交互
        if (interactionManager != null)
            interactionManager.isGameActive = false;
        // 注意：CameraViewToggle.isGameStarted 默认为 false，无需额外设置
    }

    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
        if (cameraViewToggle != null)
            cameraViewToggle.isSettingsOpen = true;
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        if (cameraViewToggle != null)
            cameraViewToggle.isSettingsOpen = false;
    }

    public void OnStartButtonClick()
    {
        StartCoroutine(FadeTransition());
    }

    IEnumerator FadeTransition()
    {
        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            float t = elapsedTime / fadeDuration;
            startCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        startCanvasGroup.alpha = 0f;
        startCanvasGroup.interactable = false;
        startCanvasGroup.blocksRaycasts = false;

        controlCanvasGroup.alpha = 0f;
        controlCanvasGroup.interactable = true;
        controlCanvasGroup.blocksRaycasts = true;

        cameracontrolCanvasGroup.alpha = 0f;
        cameracontrolCanvasGroup.interactable = true;
        cameracontrolCanvasGroup.blocksRaycasts = true;

        elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            float t = elapsedTime / fadeDuration;
            controlCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
            cameracontrolCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        controlCanvasGroup.alpha = 1f;
        cameracontrolCanvasGroup.alpha = 1f;

        if (interactionManager != null)
            interactionManager.isGameActive = true;
        if (cameraViewToggle != null)
            cameraViewToggle.StartGame();
    }
}