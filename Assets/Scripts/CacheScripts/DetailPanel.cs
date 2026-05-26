using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DetailPanel : MonoBehaviour
{
    public static DetailPanel Instance { get; private set; }

    [Header("Root / Basic UI")]
    public GameObject root; // 指向详情面板根（用于 SetActive）
    public Image icon;
    public TMP_Text nameText; // TextMeshPro
    public TMP_Text infoText; // TextMeshPro
    public Button closeButton;

    [Header("Release (放生) UI")]
    public Button releaseButton;           // 主面的放生按钮
    public GameObject confirmDialog;       // 二次确认面板 (可选)
    public TMP_Text confirmMessageText;    // 确认面板上的提示文本 (可选)
    public Button confirmYesButton;        // 确认放生
    public Button confirmNoButton;         // 取消放生

    private CaptureData currentData;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (root != null) root.SetActive(false);

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(Close);
        }

        if (releaseButton != null)
        {
            releaseButton.onClick.RemoveListener(OnReleasePressed);
            releaseButton.onClick.AddListener(OnReleasePressed);
        }

        if (confirmYesButton != null)
        {
            confirmYesButton.onClick.RemoveListener(OnConfirmYes);
            confirmYesButton.onClick.AddListener(OnConfirmYes);
        }

        if (confirmNoButton != null)
        {
            confirmNoButton.onClick.RemoveListener(OnConfirmNo);
            confirmNoButton.onClick.AddListener(OnConfirmNo);
        }

        if (confirmDialog != null) confirmDialog.SetActive(false);
    }

    // 显示详情并填充内容
    public void Show(CaptureData data)
    {
        currentData = data;
        if (data == null) return;
        if (root != null) root.SetActive(true);

        if (icon != null)
        {
            var sp = SpriteLoader.GetSpriteFor(data);
            icon.sprite = sp;
            icon.color = sp == null ? new Color(1, 1, 1, 0) : Color.white;
        }

        if (nameText != null) nameText.text = data.prefabName ?? "Unknown";

        if (infoText != null)
        {
            // 你可以根据需要格式化时间/位置
            infoText.text = $"ID: {data.id}\n" +
                            $"Time: {data.capturedAt}\n" +
                            $"Gender: {data.gender}\n" +
                            $"Age: {data.age}\n" +
                            $"Personality: {data.personality}\n" +
                            $"Power: {data.power}\n" +
                            $"Position: {data.position}";
        }

        // 放生按钮只有在有数据时可用
        if (releaseButton != null) releaseButton.interactable = data != null;
    }

    public void Close()
    {
        if (confirmDialog != null) confirmDialog.SetActive(false);
        if (root != null) root.SetActive(false);
        currentData = null;
    }

    // 点击主“放生”按钮（弹出确认对话或直接执行）
    private void OnReleasePressed()
    {
        if (currentData == null) return;

        if (confirmDialog != null)
        {
            // 显示确认对话
            confirmDialog.SetActive(true);
            if (confirmMessageText != null)
            {
                confirmMessageText.text = $"确认要放生 {currentData.prefabName} (ID:{currentData.id}) 吗？";
            }
        }
        else
        {
            // 没有确认面板，直接执行
            DoRelease();
        }
    }

    // 确认：执行放生
    private void OnConfirmYes()
    {
        DoRelease();
        if (confirmDialog != null) confirmDialog.SetActive(false);
    }

    // 取消：隐藏确认对话
    private void OnConfirmNo()
    {
        if (confirmDialog != null) confirmDialog.SetActive(false);
    }

    // 真正执行删除并反馈
    private void DoRelease()
    {
        if (currentData == null) return;

        Debug.Log($"[DetailPanel] Releasing id={currentData.id}");

        // 从仓库删除（PokemonRepository.RemoveById 会 Save 到 JSON）
        if (PokemonRepository.Instance != null)
        {
            PokemonRepository.Instance.RemoveById(currentData.id);
        }
        else
        {
            Debug.LogWarning("[DetailPanel] PokemonRepository.Instance is null. Can't remove.");
        }

        // 关闭面板
        Close();

        // 可选：显示一个短暂提示（如果你有 CaptureUIManager 或类似的提示管理器）
        CaptureUIManager.Instance?.ShowCaptureSuccess("放生成功", currentData);
    }
}