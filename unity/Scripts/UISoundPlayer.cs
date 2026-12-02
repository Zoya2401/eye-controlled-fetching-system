using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UISoundPlayer : MonoBehaviour
{
    public AudioClip clickSound; // 在此拖入按钮音效
    [Range(0f, 1f)]
    public float volume = 1f;

    private Button button;
    private void Awake()
    {
        button = GetComponent<Button>();
        // 为按钮的点击事件添加监听，播放音效
        button.onClick.AddListener(PlayClickSound);
    }

    private void PlayClickSound()
    {
        if (clickSound != null)
        {
            // 使用静态方法播放，无需挂载AudioSource组件
            AudioSource.PlayClipAtPoint(clickSound, Camera.main.transform.position, volume);
        }
    }

    // 可选：在脚本被销毁时移除监听，是好习惯
    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(PlayClickSound);
    }
}