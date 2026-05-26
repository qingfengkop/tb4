using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class ExitButton : MonoBehaviour
{
    [Tooltip("可选：确认面板（如果为空则直接退出）")]
    public GameObject confirmPanel;

    [Tooltip("确认面板上的 Yes 按钮（可选）")]
    public Button yesButton;

    [Tooltip("确认面板上的 No/Cancel 按钮（可选）")]
    public Button noButton;

    void Awake()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);

        if (yesButton != null)
        {
            yesButton.onClick.RemoveListener(QuitConfirmed);
            yesButton.onClick.AddListener(QuitConfirmed);
        }

        if (noButton != null)
        {
            noButton.onClick.RemoveListener(Cancel);
            noButton.onClick.AddListener(Cancel);
        }
    }

    // 绑定到 UI 按钮的 OnClick：尝试退出（如果有确认面板则弹出）
    public void Quit()
    {
        if (confirmPanel != null)
        {
            confirmPanel.SetActive(true);
        }
        else
        {
            QuitConfirmed();
        }
    }

    // 真正执行退出
    public void QuitConfirmed()
    {
#if UNITY_EDITOR
        // 在编辑器中停止播放模式（不会退出编辑器）
        EditorApplication.isPlaying = false;
#else
        // 在构建版本中退出应用
        Application.Quit();
#endif
    }

    // 取消（隐藏确认面板）
    public void Cancel()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (yesButton != null) yesButton.onClick.RemoveListener(QuitConfirmed);
        if (noButton != null) noButton.onClick.RemoveListener(Cancel);
    }
}