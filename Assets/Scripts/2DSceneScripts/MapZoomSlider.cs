using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 地图缩放滑条控制器。
/// 将 Slider (0..1) 映射到 mapHalfSize 范围，拖动时调用 PlayerMapController.SetMapHalfSize()。
/// </summary>
public class MapZoomSlider : MonoBehaviour
{
    [Header("References")]
    public Slider slider;
    public PlayerMapController mapController;
    public TMP_Text zoomLabel;

    [Header("Zoom Range (relative to reference)")]
    [Tooltip("最小缩放比例，如 0.5 = 参考值的 50%")]
    public float minZoomRatio = 0.4f;
    [Tooltip("最大缩放比例，如 2.5 = 参考值的 250%")]
    public float maxZoomRatio = 2.5f;

    // 运行时由 referenceMapHalfSize 和 ratio 计算
    private float minMapHalfSize = 100f;
    private float maxMapHalfSize = 800f;
    public float defaultMapHalfSize = 300f;

    [Header("Label Format")]
    public string labelFormat = "{0}%";
    [Tooltip("true = 滑块上推放大（推荐手机端）")]
    public bool upIsZoomIn = true;

    private bool isInitializing = false;

    void Awake()
    {
        if (slider == null)
            slider = GetComponent<Slider>();

        if (mapController == null)
            mapController = FindObjectOfType<PlayerMapController>();

        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(OnSliderChanged);
        }
    }

    void Start()
    {
        if (mapController == null)
        {
            Debug.LogWarning("[MapZoomSlider] PlayerMapController not found.");
            return;
        }

        float refHalf = mapController.GetMapHalfSize();
        if (refHalf <= 0f) refHalf = 300f;

        defaultMapHalfSize = refHalf;
        minMapHalfSize = refHalf * minZoomRatio;
        maxMapHalfSize = refHalf * maxZoomRatio;

        isInitializing = true;

        float currentHalfSize = mapController.GetMapHalfSize();
        float t = MapHalfSizeToSlider(currentHalfSize);
        if (slider != null) slider.value = t;

        UpdateLabel(t);

        isInitializing = false;
    }

    void OnDestroy()
    {
        if (slider != null)
            slider.onValueChanged.RemoveListener(OnSliderChanged);
    }

    private void OnSliderChanged(float t)
    {
        if (isInitializing) return;
        if (mapController == null) return;

        float halfSize = SliderToMapHalfSize(t);
        mapController.SetMapHalfSize(halfSize);

        UpdateLabel(t);
    }

    private void UpdateLabel(float t)
    {
        if (zoomLabel != null)
        {
            float percent = SliderToPercent(t);
            zoomLabel.text = string.Format(labelFormat, Mathf.RoundToInt(percent));
        }
    }

    /// <summary>Slider 值 → mapHalfSize</summary>
    private float SliderToMapHalfSize(float t)
    {
        float effective = upIsZoomIn ? t : (1f - t);
        return Mathf.Lerp(minMapHalfSize, maxMapHalfSize, effective);
    }

    /// <summary>mapHalfSize → Slider 值</summary>
    private float MapHalfSizeToSlider(float halfSize)
    {
        float effective = Mathf.InverseLerp(minMapHalfSize, maxMapHalfSize, halfSize);
        return upIsZoomIn ? effective : (1f - effective);
    }

    /// <summary>Slider t → 百分比显示 (t=0 → 0%, t=1 → 100%)</summary>
    private float SliderToPercent(float t)
    {
        float effective = upIsZoomIn ? t : (1f - t);
        return effective * 100f;
    }

    /// <summary>外部调用：重置到默认缩放</summary>
    public void ResetToDefault()
    {
        if (mapController != null)
            mapController.SetMapHalfSize(defaultMapHalfSize);

        if (slider != null)
        {
            isInitializing = true;
            slider.value = MapHalfSizeToSlider(defaultMapHalfSize);
            isInitializing = false;
        }

        UpdateLabel(slider != null ? slider.value : 0f);
    }
}
