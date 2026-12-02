using UnityEngine;

public class FingerCollisionDetector : MonoBehaviour
{
    public GripperController controller;

    private void OnCollisionEnter(Collision collision)
    {
        // 可以替换为你的可抓取物体标签
        if (collision.gameObject.CompareTag("Book"))
        {
            if (controller != null)
                controller.OnFingerContact();
        }
    }
}