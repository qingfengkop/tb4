using System;
using UnityEngine;

/// <summary>
/// PlayerMapController �Ľ��棨���ӷǵȱ� X/Y ����֧�֣�
/// - �Ա���ԭ���߼���logicalRange / mapHalfSize / smoothing �ȣ�
/// - �����ֶ��������� tile �����سߴ�����ʵ�������Ӷ����� pixelsPerMeterX/Y �� metersPerLogicalUnitX/Y
/// - �� useIndependentXYScaling = false ʱ�����˵�ԭ�����������߼��������ԣ�
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class PlayerMapController : MonoBehaviour
{
    [Header("Providers & Visuals")]
    public LocationProvider provider;
    public Transform mapTransform;
    public MonoBehaviour tileManager;

    [Header("Map logical / geo settings")]
    public double realSideMeters = 500.0;           // ���߼������ֶΣ�����ʹ�� independent scaling ����Ȼ��Ч��
    public double logicalRange = 20.0;
    public double logicalHalf = 3.0;

    [Header("Render mapping (visual)")]
    public float mapHalfSize = 300f;
    public double metersToUnityUnits = 1.0;

    [Header("Non-square tile mapping (optional)")]
    [Tooltip("���ú��Ƿ�ʹ�ö��� XY ӳ��")]
    public bool useIndependentXYScaling = true;

    [Tooltip("Tile �� UI �е����ؿ��ȣ����磺2222.22��")]
    public float tilePixelWidth = 2222.22f;
    [Tooltip("Tile �� UI �е����ظ߶ȣ����磺3316.75��")]
    public float tilePixelHeight = 3316.75f;

    [Tooltip("Tile ���ǵ���ʵ���ȣ��ף���ʾ��ֵ���滻Ϊʵ��ֵ�����磺400 m")]
    public float realMapWidthMeters = 400f;
    [Tooltip("Tile ���ǵ���ʵ�߶ȣ��ף���ʾ��ֵ���滻Ϊʵ��ֵ�����磺600 m")]
    public float realMapHeightMeters = 600f;


    [Header("Input / Simulation")]
    public bool enableKeyboardSimulate = true;
    public double keyboardSpeedMetersPerSec = 5.0;

    // internal computations (double precision)
    private double metersPerLogicalUnit;
    private double metersPerLogicalUnitX;
    private double metersPerLogicalUnitY;
    private double pixelsPerLogical;
    private double pixelsPerMeterX;
    private double pixelsPerMeterY;

    // runtime state
    public double currentLogicalX { get; private set; }
    public double currentLogicalY { get; private set; }
    public int currentTileX { get; private set; }
    public int currentTileY { get; private set; }
    public double currentLocalX { get; private set; }
    public double currentLocalY { get; private set; }

    private bool hasInitialLocation = false;

    void Awake()
    {
        if (logicalRange <= 0) logicalRange = 6.0;
        logicalHalf = logicalRange / 2.0;

        RecomputeMapping();
    }

    void OnEnable()
    {
        if (provider != null)
        {
            provider.OnLocationUpdated += OnLocationUpdated;
            provider.OnDragDelta += OnDragDelta;
        }
    }

    void OnDisable()
    {
        if (provider != null)
        {
            provider.OnLocationUpdated -= OnLocationUpdated;
            provider.OnDragDelta -= OnDragDelta;
        }
    }

    void Update()
    {
        HandleKeyboardInput();
    }

    private void HandleKeyboardInput()
    {
        if (!enableKeyboardSimulate || provider == null) return;

        float hx = Input.GetAxisRaw("Horizontal");
        float vy = Input.GetAxisRaw("Vertical");

        if (Mathf.Approximately(hx, 0f) && Mathf.Approximately(vy, 0f)) return;

        double step = keyboardSpeedMetersPerSec * Time.deltaTime;
        double eastDelta = hx * step;
        double northDelta = vy * step;

        provider.AddSimulateLocationMeters(eastDelta, northDelta);
    }

    /// <summary>接收 LocationProvider 发出的拖动增量（像素），转换为 ENU 位移</summary>
    private void OnDragDelta(Vector2 delta)
    {
        if (provider == null) return;

        float sensitivity = provider.dragSensitivity;

        if (useIndependentXYScaling)
        {
            double eastMetersDelta = (delta.x * sensitivity) / pixelsPerMeterX;
            double northMetersDelta = (delta.y * sensitivity) / pixelsPerMeterY;
            provider.AddSimulateLocationMeters(-eastMetersDelta, -northMetersDelta);
        }
        else
        {
            double deltaLogicalX = (delta.x * sensitivity) / pixelsPerLogical;
            double deltaLogicalY = (delta.y * sensitivity) / pixelsPerLogical;
            double eastDelta = deltaLogicalX * metersPerLogicalUnit;
            double northDelta = deltaLogicalY * metersPerLogicalUnit;
            provider.AddSimulateLocationMeters(-eastDelta, -northDelta);
        }
    }

    public void OnLocationUpdated(double lat, double lon, double alt)
    {
        if (provider == null)
        {
            Debug.LogWarning("[PlayerMapController] provider is null; skipping OnLocationUpdated.");
            return;
        }

        if (!hasInitialLocation) hasInitialLocation = true;

        // lat/lon -> logical (double)
        GeoUtils.LatLonToLogical(lat, lon, provider.initialLat, provider.initialLon,
            useIndependentXYScaling ? metersPerLogicalUnitX : metersPerLogicalUnit,
            out double logicalX, out double logicalY);

        currentLogicalX = logicalX;
        currentLogicalY = logicalY;

        // 2) logical -> tile indices + local logical
        GeoUtils.LogicalToTileIndices(logicalX, logicalY, logicalHalf, logicalRange,
            out int tileX, out int tileY, out double localX, out double localY);

        currentTileX = tileX;
        currentTileY = tileY;
        currentLocalX = localX;
        currentLocalY = localY;

        // 3) local logical -> visual target position (pixels / unity units)
        Vector3 targetPos = LocalLogicalToMapLocalPosition(localX, localY);

        // 4) 直接设置位置
        if (mapTransform != null)
            mapTransform.localPosition = targetPos;

        // 5) optional: call tileManager (if provided)
        if (tileManager != null)
        {
            try
            {
                var type = tileManager.GetType();
                var method = type.GetMethod("UpdateCenterFromLogical");
                if (method != null)
                {
                    method.Invoke(tileManager, new object[] { currentLogicalX, currentLogicalY, currentTileX, currentTileY });
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PlayerMapController] tileManager invocation failed: " + ex.Message);
            }
        }
    }

    // NEW: use metersPerLogicalUnitX/Y and pixelsPerMeterX/Y to compute position
    private Vector3 LocalLogicalToMapLocalPosition(double localX, double localY)
    {
        if (useIndependentXYScaling)
        {
            // convert local logical (units) -> meters (ENU)
            double eastMeters = localX * metersPerLogicalUnitX;
            double northMeters = localY * metersPerLogicalUnitY;

            // meters -> px
            double px = eastMeters * pixelsPerMeterX;
            double py = northMeters * pixelsPerMeterY;

            return new Vector3((float)px, (float)py, 0f);
        }
        else
        {
            double px = localX * pixelsPerLogical;
            double py = localY * pixelsPerLogical;
            return new Vector3((float)px, (float)py, 0f);
        }
    }

    // Debug drawing
    void OnDrawGizmosSelected()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying && provider == null) return;
        Vector3 pos = mapTransform != null ? mapTransform.position : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(pos, new Vector3((float)(mapHalfSize * 2.0), (float)(mapHalfSize * 2.0), 1f));
#endif
    }

    void OnGUI()
    {
#if UNITY_EDITOR
        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = Color.white } };
        GUILayout.BeginArea(new Rect(10, 10, 350, 200));
        GUILayout.Label($"Logical: X={currentLogicalX:F6}, Y={currentLogicalY:F6}", s);
        GUILayout.Label($"Tile: X={currentTileX}, Y={currentTileY}", s);
        GUILayout.Label($"LocalLogical: X={currentLocalX:F6}, Y={currentLocalY:F6}", s);
        GUILayout.Label($"metersPerLogicalUnitX={metersPerLogicalUnitX:F6}, metersPerLogicalUnitY={metersPerLogicalUnitY:F6}", s);
        GUILayout.Label($"pixelsPerMeterX={pixelsPerMeterX:F6}, pixelsPerMeterY={pixelsPerMeterY:F6}", s);
        GUILayout.EndArea();
#endif
    }

    // --- event for external listeners ---
    public event Action OnVisualMappingChanged;

    private void RecomputeMapping()
    {
        if (logicalRange <= 0) logicalRange = 6.0;
        logicalHalf = logicalRange / 2.0;

        // legacy scalar mapping
        metersPerLogicalUnit = GeoUtils.ComputeMetersPerLogicalUnit(realSideMeters, logicalRange);

        // pixelsPerLogical (legacy) = mapHalfSize / logicalHalf
        pixelsPerLogical = (double)mapHalfSize / logicalHalf;

        if (useIndependentXYScaling)
        {
            // meters per logical unit per axis (divide by logicalRange)
            metersPerLogicalUnitX = realMapWidthMeters / logicalRange;
            metersPerLogicalUnitY = realMapHeightMeters / logicalRange;

            // pixelsPerMeter = pixelsPerLogical / metersPerLogicalUnit
            // pixelsPerLogical = mapHalfSize / logicalHalf，已包含缩放
            pixelsPerMeterX = pixelsPerLogical / metersPerLogicalUnitX;
            pixelsPerMeterY = pixelsPerLogical / metersPerLogicalUnitY;
        }
        else
        {
            // unified mapping
            metersPerLogicalUnitX = metersPerLogicalUnitY = metersPerLogicalUnit;
            double pixelsPerMeter = pixelsPerLogical / metersPerLogicalUnit;
            pixelsPerMeterX = pixelsPerMeterY = pixelsPerMeter;
        }
    }

    // external API to change mapHalfSize at runtime
    public void SetMapHalfSize(float newMapHalfSize)
    {
        if (newMapHalfSize <= 0f) return;
        mapHalfSize = newMapHalfSize;
        RecomputeMapping();
        OnVisualMappingChanged?.Invoke();

        // 通知 TileManagerUI 重新计算尺寸和布局
        if (tileManager != null)
        {
            try
            {
                var method = tileManager.GetType().GetMethod("UpdateCenterFromLogical");
                if (method != null)
                {
                    method.Invoke(tileManager, new object[] { currentLogicalX, currentLogicalY, currentTileX, currentTileY });
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[PlayerMapController] tileManager refresh failed: " + ex.Message);
            }
        }

        if (mapTransform != null)
        {
            Vector3 targetPos = LocalLogicalToMapLocalPosition(currentLocalX, currentLocalY);
            mapTransform.localPosition = targetPos;
        }
    }

    // getters for external use (SpawnManager etc.)
    public double GetPixelsPerLogical() => pixelsPerLogical;
    public float GetMapHalfSize() => mapHalfSize;
    public double GetLogicalRange() => logicalRange;

    public double GetMetersPerLogicalUnitX() => metersPerLogicalUnitX;
    public double GetMetersPerLogicalUnitY() => metersPerLogicalUnitY;
    public double GetPixelsPerMeterX() => pixelsPerMeterX;
    public double GetPixelsPerMeterY() => pixelsPerMeterY;
}