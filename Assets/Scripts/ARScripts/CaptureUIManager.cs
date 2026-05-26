using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CaptureUIManager : MonoBehaviour
{
    public static CaptureUIManager Instance { get; private set; }

    [Header("UI (assign in Inspector)")]
    public GameObject panel;         // 捕捉成功的 Panel（初始设置为 inactive）
    public TMP_Text titleText;       // TextMeshPro - 标题
    public TMP_Text detailText;      // TextMeshPro - 详情
    public Button closeButton;       // 关闭按钮（Unity UI）
    public float autoCloseSeconds = 3f;

    private Coroutine autoCloseCoroutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (panel != null) panel.SetActive(false);

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Hide);
        }
    }

    /// <summary>
    /// 显示捕捉成功的 UI
    /// </summary>
    /// <param name="name">被捕捉对象的名称</param>
    /// <param name="data">捕捉时的附加数据</param>
    public void ShowCaptureSuccess(string name, CaptureData data)
    {
        if (panel == null) return;

        panel.SetActive(true);


        if (detailText != null)
        {
            // 显示简要信息，可根据需要调整格式
            detailText.text = $"{name}\nPosition: {FormatVector3(data.position)}\nTime: {System.DateTime.Now}";
        }

        if (autoCloseCoroutine != null) StopCoroutine(autoCloseCoroutine);
        autoCloseCoroutine = StartCoroutine(AutoClose());
    }

    private string FormatVector3(Vector3 v)
    {
        return $"({v.x:F2}, {v.y:F2}, {v.z:F2})";
    }

    private IEnumerator AutoClose()
    {
        yield return new WaitForSeconds(autoCloseSeconds);
        Hide();
    }

    public void Hide()
    {
        if (panel == null) return;

        if (autoCloseCoroutine != null)
        {
            StopCoroutine(autoCloseCoroutine);
            autoCloseCoroutine = null;
        }

        panel.SetActive(false);
    }
}