// GeoUtils.cs
// 放到 Unity 项目中（Assets/...）即可使用。
// 主要职责：经纬 <-> 东北（米）(ENU) <-> 逻辑坐标；tile 索引计算；WebMercator 辅助。
// 所有地理与米级计算使用 double 精度；当需要给 Transform/渲染使用时再 cast 为 float。

using System;
using UnityEngine;

public static class GeoUtils
{
    // WGS84 常用近似半径（用于局部近似）
    public const double EarthRadius = 6378137.0; // meters

    private const double Deg2Rad = Math.PI / 180.0;
    private const double Rad2Deg = 180.0 / Math.PI;

    /// <summary>
    /// 将两个经纬度差（lat,lon 相对于 refLat,refLon）近似转为局部 East / North（米）。
    /// 适用于小范围（几十米到几千米）场景，精度通常足够。
    /// 输出：eastMeters (正东为正)， northMeters (正北为正)。
    /// </summary>
    public static void LatLonToEastNorth(double lat, double lon, double refLat, double refLon, out double eastMeters, out double northMeters)
    {
        double dLat = lat - refLat;
        double dLon = lon - refLon;
        double meanLatRad = (lat + refLat) * 0.5 * Deg2Rad;
        northMeters = dLat * Deg2Rad * EarthRadius;
        eastMeters = dLon * Deg2Rad * EarthRadius * Math.Cos(meanLatRad);
    }

    /// <summary>
    /// 逆算：由 east/north（米）转回经纬（近似），使用 refLat/refLon 作为参考点。
    /// </summary>
    public static void EastNorthToLatLon(double eastMeters, double northMeters, double refLat, double refLon, out double lat, out double lon)
    {
        lat = refLat + (northMeters / EarthRadius) * Rad2Deg;
        // 使用 refLat 作为平均纬度近似
        double meanLatRad = refLat * Deg2Rad;
        lon = refLon + (eastMeters / (EarthRadius * Math.Cos(meanLatRad))) * Rad2Deg;
    }

    /// <summary>
    /// 将经纬（lat,lon）转换到逻辑坐标（以逻辑单元为单位），逻辑单位由 metersPerLogicalUnit 指定。
    /// 返回逻辑坐标 logicalX, logicalY（double）。
    /// 逻辑坐标定义：eastMeters / metersPerLogicalUnit，northMeters / metersPerLogicalUnit。
    /// </summary>
    public static void LatLonToLogical(double lat, double lon, double refLat, double refLon, double metersPerLogicalUnit, out double logicalX, out double logicalY)
    {
        LatLonToEastNorth(lat, lon, refLat, refLon, out double east, out double north);
        logicalX = east / metersPerLogicalUnit;
        logicalY = north / metersPerLogicalUnit;
    }

    /// <summary>
    /// 由逻辑坐标（logicalX, logicalY）还原到 east/north（米）。
    /// </summary>
    public static void LogicalToEastNorth(double logicalX, double logicalY, double metersPerLogicalUnit, out double eastMeters, out double northMeters)
    {
        eastMeters = logicalX * metersPerLogicalUnit;
        northMeters = logicalY * metersPerLogicalUnit;
    }

    /// <summary>
    /// 标准化经度到 [-180, +180) 范围内。
    /// </summary>
    public static double NormalizeLongitude(double lon)
    {
        double v = lon % 360.0;
        if (v >= 180.0) v -= 360.0;
        if (v < -180.0) v += 360.0;
        return v;
    }

    /// <summary>
    /// 将逻辑坐标轴上的单个值折回到 local 区间，并返回 tile 索引。
    /// 逻辑坐标假设每个 tile 的半宽为 logicalHalf（例如 3），整片宽度为 logicalRange（例如 6）。
    /// 计算方式：
    ///   tileIndex = floor((logical + logicalHalf) / logicalRange)
    ///   local = logical - tileIndex * logicalRange   // 结果应落在 [-logicalHalf, logicalHalf)
    /// 返回 tileIndex 和 localLogical（double）
    /// </summary>
    public static void LogicalToTileIndexAndLocal(double logical, double logicalHalf, double logicalRange, out int tileIndex, out double localLogical)
    {
        // 防止 logicalRange == 0
        if (logicalRange <= 0) throw new ArgumentException("logicalRange must be > 0");

        tileIndex = (int)Math.Floor((logical + logicalHalf) / logicalRange);
        localLogical = logical - tileIndex * logicalRange;

        // 保证 localLogical 在 [-logicalHalf, logicalHalf)
        // 处理极限边界（当 localLogical == logicalHalf），将其映射到 -logicalHalf 并增减 tileIndex
        if (localLogical >= logicalHalf)
        {
            localLogical -= logicalRange;
            tileIndex += 1;
        }
        else if (localLogical < -logicalHalf)
        {
            localLogical += logicalRange;
            tileIndex -= 1;
        }
    }

    /// <summary>
    /// 二维版本：对逻辑坐标 (logicalX, logicalY) 同时计算 tileX,tileY 与 localX,localY。
    /// 常用 logicalHalf = 3, logicalRange = 6 等。
    /// </summary>
    public static void LogicalToTileIndices(
        double logicalX, double logicalY,
        double logicalHalf, double logicalRange,
        out int tileX, out int tileY,
        out double localX, out double localY)
    {
        LogicalToTileIndexAndLocal(logicalX, logicalHalf, logicalRange, out tileX, out localX);
        LogicalToTileIndexAndLocal(logicalY, logicalHalf, logicalRange, out tileY, out localY);
    }

    /// <summary>
    /// 由 tileIndex 与 localLogical（局部坐标）还原 full logical：
    ///   logical = tileIndex * logicalRange + localLogical
    /// </summary>
    public static double TileIndexAndLocalToLogical(int tileIndex, double localLogical, double logicalRange)
    {
        return tileIndex * logicalRange + localLogical;
    }

    // ----------------------
    // WebMercator 辅助函数（用于地图瓦片 / tile 方案）
    // ----------------------

    /// <summary>
    /// 把经纬转换为 WebMercator (x,y)（米），适用于 OSM/Google/Tile WebMercator 场景。
    /// x = R * lon_rad
    /// y = R * ln( tan(pi/4 + lat_rad/2) )
    /// 注意：lat 必须在 (-85.05112878, +85.05112878) 以内以避免无限大。
    /// </summary>
    public static void LatLonToWebMercator(double lat, double lon, out double xMeters, out double yMeters)
    {
        double latRad = lat * Deg2Rad;
        double lonRad = lon * Deg2Rad;
        xMeters = EarthRadius * lonRad;
        // clamp latitude to avoid infinite
        double maxLat = 85.05112878;
        double clampedLat = Math.Max(Math.Min(lat, maxLat), -maxLat);
        double clampedLatRad = clampedLat * Deg2Rad;
        yMeters = EarthRadius * Math.Log(Math.Tan(Math.PI / 4.0 + clampedLatRad / 2.0));
    }

    /// <summary>
    /// 由 WebMercator (x,y)（米）逆算经纬（近似）。
    /// </summary>
    public static void WebMercatorToLatLon(double xMeters, double yMeters, out double lat, out double lon)
    {
        lon = (xMeters / EarthRadius) * Rad2Deg;
        double latRad = 2.0 * (Math.Atan(Math.Exp(yMeters / EarthRadius)) - Math.PI / 4.0);
        lat = latRad * Rad2Deg;
    }

    // ----------------------
    // 一些便捷计算/常量
    // ----------------------

    /// <summary>
    /// 根据给定的 "一张基准图现实边长 realSideMeters" 与 "逻辑范围 logicalRange" 计算 metersPerLogicalUnit。
    /// 例如：realSideMeters = 500, logicalRange = 6 => metersPerLogicalUnit = 500 / 6
    /// </summary>
    public static double ComputeMetersPerLogicalUnit(double realSideMeters, double logicalRange)
    {
        if (logicalRange == 0) throw new ArgumentException("logicalRange must be non-zero");
        return realSideMeters / logicalRange;
    }

    /// <summary>
    /// 将 east/north（米）转换为 Unity 世界坐标（Vector3），默认映射：east -> x, north -> z, up/alt -> y。
    /// metersToUnityUnits 可以是 1.0（1 meter = 1 Unity unit）或其他缩放因子。
    /// 返回值使用 float（因为 Unity Transform 使用 float），但输入/中间计算应使用 double。
    /// </summary>
    public static Vector3 EastNorthToUnityWorld(double eastMeters, double northMeters, double altitudeMeters = 0.0, double metersToUnityUnits = 1.0)
    {
        float x = (float)(eastMeters * metersToUnityUnits);
        float z = (float)(northMeters * metersToUnityUnits);
        float y = (float)(altitudeMeters * metersToUnityUnits);
        return new Vector3(x, y, z);
    }

    // ----------------------
    // 简短示例（注释）
    // ----------------------
    // 使用示例：
    // double metersPerLogical = GeoUtils.ComputeMetersPerLogicalUnit(500.0, 6.0); // ~83.3333
    // GeoUtils.LatLonToLogical(playerLat, playerLon, baseLat, baseLon, metersPerLogical, out double lx, out double ly);
    // GeoUtils.LogicalToTileIndices(lx, ly, 3.0, 6.0, out int tileX, out int tileY, out double localX, out double localY);
    // // localX, localY in [-3,3)
    // GeoUtils.LogicalToEastNorth(localX, localY, metersPerLogical, out double eastLocal, out double northLocal);
}