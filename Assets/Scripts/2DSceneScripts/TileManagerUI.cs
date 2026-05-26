using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// TileManagerUI: ¼ò½à°æ£¨¼æÈÝ MapTileUI / TileAutoFit£©
/// ¡ª Maintains a 3x3 active tile grid around center tile.
/// - Layout is computed in PIXELS; MapTileUI converts pixels -> UI units (sizeDelta/localPosition)
/// - Two sizing modes: auto from PlayerMapController mapping, or manual masterSizePixels+aspect
/// 
/// Safety changes:
/// - Avoid creating GameObjects (Instantiate) when running inside the Editor but not in Play mode.
/// - OnValidate only does lightweight updates and will not call UpdateTileLayout in edit mode.
/// </summary>
public class TileManagerUI : MonoBehaviour
{
    public RectTransform mapRoot;           // parent for tiles (UI)
    public GameObject tilePrefab;           // prefab must contain MapTileUI (and optionally TileAutoFit)
    public Texture baseTileTexture;         // optional fallback texture

    [Header("Logical")]
    [Tooltip("How many logical units one tile covers (legacy compatibility).")]
    public double logicalRange = 6.0;

    [Header("Tile size control")]
    [Tooltip("If true, derive one axis from PlayerMapController mapping so logical->pixel stays consistent.")]
    public bool autoSizeFromMap = true;
    public PlayerMapController playerMapController;

    [Tooltip("tileAspect = width / height")]
    public float tileAspect = 0.67f;

    public enum MasterDim { Width, Height }
    public MasterDim masterDimension = MasterDim.Width;

    [Tooltip("When autoSizeFromMap=false, this explicit master length in PIXELS (width if MasterDim=Width).")]
    public float masterSizePixels = 1500f;

    [Tooltip("Spacing in PIXELS between tiles (0 for seamless). Negative allows slight overlap.")]
    public float spacingPixels = 0f;

    // pooling & active
    Dictionary<Vector2Int, MapTileUI> activeTiles = new Dictionary<Vector2Int, MapTileUI>();
    Queue<MapTileUI> pool = new Queue<MapTileUI>();

    Vector2Int currentCenter = new Vector2Int(int.MinValue, int.MinValue);

    // computed pixel sizes (properties)
    float tileWidthPx => _tileWidthPx;
    float tileHeightPx => _tileHeightPx;
    float _tileWidthPx = 256f;
    float _tileHeightPx = 256f;

    void Awake()
    {
        if (logicalRange <= 0) logicalRange = 6.0;
        if (mapRoot == null)
            Debug.LogWarning("[TileManagerUI] mapRoot not assigned.");
        if (tilePrefab == null)
            Debug.LogWarning("[TileManagerUI] tilePrefab not assigned.");
        if (playerMapController == null && autoSizeFromMap)
            playerMapController = FindObjectOfType<PlayerMapController>();
    }

    void OnValidate()
    {
        if (tileAspect <= 0.0001f) tileAspect = 0.67f;
        if (masterSizePixels <= 1f) masterSizePixels = 150f;

        // recalculates derived sizes (pure calculation, safe)
        ComputeTilePixelSizes();

#if UNITY_EDITOR
        // In editor (not playing) -> do a safe update of existing children (no instantiate)
        if (!Application.isPlaying)
        {
            TryUpdateExistingTilesInEditor();
            return;
        }
#endif

        // Only in Play mode we call the full layout (may instantiate)
        UpdateTileLayout();
    }

    /// <summary>
    /// Public API used by PlayerMapController
    /// </summary>
    public void UpdateCenterFromLogical(double logicalX, double logicalY, int tileX, int tileY)
    {
        Vector2Int newCenter = new Vector2Int(tileX, tileY);
        if (newCenter == currentCenter && activeTiles.Count > 0)
        {
            // Re-apply positions/sizes in case inspector changed
            ComputeTilePixelSizes();
            UpdateTilePositions(tileX, tileY);
            return;
        }

        currentCenter = newCenter;
        ComputeTilePixelSizes();
        UpdateTileLayout();
    }

    // Compute _tileWidthPx / _tileHeightPx according to settings
    void ComputeTilePixelSizes()
    {
        if (autoSizeFromMap && playerMapController != null)
        {
            // pixelsPerLogical = mapHalfSize / logicalHalf
            double pixelsPerLogical = (double)playerMapController.mapHalfSize / playerMapController.logicalHalf;
            double basePx = pixelsPerLogical * logicalRange; // base pixel length representing one tile if square

            if (masterDimension == MasterDim.Width)
            {
                _tileWidthPx = (float)basePx;
                _tileHeightPx = Mathf.Max(1f, (float)(basePx / tileAspect));
            }
            else
            {
                _tileHeightPx = (float)basePx;
                _tileWidthPx = Mathf.Max(1f, (float)(basePx * tileAspect));
            }
        }
        else
        {
            // manual masterSizePixels + aspect
            if (masterDimension == MasterDim.Width)
            {
                _tileWidthPx = Mathf.Max(1f, masterSizePixels);
                _tileHeightPx = Mathf.Max(1f, masterSizePixels / tileAspect);
            }
            else
            {
                _tileHeightPx = Mathf.Max(1f, masterSizePixels);
                _tileWidthPx = Mathf.Max(1f, masterSizePixels * tileAspect);
            }
        }
    }

    // Create/recycle to ensure 3x3 around currentCenter
    void UpdateTileLayout()
    {
        if (mapRoot == null || tilePrefab == null) return;

#if UNITY_EDITOR
        // Safety: do not alter scene structure or Instantiate when in Editor and not playing.
        if (!Application.isPlaying) return;
#endif

        HashSet<Vector2Int> needed = new HashSet<Vector2Int>();
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                needed.Add(new Vector2Int(currentCenter.x + dx, currentCenter.y + dy));

        // recycle extras
        var toRemove = new List<Vector2Int>();
        foreach (var kv in activeTiles)
            if (!needed.Contains(kv.Key))
                toRemove.Add(kv.Key);
        foreach (var k in toRemove)
            RecycleTile(k);

        // create missing
        foreach (var idx in needed)
            if (!activeTiles.ContainsKey(idx))
                CreateTile(idx);

        // apply layout
        UpdateTilePositions(currentCenter.x, currentCenter.y);
    }

    void CreateTile(Vector2Int idx)
    {
#if UNITY_EDITOR
        // If we are in the editor and not playing, DO NOT Instantiate - it's unsafe inside OnValidate/CheckConsistency.
        if (!Application.isPlaying)
        {
            // In edit mode, we avoid creating new tiles. If you need editor previews, use an explicit preview workflow.
            // Early return prevents modifying scene hierarchy during editor callbacks.
            return;
        }
#endif

        MapTileUI t = null;
        if (pool.Count > 0)
        {
            t = pool.Dequeue();
            t.gameObject.SetActive(true);
        }
        else
        {
            var go = Instantiate(tilePrefab, mapRoot, false);
            t = go.GetComponent<MapTileUI>();
            if (t == null)
                t = go.AddComponent<MapTileUI>();
        }

        t.SetTileIndex(idx);
        if (baseTileTexture != null) t.SetTexture(baseTileTexture);
        // apply size in pixels immediately
        t.SetSizePixels(new Vector2(tileWidthPx, tileHeightPx));
        // if TileAutoFit present and controlled, also notify it (optional)
        var taf = t.GetComponent<TileAutoFit>();
        if (taf != null && taf.controlledByManager)
            taf.ApplySizePixels(tileWidthPx, tileHeightPx);

        activeTiles.Add(idx, t);
    }

    void RecycleTile(Vector2Int idx)
    {
        if (!activeTiles.TryGetValue(idx, out var t)) return;
        activeTiles.Remove(idx);
        t.gameObject.SetActive(false);
        pool.Enqueue(t);
    }

    void UpdateTilePositions(int centerX, int centerY)
    {
        if (mapRoot == null) return;

        // stride per tile step (pixels) includes spacing
        double strideX = tileWidthPx + spacingPixels;
        double strideY = tileHeightPx + spacingPixels;

        foreach (var kv in activeTiles)
        {
            var idx = kv.Key;
            var tile = kv.Value;

            int dx = idx.x - centerX;
            int dy = idx.y - centerY;

            float px = (float)(dx * strideX);
            float py = (float)(dy * strideY);

            tile.SetLocalPositionPixels(new Vector2(px, py));
            // ensure size is current (in case inspector changed)
            tile.SetSizePixels(new Vector2(tileWidthPx, tileHeightPx));
            var taf = tile.GetComponent<TileAutoFit>();
            if (taf != null && taf.controlledByManager)
                taf.ApplySizePixels(tileWidthPx, tileHeightPx);
        }
    }

    // optional utility
    public void ClearAll()
    {
        var keys = new List<Vector2Int>(activeTiles.Keys);
        foreach (var k in keys) RecycleTile(k);
    }

#if UNITY_EDITOR
    /// <summary>
    /// Editor-only: attempt to update existing MapTileUI children (size/texture/optional EditorRefresh) without creating new GameObjects.
    /// This avoids Instantiate/SendMessage during OnValidate.
    /// </summary>
    private void TryUpdateExistingTilesInEditor()
    {
        if (mapRoot == null) return;

        for (int i = 0; i < mapRoot.childCount; i++)
        {
            var child = mapRoot.GetChild(i);
            if (child == null) continue;
            var t = child.GetComponent<MapTileUI>();
            if (t == null) continue;

            // apply size if available
            try
            {
                t.SetSizePixels(new Vector2(tileWidthPx, tileHeightPx));
                if (baseTileTexture != null) t.SetTexture(baseTileTexture);
            }
            catch
            {
                // ignore any editor-time exceptions to keep OnValidate safe
            }

            // If the MapTileUI provides a custom editor refresh method, call it via reflection (optional)
            var mi = t.GetType().GetMethod("EditorRefresh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (mi != null)
            {
                try { mi.Invoke(t, null); }
                catch { /* ignore editor refresh exceptions */ }
            }
        }
    }
#endif
}