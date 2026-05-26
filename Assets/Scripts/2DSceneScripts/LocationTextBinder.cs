using UnityEngine;
using TMPro;

/// <summary>
/// 把这个挂在带 TMP_Text 的 UI 元件上，Inspector 绑定 LocationDataProvider 与 TMP_Text。
/// </summary>
public class LocationTextBinder : MonoBehaviour
{
    public LocationDataProvider dataProvider; // Inspector 绑定，若空会 TryFind
    public TMP_Text text;                     // 指向 Canvas 上的 TMP 元件
    public string format = "Lat: {0:F6}\nLon: {1:F6}\nAlt: {2:F1} m";

    void OnEnable()
    {
        if (dataProvider == null) dataProvider = FindObjectOfType<LocationDataProvider>();
        if (dataProvider != null) dataProvider.OnLocationChanged += UpdateText;
        // 初始显示（如果已有值）
        if (dataProvider != null) UpdateText(dataProvider.LastLat, dataProvider.LastLon, dataProvider.LastAlt);
    }

    void OnDisable()
    {
        if (dataProvider != null) dataProvider.OnLocationChanged -= UpdateText;
    }

    void UpdateText(double lat, double lon, double alt)
    {
        if (text == null) return;
        text.text = string.Format(format, lat, lon, alt);
    }
}