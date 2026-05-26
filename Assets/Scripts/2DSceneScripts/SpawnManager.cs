using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SpawnManager : MonoBehaviour
{
    [Header("References")]
    public LocationProvider provider;
    public PlayerMapController playerMapController;

    [Tooltip("��ͼ���ݸ��ڵ㣬ͨ�����������ƶ���")]
    public Transform mapTransform;

    [Tooltip("Marker �ĸ��ڵ㡣������ڲ��� Mask/RectMask2D �Ķ��� Canvas �¡�")]
    public RectTransform markerRoot;

    [Tooltip("���ߵĸ��ڵ㡣������ markerRoot ͬ��һ������ Mask �� Canvas��")]
    public RectTransform lineRoot;

    [Tooltip("���ͼ��� RectTransform�����ڻ�����㡣")]
    public RectTransform playerIconTransform;

    [Header("Hierarchy Behavior")]
    [Tooltip("���������� markerRoot ��ҵ� mapTransform �¡����㻳�ɱ� Mask �õ�����ر�����")]
    public bool attachMarkerRootToMapTransform = false;

    [Tooltip("�������������Ȱ� Marker �ŵ����� Canvas �£������ƿ���ͼ�����ϵ� Mask/RectMask2D��")]
    public bool preferTopCanvasForMarkers = true;

    [Header("Behavior")]
    public bool autoStart = true;
    public bool createOnStartIfHasLocation = true;

    [Tooltip("��һ���õ���λʱ���Զ����� Capture / Chest / Battle �����㡣")]
    public bool spawnInitialTripleOnSceneStart = true;
    public float gpsStabilizeDelay = 2f;

    [Tooltip("ÿ֡ˢ�� Marker ���ߵ�λ�á�")]
    public bool refreshVisualsEveryFrame = true;

    [Header("Retry")]
    [Tooltip("����ʼ��ʱ Marker û����������ÿ�����뱻������һ�Ρ�")]
    public float markerRetryInterval = 2f;

    [Header("Debug")]
    public bool debugLogs = true;

    [Serializable]
    public class SpawnPoint
    {
        public double east;
        public double north;
        public float spawnTime;
        public bool triggered;
        public float triggerTime;
    }

    // ---------------------------
    // Legacy compatibility
    // ---------------------------
    public event Action<SpawnPoint> OnSpawnCreated;
    public event Action<SpawnPoint> OnSpawnTriggered;

    public void RegisterOnTriggered(Action<SpawnPoint> callback)
    {
        OnSpawnTriggered += callback;
    }

    // ---------------------------
    // Capture
    // ---------------------------
    [Header("Capture Event")]
    public GameObject captureMarkerPrefab;
    public Sprite captureMarkerSprite;
    public Vector2 captureMarkerSize = new Vector2(32f, 32f);
    public Color captureMarkerColor = Color.white;
    public float captureSpawnIntervalSeconds = 300f;
    public float captureTriggerDistanceMeters = 10f;
    [Tooltip("<=0 ʱʹ�� playerMapController.realSideMeters / 2")]
    public double captureSpawnRangeHalfMeters = 0.0;
    public float captureMinSpawnDistance = 20f;

    [Header("Capture Line")]
    public Sprite captureLineSprite;
    public Color captureLineColor = Color.yellow;
    public float captureLineWidth = 4f;

    [Header("Capture Distance Label")]
    public Vector2 captureLabelOffset = new Vector2(0f, -30f);
    public float captureLabelFontSize = 18f;
    public Color captureLabelColor = Color.white;

    public event Action<SpawnPoint> OnCaptureCreated;
    public event Action<SpawnPoint> OnCaptureTriggered;

    private SpawnPoint currentCaptureSpawn = null;
    private GameObject currentCaptureMarker = null;
    private RectTransform currentCaptureMarkerRT = null;
    private Image currentCaptureMarkerImage = null;
    private GameObject currentCaptureLineGO = null;
    private RectTransform currentCaptureLineRT = null;
    private Image currentCaptureLineImage = null;
    private TMP_Text currentCaptureLabel = null;
    private Coroutine captureRoutine = null;

    // ---------------------------
    // Chest
    // ---------------------------
    [Header("Chest Event")]
    public GameObject chestMarkerPrefab;
    public Sprite chestMarkerSprite;
    public Vector2 chestMarkerSize = new Vector2(32f, 32f);
    public Color chestMarkerColor = Color.white;
    public float chestSpawnIntervalSeconds = 420f;
    public float chestTriggerDistanceMeters = 8f;
    [Tooltip("<=0 ʱʹ�� playerMapController.realSideMeters / 2")]
    public double chestSpawnRangeHalfMeters = 0.0;
    public float chestMinSpawnDistance = 20f;

    [Header("Chest Line")]
    public Sprite chestLineSprite;
    public Color chestLineColor = Color.cyan;
    public float chestLineWidth = 4f;

    [Header("Chest Distance Label")]
    public Vector2 chestLabelOffset = new Vector2(0f, -30f);
    public float chestLabelFontSize = 18f;
    public Color chestLabelColor = Color.white;

    public event Action<SpawnPoint> OnChestCreated;
    public event Action<SpawnPoint> OnChestTriggered;

    private SpawnPoint currentChestSpawn = null;
    private GameObject currentChestMarker = null;
    private RectTransform currentChestMarkerRT = null;
    private Image currentChestMarkerImage = null;
    private GameObject currentChestLineGO = null;
    private RectTransform currentChestLineRT = null;
    private Image currentChestLineImage = null;
    private TMP_Text currentChestLabel = null;
    private Coroutine chestRoutine = null;

    // ---------------------------
    // Battle
    // ---------------------------
    [Header("Battle Event")]
    public GameObject battleMarkerPrefab;
    public Sprite battleMarkerSprite;
    public Vector2 battleMarkerSize = new Vector2(32f, 32f);
    public Color battleMarkerColor = Color.white;
    public float battleSpawnIntervalSeconds = 600f;
    public float battleTriggerDistanceMeters = 12f;
    [Tooltip("<=0 ʱʹ�� playerMapController.realSideMeters / 2")]
    public double battleSpawnRangeHalfMeters = 0.0;
    public float battleMinSpawnDistance = 20f;

    [Header("Battle Line")]
    public Sprite battleLineSprite;
    public Color battleLineColor = Color.red;
    public float battleLineWidth = 4f;

    [Header("Battle Distance Label")]
    public Vector2 battleLabelOffset = new Vector2(0f, -30f);
    public float battleLabelFontSize = 18f;
    public Color battleLabelColor = Color.white;

    public event Action<SpawnPoint> OnBattleCreated;
    public event Action<SpawnPoint> OnBattleTriggered;

    private SpawnPoint currentBattleSpawn = null;
    private GameObject currentBattleMarker = null;
    private RectTransform currentBattleMarkerRT = null;
    private Image currentBattleMarkerImage = null;
    private GameObject currentBattleLineGO = null;
    private RectTransform currentBattleLineRT = null;
    private Image currentBattleLineImage = null;
    private TMP_Text currentBattleLabel = null;
    private Coroutine battleRoutine = null;

    // ---------------------------
    // Runtime
    // ---------------------------
    private bool hasLocation = false;
    private double playerEast = 0.0;
    private double playerNorth = 0.0;
    private bool initialTripleSpawned = false;
    private Coroutine markerRetryRoutine = null;

    void OnEnable()
    {
        if (provider != null)
            provider.OnLocationUpdated += HandleLocationUpdate;

        if (autoStart)
            StartAllRoutines();

        if (markerRetryRoutine == null)
            markerRetryRoutine = StartCoroutine(MarkerRetryLoop());
    }

    void OnDisable()
    {
        if (provider != null)
            provider.OnLocationUpdated -= HandleLocationUpdate;

        StopAllRoutines();

        if (markerRetryRoutine != null)
        {
            StopCoroutine(markerRetryRoutine);
            markerRetryRoutine = null;
        }
    }

    void Start()
    {
        TryResolveReferences();
        TryBindMarkerRoot();
        TrySpawnInitialTripleIfNeeded();
    }

    void Update()
    {
        if (!hasLocation) return;

        UpdateCaptureTrigger();
        UpdateChestTrigger();
        UpdateBattleTrigger();
    }

    void LateUpdate()
    {
        if (!refreshVisualsEveryFrame) return;
        if (!hasLocation) return;

        RefreshCaptureVisual();
        RefreshChestVisual();
        RefreshBattleVisual();
    }

    private void TryResolveReferences()
    {
        if (playerMapController != null && playerMapController.mapTransform != null)
            mapTransform = playerMapController.mapTransform;
    }

    private void TryBindMarkerRoot()
    {
        if (!attachMarkerRootToMapTransform) return;
        if (preferTopCanvasForMarkers) return;
        if (markerRoot == null || mapTransform == null) return;

        if (markerRoot.parent != mapTransform)
        {
            markerRoot.SetParent(mapTransform, false);
            markerRoot.SetAsLastSibling();
            Log("[SpawnManager] markerRoot attached to mapTransform.");
        }
    }

    private void HandleLocationUpdate(double lat, double lon, double alt)
    {
        try
        {
            GeoUtils.LatLonToEastNorth(lat, lon, provider.initialLat, provider.initialLon, out double e, out double n);
            playerEast = e;
            playerNorth = n;
            hasLocation = true;

            TryResolveReferences();
            TryBindMarkerRoot();
            TrySpawnInitialTripleIfNeeded();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[SpawnManager] Geo conversion failed: " + ex.Message);
        }
    }

    private void TrySpawnInitialTripleIfNeeded()
    {
        if (!spawnInitialTripleOnSceneStart) return;
        if (initialTripleSpawned) return;
        if (!hasLocation) return;

        initialTripleSpawned = true;

        if (gpsStabilizeDelay > 0f)
            StartCoroutine(DelayedInitialSpawn());
        else
            CreateInitialTriple();
    }

    private void CreateInitialTriple()
    {
        TryCreateCaptureSpawn();
        TryCreateChestSpawn();
        TryCreateBattleSpawn();
        Log("[SpawnManager] Initial triple spawn created.");
    }

    private System.Collections.IEnumerator DelayedInitialSpawn()
    {
        yield return new WaitForSeconds(gpsStabilizeDelay);
        CreateInitialTriple();
    }

    // ---------------------------
    // Retry loop
    // ---------------------------
    private IEnumerator MarkerRetryLoop()
    {
        yield return new WaitForSeconds(Mathf.Min(0.5f, markerRetryInterval));

        while (true)
        {
            yield return new WaitForSeconds(markerRetryInterval);

            TryResolveReferences();
            TryBindMarkerRoot();

            if (currentCaptureSpawn != null && currentCaptureMarker == null)
            {
                Log("[SpawnManager] Retry recreate capture marker.");
                EnsureCaptureMarker();
                EnsureCaptureLine();
                RefreshCaptureVisual();
            }

            if (currentChestSpawn != null && currentChestMarker == null)
            {
                Log("[SpawnManager] Retry recreate chest marker.");
                EnsureChestMarker();
                EnsureChestLine();
                RefreshChestVisual();
            }

            if (currentBattleSpawn != null && currentBattleMarker == null)
            {
                Log("[SpawnManager] Retry recreate battle marker.");
                EnsureBattleMarker();
                EnsureBattleLine();
                RefreshBattleVisual();
            }
        }
    }

    // ---------------------------
    // Routines
    // ---------------------------
    public void StartAllRoutines()
    {
        if (captureRoutine == null) captureRoutine = StartCoroutine(CaptureLoop());
        if (chestRoutine == null) chestRoutine = StartCoroutine(ChestLoop());
        if (battleRoutine == null) battleRoutine = StartCoroutine(BattleLoop());
    }

    public void StopAllRoutines()
    {
        if (captureRoutine != null) { StopCoroutine(captureRoutine); captureRoutine = null; }
        if (chestRoutine != null) { StopCoroutine(chestRoutine); chestRoutine = null; }
        if (battleRoutine != null) { StopCoroutine(battleRoutine); battleRoutine = null; }
    }

    private IEnumerator CaptureLoop()
    {
        if (createOnStartIfHasLocation && hasLocation && !spawnInitialTripleOnSceneStart)
            TryCreateCaptureSpawn();

        while (true)
        {
            yield return new WaitForSeconds(captureSpawnIntervalSeconds);
            TryCreateCaptureSpawn();
        }
    }

    private IEnumerator ChestLoop()
    {
        if (createOnStartIfHasLocation && hasLocation && !spawnInitialTripleOnSceneStart)
            TryCreateChestSpawn();

        while (true)
        {
            yield return new WaitForSeconds(chestSpawnIntervalSeconds);
            TryCreateChestSpawn();
        }
    }

    private IEnumerator BattleLoop()
    {
        if (createOnStartIfHasLocation && hasLocation && !spawnInitialTripleOnSceneStart)
            TryCreateBattleSpawn();

        while (true)
        {
            yield return new WaitForSeconds(battleSpawnIntervalSeconds);
            TryCreateBattleSpawn();
        }
    }

    // ---------------------------
    // Trigger checks
    // ---------------------------
    private void UpdateCaptureTrigger()
    {
        if (currentCaptureSpawn == null || currentCaptureSpawn.triggered) return;

        double dx = playerEast - currentCaptureSpawn.east;
        double dy = playerNorth - currentCaptureSpawn.north;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist <= captureTriggerDistanceMeters)
        {
            currentCaptureSpawn.triggered = true;
            currentCaptureSpawn.triggerTime = Time.time;

            OnCaptureTriggered?.Invoke(currentCaptureSpawn);
            OnSpawnTriggered?.Invoke(currentCaptureSpawn);
            Log($"[SpawnManager] Capture triggered (dist={dist:F2}m)");
        }
    }

    private void UpdateChestTrigger()
    {
        if (currentChestSpawn == null || currentChestSpawn.triggered) return;

        double dx = playerEast - currentChestSpawn.east;
        double dy = playerNorth - currentChestSpawn.north;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist <= chestTriggerDistanceMeters)
        {
            currentChestSpawn.triggered = true;
            currentChestSpawn.triggerTime = Time.time;

            OnChestTriggered?.Invoke(currentChestSpawn);
            OnSpawnTriggered?.Invoke(currentChestSpawn);
            Log($"[SpawnManager] Chest triggered (dist={dist:F2}m)");
        }
    }

    private void UpdateBattleTrigger()
    {
        if (currentBattleSpawn == null || currentBattleSpawn.triggered) return;

        double dx = playerEast - currentBattleSpawn.east;
        double dy = playerNorth - currentBattleSpawn.north;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist <= battleTriggerDistanceMeters)
        {
            currentBattleSpawn.triggered = true;
            currentBattleSpawn.triggerTime = Time.time;

            OnBattleTriggered?.Invoke(currentBattleSpawn);
            OnSpawnTriggered?.Invoke(currentBattleSpawn);
            Log($"[SpawnManager] Battle triggered (dist={dist:F2}m)");
        }
    }

    // ---------------------------
    // Create spawns
    // ---------------------------

    private void GetRandomOffset(double halfRange, float minDist, out double rx, out double ry)
    {
        const int maxRetries = 20;
        float minSq = minDist * minDist;
        for (int i = 0; i < maxRetries; i++)
        {
            rx = UnityEngine.Random.Range((float)-halfRange, (float)halfRange);
            ry = UnityEngine.Random.Range((float)-halfRange, (float)halfRange);
            if (rx * rx + ry * ry >= minSq) return;
        }
        // 兜底：随机角度 + 最小距离
        float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        rx = Mathf.Cos(angle) * minDist;
        ry = Mathf.Sin(angle) * minDist;
    }

    public void TryCreateCaptureSpawn()
    {
        if (!hasLocation)
        {
            Debug.LogWarning("[SpawnManager] TryCreateCaptureSpawn: No location yet.");
            return;
        }

        double halfRange = captureSpawnRangeHalfMeters;
        if (halfRange <= 0.0 && playerMapController != null)
            halfRange = playerMapController.realSideMeters / 2.0;

        if (halfRange <= 0.0)
        {
            Debug.LogWarning("[SpawnManager] captureSpawnRangeHalfMeters not configured.");
            return;
        }

        GetRandomOffset(halfRange, captureMinSpawnDistance, out double rx, out double ry);

        currentCaptureSpawn = new SpawnPoint
        {
            east = playerEast + rx,
            north = playerNorth + ry,
            spawnTime = Time.time,
            triggered = false
        };

        Log($"[SpawnManager] Created CAPTURE at ENU ({currentCaptureSpawn.east:F2}, {currentCaptureSpawn.north:F2})");
        OnCaptureCreated?.Invoke(currentCaptureSpawn);
        OnSpawnCreated?.Invoke(currentCaptureSpawn);

        EnsureCaptureMarker();
        EnsureCaptureLine();
        RefreshCaptureVisual();
    }

    public void TryCreateChestSpawn()
    {
        if (!hasLocation)
        {
            Debug.LogWarning("[SpawnManager] TryCreateChestSpawn: No location yet.");
            return;
        }

        double halfRange = chestSpawnRangeHalfMeters;
        if (halfRange <= 0.0 && playerMapController != null)
            halfRange = playerMapController.realSideMeters / 2.0;

        if (halfRange <= 0.0)
        {
            Debug.LogWarning("[SpawnManager] chestSpawnRangeHalfMeters not configured.");
            return;
        }

        GetRandomOffset(halfRange, chestMinSpawnDistance, out double rx, out double ry);

        currentChestSpawn = new SpawnPoint
        {
            east = playerEast + rx,
            north = playerNorth + ry,
            spawnTime = Time.time,
            triggered = false
        };

        Log($"[SpawnManager] Created CHEST at ENU ({currentChestSpawn.east:F2}, {currentChestSpawn.north:F2})");
        OnChestCreated?.Invoke(currentChestSpawn);

        EnsureChestMarker();
        EnsureChestLine();
        RefreshChestVisual();
    }

    public void TryCreateBattleSpawn()
    {
        if (!hasLocation)
        {
            Debug.LogWarning("[SpawnManager] TryCreateBattleSpawn: No location yet.");
            return;
        }

        double halfRange = battleSpawnRangeHalfMeters;
        if (halfRange <= 0.0 && playerMapController != null)
            halfRange = playerMapController.realSideMeters / 2.0;

        if (halfRange <= 0.0)
        {
            Debug.LogWarning("[SpawnManager] battleSpawnRangeHalfMeters not configured.");
            return;
        }

        GetRandomOffset(halfRange, battleMinSpawnDistance, out double rx, out double ry);

        currentBattleSpawn = new SpawnPoint
        {
            east = playerEast + rx,
            north = playerNorth + ry,
            spawnTime = Time.time,
            triggered = false
        };

        Log($"[SpawnManager] Created BATTLE at ENU ({currentBattleSpawn.east:F2}, {currentBattleSpawn.north:F2})");
        OnBattleCreated?.Invoke(currentBattleSpawn);

        EnsureBattleMarker();
        EnsureBattleLine();
        RefreshBattleVisual();
    }

    // ---------------------------
    // Consume
    // ---------------------------
    public void ConsumeCurrentCaptureSpawn()
    {
        if (currentCaptureSpawn == null) return;
        currentCaptureSpawn = null;
        RemoveCaptureMarkerAndLine();
    }

    public void ConsumeCurrentChestSpawn()
    {
        if (currentChestSpawn == null) return;
        currentChestSpawn = null;
        RemoveChestMarkerAndLine();
    }

    public void ConsumeCurrentBattleSpawn()
    {
        if (currentBattleSpawn == null) return;
        currentBattleSpawn = null;
        RemoveBattleMarkerAndLine();
    }

    // ---------------------------
    // Visual refresh
    // ---------------------------
    private void RefreshCaptureVisual()
    {
        if (currentCaptureSpawn == null) return;

        EnsureCaptureMarker();
        EnsureCaptureLine();

        if (currentCaptureMarkerRT != null)
            currentCaptureMarkerRT.anchoredPosition3D = ComputeSpawnAnchoredPositionInParent(currentCaptureSpawn, currentCaptureMarkerRT.parent as RectTransform);

        if (currentCaptureMarkerRT == null || currentCaptureLineRT == null) return;

        Vector3 playerLinePos = GetPlayerLineSpacePosition();
        Vector3 markerLinePos = GetMarkerLineSpacePosition(currentCaptureMarkerRT);

        UpdateLineBetweenPoints(currentCaptureLineRT, currentCaptureLineImage, playerLinePos, markerLinePos, captureLineColor, captureLineWidth);
        UpdateDistanceLabel(currentCaptureLabel, currentCaptureSpawn);
    }

    private void RefreshChestVisual()
    {
        if (currentChestSpawn == null) return;

        EnsureChestMarker();
        EnsureChestLine();

        if (currentChestMarkerRT != null)
            currentChestMarkerRT.anchoredPosition3D = ComputeSpawnAnchoredPositionInParent(currentChestSpawn, currentChestMarkerRT.parent as RectTransform);

        if (currentChestMarkerRT == null || currentChestLineRT == null) return;

        Vector3 playerLinePos = GetPlayerLineSpacePosition();
        Vector3 markerLinePos = GetMarkerLineSpacePosition(currentChestMarkerRT);

        UpdateLineBetweenPoints(currentChestLineRT, currentChestLineImage, playerLinePos, markerLinePos, chestLineColor, chestLineWidth);
        UpdateDistanceLabel(currentChestLabel, currentChestSpawn);
    }

    private void RefreshBattleVisual()
    {
        if (currentBattleSpawn == null) return;

        EnsureBattleMarker();
        EnsureBattleLine();

        if (currentBattleMarkerRT != null)
            currentBattleMarkerRT.anchoredPosition3D = ComputeSpawnAnchoredPositionInParent(currentBattleSpawn, currentBattleMarkerRT.parent as RectTransform);

        if (currentBattleMarkerRT == null || currentBattleLineRT == null) return;

        Vector3 playerLinePos = GetPlayerLineSpacePosition();
        Vector3 markerLinePos = GetMarkerLineSpacePosition(currentBattleMarkerRT);

        UpdateLineBetweenPoints(currentBattleLineRT, currentBattleLineImage, playerLinePos, markerLinePos, battleLineColor, battleLineWidth);
        UpdateDistanceLabel(currentBattleLabel, currentBattleSpawn);
    }

    // ---------------------------
    // Marker setup
    // ---------------------------
    private void EnsureCaptureMarker()
    {
        if (currentCaptureMarker != null) return;

        var parent = GetMarkerParent();
        if (parent == null)
        {
            Debug.LogWarning("[SpawnManager] Capture marker parent is null.");
            return;
        }

        currentCaptureMarker = CreateMarkerObject("SpawnMarker_Capture", parent, captureMarkerPrefab, captureMarkerSprite, captureMarkerSize, captureMarkerColor);
        currentCaptureMarkerRT = currentCaptureMarker.GetComponent<RectTransform>();
        currentCaptureMarkerImage = currentCaptureMarker.GetComponent<Image>();

        EnsureCaptureLabel();
    }

    private void EnsureChestMarker()
    {
        if (currentChestMarker != null) return;

        var parent = GetMarkerParent();
        if (parent == null)
        {
            Debug.LogWarning("[SpawnManager] Chest marker parent is null.");
            return;
        }

        currentChestMarker = CreateMarkerObject("SpawnMarker_Chest", parent, chestMarkerPrefab, chestMarkerSprite, chestMarkerSize, chestMarkerColor);
        currentChestMarkerRT = currentChestMarker.GetComponent<RectTransform>();
        currentChestMarkerImage = currentChestMarker.GetComponent<Image>();

        EnsureChestLabel();
    }

    private void EnsureBattleMarker()
    {
        if (currentBattleMarker != null) return;

        var parent = GetMarkerParent();
        if (parent == null)
        {
            Debug.LogWarning("[SpawnManager] Battle marker parent is null.");
            return;
        }

        currentBattleMarker = CreateMarkerObject("SpawnMarker_Battle", parent, battleMarkerPrefab, battleMarkerSprite, battleMarkerSize, battleMarkerColor);
        currentBattleMarkerRT = currentBattleMarker.GetComponent<RectTransform>();
        currentBattleMarkerImage = currentBattleMarker.GetComponent<Image>();

        EnsureBattleLabel();
    }

    private RectTransform GetMarkerParent()
    {
        if (preferTopCanvasForMarkers)
        {
            Canvas topCanvas = GetTopCanvas();
            if (topCanvas != null)
                return topCanvas.transform as RectTransform;
        }

        if (markerRoot != null) return markerRoot;
        if (mapTransform != null) return mapTransform as RectTransform;
        return null;
    }

    private Canvas GetTopCanvas()
    {
        if (markerRoot != null)
        {
            Canvas c = markerRoot.GetComponentInParent<Canvas>();
            if (c != null) return c.rootCanvas;
        }

        if (lineRoot != null)
        {
            Canvas c = lineRoot.GetComponentInParent<Canvas>();
            if (c != null) return c.rootCanvas;
        }

        Canvas any = FindObjectOfType<Canvas>();
        if (any != null) return any.rootCanvas;

        return null;
    }

    private GameObject CreateMarkerObject(
        string objectName,
        RectTransform parent,
        GameObject prefab,
        Sprite fallbackSprite,
        Vector2 size,
        Color tint)
    {
        GameObject go;

        if (prefab != null)
        {
            go = Instantiate(prefab, parent, false);
            go.name = objectName;
        }
        else
        {
            go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
        }

        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.sizeDelta = size;

        var img = go.GetComponent<Image>();
        if (img == null) img = go.AddComponent<Image>();

        if (img.sprite == null)
            img.sprite = fallbackSprite != null ? fallbackSprite : GetBuiltinUISprite();

        img.color = tint;
        img.raycastTarget = false;
        img.type = Image.Type.Simple;

        rt.SetAsLastSibling();

        Log($"[SpawnManager] CreateMarkerObject -> {objectName}, parent={parent.name}");
        return go;
    }

    private void EnsureCaptureLabel()
    {
        EnsureDistanceLabel(ref currentCaptureLabel, currentCaptureMarkerRT, captureLabelFontSize, captureLabelColor, captureLabelOffset, "DistLabel_Capture");
    }

    private void EnsureChestLabel()
    {
        EnsureDistanceLabel(ref currentChestLabel, currentChestMarkerRT, chestLabelFontSize, chestLabelColor, chestLabelOffset, "DistLabel_Chest");
    }

    private void EnsureBattleLabel()
    {
        EnsureDistanceLabel(ref currentBattleLabel, currentBattleMarkerRT, battleLabelFontSize, battleLabelColor, battleLabelOffset, "DistLabel_Battle");
    }

    private void EnsureDistanceLabel(ref TMP_Text label, RectTransform markerRT, float fontSize, Color color, Vector2 offset, string name)
    {
        if (label != null || markerRT == null) return;

        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(markerRT, false);
        label = go.AddComponent<TextMeshProUGUI>();
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = offset;
        rt.sizeDelta = new Vector2(120f, 30f);
    }

    private void UpdateDistanceLabel(TMP_Text label, SpawnPoint sp)
    {
        if (label == null || sp == null) return;

        double dx = playerEast - sp.east;
        double dy = playerNorth - sp.north;
        double dist = System.Math.Sqrt(dx * dx + dy * dy);

        if (sp.triggered)
            label.text = "";
        else if (dist < 1000.0)
            label.text = $"{dist:F0} m";
        else
            label.text = $"{dist / 1000.0:F1} km";
    }

    private void RemoveCaptureMarkerAndLine()
    {
        if (currentCaptureMarker != null) { Destroy(currentCaptureMarker); currentCaptureMarker = null; currentCaptureMarkerRT = null; currentCaptureMarkerImage = null; currentCaptureLabel = null; }
        if (currentCaptureLineGO != null) { Destroy(currentCaptureLineGO); currentCaptureLineGO = null; currentCaptureLineRT = null; currentCaptureLineImage = null; }
    }

    private void RemoveChestMarkerAndLine()
    {
        if (currentChestMarker != null) { Destroy(currentChestMarker); currentChestMarker = null; currentChestMarkerRT = null; currentChestMarkerImage = null; currentChestLabel = null; }
        if (currentChestLineGO != null) { Destroy(currentChestLineGO); currentChestLineGO = null; currentChestLineRT = null; currentChestLineImage = null; }
    }

    private void RemoveBattleMarkerAndLine()
    {
        if (currentBattleMarker != null) { Destroy(currentBattleMarker); currentBattleMarker = null; currentBattleMarkerRT = null; currentBattleMarkerImage = null; currentBattleLabel = null; }
        if (currentBattleLineGO != null) { Destroy(currentBattleLineGO); currentBattleLineGO = null; currentBattleLineRT = null; currentBattleLineImage = null; }
    }

    // ---------------------------
    // Line setup
    // ---------------------------
    private void EnsureCaptureLine()
    {
        if (currentCaptureLineGO != null) return;
        if (lineRoot == null)
        {
            Debug.LogWarning("[SpawnManager] lineRoot is null.");
            return;
        }

        currentCaptureLineGO = CreateLineObject("Line_Capture", lineRoot, captureLineSprite, captureLineColor, captureLineWidth);
        currentCaptureLineRT = currentCaptureLineGO.GetComponent<RectTransform>();
        currentCaptureLineImage = currentCaptureLineGO.GetComponent<Image>();
    }

    private void EnsureChestLine()
    {
        if (currentChestLineGO != null) return;
        if (lineRoot == null)
        {
            Debug.LogWarning("[SpawnManager] lineRoot is null.");
            return;
        }

        currentChestLineGO = CreateLineObject("Line_Chest", lineRoot, chestLineSprite, chestLineColor, chestLineWidth);
        currentChestLineRT = currentChestLineGO.GetComponent<RectTransform>();
        currentChestLineImage = currentChestLineGO.GetComponent<Image>();
    }

    private void EnsureBattleLine()
    {
        if (currentBattleLineGO != null) return;
        if (lineRoot == null)
        {
            Debug.LogWarning("[SpawnManager] lineRoot is null.");
            return;
        }

        currentBattleLineGO = CreateLineObject("Line_Battle", lineRoot, battleLineSprite, battleLineColor, battleLineWidth);
        currentBattleLineRT = currentBattleLineGO.GetComponent<RectTransform>();
        currentBattleLineImage = currentBattleLineGO.GetComponent<Image>();
    }

    private GameObject CreateLineObject(
        string objectName,
        RectTransform parent,
        Sprite lineSprite,
        Color lineColor,
        float lineWidth)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.sizeDelta = new Vector2(10f, Mathf.Max(1f, lineWidth));

        var img = go.GetComponent<Image>();
        img.sprite = lineSprite != null ? lineSprite : GetBuiltinUISprite();
        img.color = lineColor;
        img.raycastTarget = false;
        img.type = Image.Type.Simple;

        return go;
    }

    private void UpdateLineBetweenPoints(
        RectTransform lineRT,
        Image lineImage,
        Vector3 startPos,
        Vector3 endPos,
        Color lineColor,
        float lineWidth)
    {
        if (lineRT == null || lineImage == null) return;

        Vector3 delta = endPos - startPos;
        float length = delta.magnitude;

        if (length < 0.001f)
        {
            lineRT.gameObject.SetActive(false);
            return;
        }

        lineRT.gameObject.SetActive(true);

        Vector3 mid = (startPos + endPos) * 0.5f;
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

        lineRT.anchorMin = new Vector2(0.5f, 0.5f);
        lineRT.anchorMax = new Vector2(0.5f, 0.5f);
        lineRT.pivot = new Vector2(0.5f, 0.5f);
        lineRT.anchoredPosition3D = mid;
        lineRT.sizeDelta = new Vector2(length, Mathf.Max(1f, lineWidth));
        lineRT.localRotation = Quaternion.Euler(0f, 0f, angle);
        lineImage.color = lineColor;
    }

    // ---------------------------
    // Position helpers
    // ---------------------------
    private Vector3 GetPlayerLineSpacePosition()
    {
        if (playerIconTransform == null || lineRoot == null)
            return Vector3.zero;

        return lineRoot.InverseTransformPoint(playerIconTransform.position);
    }

    private Vector3 GetMarkerLineSpacePosition(RectTransform markerRT)
    {
        if (markerRT == null || lineRoot == null)
            return Vector3.zero;

        return lineRoot.InverseTransformPoint(markerRT.position);
    }

    private Vector3 ComputeSpawnAnchoredPositionInParent(SpawnPoint sp, RectTransform targetParent)
    {
        if (sp == null || targetParent == null)
            return Vector3.zero;

        Vector3 localOnMap = ComputeSpawnMapLocalPosition(sp);

        // 用地图容器做坐标转换，找不到则处理 marker 在玩家图标层级下的情况
        RectTransform mapRoot = mapTransform != null ? mapTransform.parent as RectTransform : null;

        if (mapRoot != null)
        {
            Vector3 worldPos = mapRoot.TransformPoint(localOnMap);
            return targetParent.InverseTransformPoint(worldPos);
        }

        // mapTransform 无父节点，且 targetParent 是 mapTransform 的子节点（TryBindMarkerRoot 挂载）
        // → 需要减去玩家位移来保持 Marker 在地图上的固定位置
        if (TargetIsChildOfMapTransform(targetParent))
        {
            Vector3 playerPx = mapTransform.localPosition;
            return new Vector3(localOnMap.x - playerPx.x, localOnMap.y - playerPx.y, 0f);
        }

        return localOnMap;
    }

    private bool TargetIsChildOfMapTransform(Transform t)
    {
        while (t != null)
        {
            if (t == mapTransform) return true;
            t = t.parent;
        }
        return false;
    }

    private Vector3 ComputeSpawnMapLocalPosition(SpawnPoint sp)
    {
        if (provider == null || playerMapController == null)
            return Vector3.zero;

        double logicalRange = playerMapController.logicalRange;
        double logicalHalf = logicalRange / 2.0;

        // 与玩家视觉一致的像素比例：pixelPerLogical = mapHalfSize / logicalHalf
        double pxPerLogical = (double)playerMapController.mapHalfSize / logicalHalf;

        double logicalX, logicalY;

        if (playerMapController.useIndependentXYScaling)
        {
            logicalX = sp.east / playerMapController.GetMetersPerLogicalUnitX();
            logicalY = sp.north / playerMapController.GetMetersPerLogicalUnitY();
        }
        else
        {
            double metersPerLogicalUnit = GeoUtils.ComputeMetersPerLogicalUnit(
                playerMapController.realSideMeters, logicalRange);

            GeoUtils.EastNorthToLatLon(sp.east, sp.north, provider.initialLat, provider.initialLon,
                out double lat, out double lon);
            GeoUtils.LatLonToLogical(lat, lon, provider.initialLat, provider.initialLon,
                metersPerLogicalUnit, out logicalX, out logicalY);
        }

        GeoUtils.LogicalToTileIndices(
            logicalX, logicalY,
            logicalHalf, logicalRange,
            out int tileX, out int tileY,
            out double localLogicalX, out double localLogicalY);

        float px = (float)(localLogicalX * pxPerLogical);
        float py = (float)(localLogicalY * pxPerLogical);

        return new Vector3(px, py, 0f);
    }

    private Sprite GetBuiltinUISprite()
    {
        return Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
    }

    private void Log(string msg)
    {
        if (debugLogs) Debug.Log(msg);
    }

    // ---------------------------
    // External subscribe helpers
    // ---------------------------
    public void RegisterOnCaptureTriggered(Action<SpawnPoint> cb) => OnCaptureTriggered += cb;
    public void RegisterOnChestTriggered(Action<SpawnPoint> cb) => OnChestTriggered += cb;
    public void RegisterOnBattleTriggered(Action<SpawnPoint> cb) => OnBattleTriggered += cb;
}