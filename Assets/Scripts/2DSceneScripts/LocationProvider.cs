using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 定位提供器 —— 统一管理真实 GPS 定位与模拟定位。
/// 事件 OnLocationUpdated(lat, lon, alt) 向订阅者广播最新的经纬度 / 海拔。
/// </summary>
public class LocationProvider : MonoBehaviour
{
    public event Action<double, double, double> OnLocationUpdated;

    // ============================
    // 参考原点
    // ============================
    [Header("参考原点（ENU 坐标基准）")]
    [Tooltip("参考纬度（度），地图覆盖区域中心点的纬度")]
    public double initialLat = 0.0;
    [Tooltip("参考经度（度），地图覆盖区域中心点的经度")]
    public double initialLon = 0.0;
    [Tooltip("参考海拔（米）")]
    public double initialAlt = 0.0;

    // ============================
    // 定位源选择
    // ============================
    [Header("定位源")]
    [Tooltip("勾选 = 使用设备真实 GPS；取消 = 仅使用模拟定位（适合编辑器调试）")]
    public bool useDeviceLocation = true;
    [Tooltip("启动时自动开启设备定位服务")]
    public bool autoStartDeviceLocation = true;

    // ============================
    // 模拟定位 —— 键盘
    // ============================
    [Header("模拟定位 - 键盘")]
    [Tooltip("是否启用键盘方向键 / WASD 模拟移动（仅在非设备定位模式下生效）")]
    public bool enableKeyboardSimulate = true;
    [Tooltip("键盘模拟移动速度（米 / 秒）")]
    public double keyboardSpeedMetersPerSec = 5.0;

    // ============================
    // 模拟定位 —— 触摸拖动
    // ============================
    [Header("模拟定位 - 触摸拖动")]
    [Tooltip("是否启用触摸 / 鼠标拖动模拟移动（仅在非设备定位模式下生效）")]
    public bool enableDragSimulate = true;
    [Tooltip("拖动灵敏度倍率。1.0 = 手指滑动多少像素，定位就偏移对应像素的地图距离；大于 1 加快，小于 1 减慢")]
    public float dragSensitivity = 1.0f;

    // ============================
    // 设备定位参数
    // ============================
    [Header("设备定位参数")]
    [Tooltip("设备定位轮询间隔（秒），0 表示每帧读取")]
    public float devicePollingInterval = 0.0f;
    [Tooltip("设备定位启动超时（秒）")]
    public float deviceStartTimeout = 10f;

    // 内部模拟 ENU 偏移（米）
    private double simulateEast = 0.0;
    private double simulateNorth = 0.0;
    private double simulateAlt = 0.0;

    // 设备定位内部状态
    private double lastDeviceLat = double.NaN;
    private double lastDeviceLon = double.NaN;
    private double lastDeviceAlt = double.NaN;
    private float devicePollTimer = 0f;
    private bool deviceLocationRunning = false;

    void Start()
    {
        if (useDeviceLocation && autoStartDeviceLocation)
        {
            StartCoroutine(StartDeviceLocationService());
        }
        else
        {
            DispatchLocation();
        }
    }

    void Update()
    {
        // 模拟输入（仅在非设备模式下生效）
        if (!useDeviceLocation)
        {
            if (enableKeyboardSimulate)
                HandleKeyboardSimulate();

            if (enableDragSimulate)
                HandleDragSimulate();
        }

        // 设备定位轮询
        if (useDeviceLocation && deviceLocationRunning)
        {
            if (devicePollingInterval <= 0f)
            {
                ReadDeviceLocationAndDispatch();
            }
            else
            {
                devicePollTimer += Time.deltaTime;
                if (devicePollTimer >= devicePollingInterval)
                {
                    devicePollTimer = 0f;
                    ReadDeviceLocationAndDispatch();
                }
            }
        }
    }

    // ============================
    // 设备定位
    // ============================
    public IEnumerator StartDeviceLocationService()
    {
        if (!Input.location.isEnabledByUser)
        {
            Debug.LogWarning("[LocationProvider] 用户未授权定位权限");
            yield break;
        }

        Input.location.Start();

        float startTime = Time.time;
        while (Input.location.status == LocationServiceStatus.Initializing
               && Time.time - startTime < deviceStartTimeout)
        {
            yield return null;
        }

        if (Input.location.status == LocationServiceStatus.Running)
        {
            deviceLocationRunning = true;
            Debug.Log("[LocationProvider] 设备定位已启动");
            ReadDeviceLocationAndDispatch(forceDispatch: true);
        }
        else
        {
            Debug.LogWarning("[LocationProvider] 设备定位启动失败: " + Input.location.status);
            deviceLocationRunning = false;
        }
    }

    public void StopDeviceLocationService()
    {
        if (Input.location.isEnabledByUser && deviceLocationRunning)
        {
            Input.location.Stop();
        }
        deviceLocationRunning = false;
    }

    private void ReadDeviceLocationAndDispatch(bool forceDispatch = false)
    {
        if (Input.location.status != LocationServiceStatus.Running)
            return;

        LocationInfo info = Input.location.lastData;
        double lat = info.latitude;
        double lon = info.longitude;
        double alt = info.altitude;

        if (!forceDispatch)
        {
            if (!double.IsNaN(lastDeviceLat) &&
                Math.Abs(lat - lastDeviceLat) < 1e-7 &&
                Math.Abs(lon - lastDeviceLon) < 1e-7 &&
                Math.Abs(alt - lastDeviceAlt) < 0.01)
            {
                return;
            }
        }

        lastDeviceLat = lat;
        lastDeviceLon = lon;
        lastDeviceAlt = alt;

        OnLocationUpdated?.Invoke(lat, lon, alt);
    }

    // ============================
    // 模拟定位 API（外部调用）
    // ============================

    /// <summary>增量移动（米），east 向东为正，north 向北为正</summary>
    public void AddSimulateLocationMeters(double eastDelta, double northDelta, double altDelta = 0.0)
    {
        simulateEast += eastDelta;
        simulateNorth += northDelta;
        simulateAlt += altDelta;
        DispatchLocation();
    }

    /// <summary>直接设置模拟 ENU 坐标（米）</summary>
    public void SetSimulateLocationMeters(double eastMeters, double northMeters, double altitudeMeters = 0.0)
    {
        simulateEast = eastMeters;
        simulateNorth = northMeters;
        simulateAlt = altitudeMeters;
        DispatchLocation();
    }

    /// <summary>直接设置模拟经纬度</summary>
    public void SetSimulateLatLon(double lat, double lon, double altitudeMeters = 0.0)
    {
        GeoUtils.LatLonToEastNorth(lat, lon, initialLat, initialLon, out double east, out double north);
        simulateEast = east;
        simulateNorth = north;
        simulateAlt = altitudeMeters - initialAlt;
        DispatchLocation();
    }

    /// <summary>获取当前模拟 ENU 坐标（米）</summary>
    public void GetSimulateLocationMeters(out double eastMeters, out double northMeters, out double altitudeMeters)
    {
        eastMeters = simulateEast;
        northMeters = simulateNorth;
        altitudeMeters = initialAlt + simulateAlt;
    }

    /// <summary>强制刷新定位：模拟模式下回到参考原点；设备模式下重新读取 GPS</summary>
    public void RefreshLocation()
    {
        if (useDeviceLocation)
        {
            ReadDeviceLocationAndDispatch(forceDispatch: true);
        }
        else
        {
            simulateEast = 0.0;
            simulateNorth = 0.0;
            DispatchLocation();
        }
    }

    // ============================
    // 内部：ENU → 经纬度 → 分发
    // ============================
    private void DispatchLocation()
    {
        GeoUtils.EastNorthToLatLon(simulateEast, simulateNorth, initialLat, initialLon,
            out double lat, out double lon);
        double alt = initialAlt + simulateAlt;
        OnLocationUpdated?.Invoke(lat, lon, alt);
    }

    // ============================
    // 键盘模拟
    // ============================
    private void HandleKeyboardSimulate()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        if (Mathf.Approximately(h, 0f) && Mathf.Approximately(v, 0f)) return;

        double step = keyboardSpeedMetersPerSec * Time.deltaTime;
        double eastDelta = h * step;
        double northDelta = v * step;
        AddSimulateLocationMeters(eastDelta, northDelta);
    }

    // ============================
    // 触摸拖动模拟
    // ============================
    private Vector2 lastDragScreenPos;
    private bool isDragging = false;

    private void HandleDragSimulate()
    {
        bool pointerDown = Input.GetMouseButton(0);

        if (!pointerDown)
        {
            if (isDragging) isDragging = false;
            return;
        }

        // 仅在开始新拖拽时检查 UI 拦截；已在拖拽中则跳过检查
        if (!isDragging && EventSystem.current != null
            && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        Vector2 screenPos = Input.mousePosition;
        if (!isDragging)
        {
            isDragging = true;
            lastDragScreenPos = screenPos;
        }
        else
        {
            Vector2 delta = screenPos - lastDragScreenPos;
            lastDragScreenPos = screenPos;

            if (delta.sqrMagnitude > Mathf.Epsilon)
            {
                OnDragDelta?.Invoke(delta);
            }
        }
    }

    /// <summary>
    /// 拖动增量回调（像素），由 PlayerMapController 订阅并转换为 ENU 位移。
    /// 将转换逻辑放在 PlayerMapController 中可以保证和地图缩放/比例一致。
    /// </summary>
    public event Action<Vector2> OnDragDelta;

    void OnDisable()
    {
        StopDeviceLocationService();
    }

    void OnDestroy()
    {
        StopDeviceLocationService();
    }
}
