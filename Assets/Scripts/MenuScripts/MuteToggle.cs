using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全局静音开关。挂在任意 Button 上，点一下静音、再点恢复。
/// 可同时控制按钮上的 Image（切换 Sprite）和 TMP_Text（切换文字）。
/// </summary>
public class MuteToggle : MonoBehaviour
{
    public Color unmuteColor = Color.white;
    public Color muteColor = new Color(0.5f, 0.5f, 0.5f);
    public Sprite unmuteSprite;
    public Sprite muteSprite;

    private Button btn;
    private Image img;
    private bool isMuted;
    private float lastVolume = 1f;

    void Awake()
    {
        btn = GetComponent<Button>();
        img = GetComponent<Image>();

        isMuted = PlayerPrefs.GetInt("Muted", 0) == 1;
        ApplyState();

        if (btn != null) btn.onClick.AddListener(Toggle);
    }

    public void Toggle()
    {
        isMuted = !isMuted;
        PlayerPrefs.SetInt("Muted", isMuted ? 1 : 0);
        ApplyState();
    }

    private void ApplyState()
    {
        if (isMuted)
        {
            lastVolume = AudioListener.volume > 0f ? AudioListener.volume : lastVolume;
            AudioListener.volume = 0f;
        }
        else
        {
            AudioListener.volume = lastVolume;
        }

        if (img != null)
        {
            if (muteSprite != null && unmuteSprite != null)
                img.sprite = isMuted ? muteSprite : unmuteSprite;
            img.color = isMuted ? muteColor : unmuteColor;
        }
    }

    void OnDestroy()
    {
        if (btn != null) btn.onClick.RemoveListener(Toggle);
    }
}
