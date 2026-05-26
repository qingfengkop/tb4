using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// MapTileUI: 负责把“像素值（pixels）”转换为 UI 单位并应用到 RectTransform / RawImage。
/// - SetSizePixels(widthPx,heightPx): 将像素尺寸转换为 sizeDelta（除以 Canvas.scaleFactor）
/// - SetLocalPositionPixels(xPx,yPx): 将像素位置转换为 localPosition（除以 Canvas.scaleFactor）
/// - SetTexture / SetTileIndex 等简洁工具
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class MapTileUI : MonoBehaviour
{
    public RawImage rawImage;
    public TMP_Text debugText; // optional

    RectTransform rectTransform;
    Canvas parentCanvas;
    public Vector2Int tileIndex { get; private set; }

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rawImage == null) rawImage = GetComponent<RawImage>();
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
    }

    /// <summary>
    /// 将像素尺寸转换为 UI 单位（sizeDelta）
    /// </summary>
    public void SetSizePixels(Vector2 sizePixels)
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
        float scale = parentCanvas != null ? parentCanvas.scaleFactor : 1f;
        rectTransform.sizeDelta = sizePixels / scale;
    }

    /// <summary>
    /// 将像素位置转换为 localPosition（UI 单位）
    /// </summary>
    public void SetLocalPositionPixels(Vector2 localPosPixels)
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
        float scale = parentCanvas != null ? parentCanvas.scaleFactor : 1f;
        rectTransform.localPosition = new Vector3(localPosPixels.x / scale, localPosPixels.y / scale, 0f);
    }

    public void SetTileIndex(Vector2Int idx)
    {
        tileIndex = idx;
        if (debugText != null) debugText.text = $"Tile: {idx.x},{idx.y}";
    }

    public void SetTexture(Texture tex, Rect? uvRect = null)
    {
        if (rawImage == null) return;
        rawImage.texture = tex;
        rawImage.uvRect = uvRect ?? new Rect(0f, 0f, 1f, 1f);
    }
}