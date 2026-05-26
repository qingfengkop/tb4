using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SimpleAudioOptions : MonoBehaviour
{
    public GameObject panelRoot;      // Options 面板（建议默认 inactive）
    public Button openButton;         // 新增：打开面板的按钮
    public Button closeButton;        // 关闭按钮

    public Slider masterSlider;       // 0..1
    public Slider bgmSlider;          // 0..1
    public TMP_Text masterValueText;  // TextMeshPro 显示百分比
    public TMP_Text bgmValueText;     // TextMeshPro 显示百分比

    private const string KEY_MASTER = "master_volume";
    private const string KEY_BGM = "bgm_volume";

    private const float DEFAULT_MASTER = 1f;
    private const float DEFAULT_BGM = 1f;

    void Awake()
    {
        // 确保面板初始为关闭（如果你希望默认打开，可移除下一行）
        if (panelRoot != null) panelRoot.SetActive(false);

        if (openButton != null)
        {
            openButton.onClick.RemoveListener(Open);
            openButton.onClick.AddListener(Open);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(Close);
        }

        if (masterSlider != null) masterSlider.onValueChanged.AddListener(OnMasterChanged);
        if (bgmSlider != null) bgmSlider.onValueChanged.AddListener(OnBgmChanged);
    }

    void Start()
    {
        float m = PlayerPrefs.HasKey(KEY_MASTER) ? PlayerPrefs.GetFloat(KEY_MASTER) : DEFAULT_MASTER;
        float b = PlayerPrefs.HasKey(KEY_BGM) ? PlayerPrefs.GetFloat(KEY_BGM) : DEFAULT_BGM;

        if (masterSlider != null) masterSlider.value = Mathf.Clamp01(m);
        if (bgmSlider != null) bgmSlider.value = Mathf.Clamp01(b);

        ApplyMaster(m);
        ApplyBgm(b);
        RefreshTexts(m, b);
    }

    void Update()
    {
        // 按 Esc 关闭面板（如果当前打开）
        if (panelRoot != null && panelRoot.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    void OnDestroy()
    {
        if (openButton != null) openButton.onClick.RemoveListener(Open);
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
        if (bgmSlider != null) bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
    }

    // 外部也可直接调用这些方法
    public void Open()
    {
        if (panelRoot != null) panelRoot.SetActive(true);
    }

    public void Close()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void ResetToDefaults()
    {
        float m = DEFAULT_MASTER;
        float b = DEFAULT_BGM;
        if (masterSlider != null) masterSlider.value = m;
        if (bgmSlider != null) bgmSlider.value = b;
        SaveAndApply(m, b);
    }

    private void OnMasterChanged(float v)
    {
        v = Mathf.Clamp01(v);
        ApplyMaster(v);
        PlayerPrefs.SetFloat(KEY_MASTER, v);
        PlayerPrefs.Save();
        if (masterValueText != null) masterValueText.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    private void OnBgmChanged(float v)
    {
        v = Mathf.Clamp01(v);
        ApplyBgm(v);
        PlayerPrefs.SetFloat(KEY_BGM, v);
        PlayerPrefs.Save();
        if (bgmValueText != null) bgmValueText.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    private void SaveAndApply(float master, float bgm)
    {
        ApplyMaster(master);
        ApplyBgm(bgm);
        PlayerPrefs.SetFloat(KEY_MASTER, master);
        PlayerPrefs.SetFloat(KEY_BGM, bgm);
        PlayerPrefs.Save();
        RefreshTexts(master, bgm);
    }

    private void RefreshTexts(float master, float bgm)
    {
        if (masterValueText != null) masterValueText.text = Mathf.RoundToInt(master * 100f) + "%";
        if (bgmValueText != null) bgmValueText.text = Mathf.RoundToInt(bgm * 100f) + "%";
    }

    private void ApplyMaster(float v)
    {
        AudioListener.volume = Mathf.Clamp01(v);
    }

    private void ApplyBgm(float v)
    {
        if (BGMPlayerController.Instance != null)
        {
            BGMPlayerController.Instance.SetVolume(Mathf.Clamp01(v));
        }
    }
}