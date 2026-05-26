using System;
using UnityEngine;

/// <summary>
/// 简化后的位置数据提供者：只保存并公开最新的 lat/lon/alt，并触发事件供外部订阅。
/// 把它挂在场景中任意 GameObject 上并在 Inspector 绑定你的 LocationProvider。
/// </summary>
public class LocationDataProvider : MonoBehaviour
{
    public LocationProvider provider; // 在 Inspector 绑定你的 LocationProvider

    // 最新值（外部只读）
    public double LastLat { get; private set; } = double.NaN;
    public double LastLon { get; private set; } = double.NaN;
    public double LastAlt { get; private set; } = double.NaN;

    // 订阅式通知（可选）
    public event Action<double, double, double> OnLocationChanged;

    void OnEnable()
    {
        if (provider != null) provider.OnLocationUpdated += HandleLocation;
    }

    void OnDisable()
    {
        if (provider != null) provider.OnLocationUpdated -= HandleLocation;
    }

    void HandleLocation(double lat, double lon, double alt)
    {
        LastLat = lat;
        LastLon = lon;
        LastAlt = alt;
        OnLocationChanged?.Invoke(lat, lon, alt);
    }
}