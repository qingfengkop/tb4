using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// TileAutoFit: 简洁版
/// - 当 controlledByManager = true 时，外部通过 ApplySizePixels(widthPx,heightPx) 下发像素尺寸，组件只做像素->UI 单位转换并应用到 RectTransform。
/// - 当 controlledByManager = false 时，会根据 sizeMode/fixedPixelSize/native sprite 等自行计算尺寸并应用（用于 prefab 预览或独立使用）。
/// - 保留少量设置（fixed/native/logical），足够在不由管理器控制时预览尺寸。
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class TileAutoFit : MonoBehaviour
{
    public enum SizeMode { Logical, NativePixels, FixedPixels }

    [Header("References (optional)")]
    public PlayerMapController playerMapController;
    public Canvas parentCanvas;

    [Header("Control")]
    [Tooltip("如果 true 则由 TileManager（或其它管理器）驱动尺寸；组件仅应用传入像素值")]
    public bool controlledByManager = true;

    [Header("Size when NOT controlled")]
    public SizeMode sizeMode = SizeMode.Logical;
    public Vector2 fixedPixelSize = new Vector2(512f, 512f);
    public float pixelScale = 1f;
    public bool keepAspect = true;
    public float maxPixelSize = 0f;

    [Header("Debug")]
    public bool debugLog = false;

    // runtime
    RectTransform rt;
    Image img;
    RawImage rawImg;

    // last applied (pixels)
    public float lastAppliedWidthPx { get; private set; }
    public float lastAppliedHeightPx { get; private set; }

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        img = GetComponent<Image>();
        rawImg = GetComponent<RawImage>();
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
        if (playerMapController == null) playerMapController = FindObjectOfType<PlayerMapController>();
    }

    void OnValidate()
    {
        if (!Application.isPlaying)
        {
            // preview apply if not managed
            if (!controlledByManager)
                UpdateVisuals();
        }
    }

    void OnEnable()
    {
        if (!controlledByManager)
            UpdateVisuals();
    }

    /// <summary>
    /// 管理器调用：以像素为单位下发最终尺寸（widthPx, heightPx）。
    /// 组件把像素转换为 UI 单位并应用到 RectTransform。
    /// </summary>
    public void ApplySizePixels(float widthPx, float heightPx)
    {
        if (rt == null) rt = GetComponent<RectTransform>();
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
        float scale = parentCanvas != null ? parentCanvas.scaleFactor : 1f;
        rt.sizeDelta = new Vector2(widthPx / scale, heightPx / scale);
        lastAppliedWidthPx = widthPx;
        lastAppliedHeightPx = heightPx;

        if (debugLog)
            Debug.Log($"[TileAutoFit] ApplySizePixels -> Wpx={widthPx:F1} Hpx={heightPx:F1} scale={scale:F2} sizeDelta={rt.sizeDelta}");
    }

    /// <summary>
    /// 组件自主计算并应用（仅在 controlledByManager=false 时有效）
    /// </summary>
    public void UpdateVisuals()
    {
        if (controlledByManager) return; // 管理器驱动时不自动计算

        if (rt == null) rt = GetComponent<RectTransform>();
        if (img == null) img = GetComponent<Image>();
        if (rawImg == null) rawImg = GetComponent<RawImage>();
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();

        float spriteAspect = 1f;
        if (img != null && img.sprite != null && img.sprite.rect.height > 0f)
            spriteAspect = img.sprite.rect.width / img.sprite.rect.height;
        else if (rawImg != null && rawImg.texture != null)
            spriteAspect = (float)rawImg.texture.width / Mathf.Max(1f, (float)rawImg.texture.height);

        double pixelsPerLogical = 0.0;
        double logicalRange = 0.0;
        if (playerMapController != null)
        {
            pixelsPerLogical = (double)playerMapController.mapHalfSize / playerMapController.logicalHalf;
            logicalRange = playerMapController.logicalRange;
        }

        float tileHeightPx = 0f;
        float tileWidthPx = 0f;

        if (sizeMode == SizeMode.FixedPixels)
        {
            tileWidthPx = fixedPixelSize.x;
            tileHeightPx = fixedPixelSize.y;
            if (keepAspect)
                tileWidthPx = tileHeightPx * spriteAspect;
        }
        else if (sizeMode == SizeMode.NativePixels)
        {
            if (img != null && img.sprite != null && img.sprite.rect.height > 0f)
                tileHeightPx = img.sprite.rect.height * pixelScale;
            else if (rawImg != null && rawImg.texture != null)
                tileHeightPx = rawImg.texture.height * pixelScale;
            else
                tileHeightPx = (float)(logicalRange * pixelsPerLogical) * pixelScale;

            tileWidthPx = tileHeightPx * spriteAspect;
        }
        else // Logical
        {
            if (pixelsPerLogical > 0.0)
                tileHeightPx = (float)(logicalRange * pixelsPerLogical) * pixelScale;
            else
                tileHeightPx = fixedPixelSize.y;

            tileWidthPx = tileHeightPx * spriteAspect;
        }

        if (maxPixelSize > 0f)
        {
            tileHeightPx = Mathf.Min(tileHeightPx, maxPixelSize);
            tileWidthPx = Mathf.Min(tileWidthPx, maxPixelSize * spriteAspect);
        }

        ApplySizePixels(tileWidthPx, tileHeightPx);
    }
}