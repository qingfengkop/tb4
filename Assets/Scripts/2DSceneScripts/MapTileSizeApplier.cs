using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class MapTileSizeApplier : MonoBehaviour
{
    public PlayerMapController playerMapController; // 拖入
    public Graphic targetGraphic; // Image 或 RawImage 的组件（都继承 Graphic）
    public Canvas parentCanvas;   // 可选，不填自动查找
    public float desiredMapHalfSize = 1500f; // 你想要的 mapHalfSize

    public void ApplyOnce()
    {
        if (playerMapController == null) return;
        if (targetGraphic == null) return;
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();

        playerMapController.SetMapHalfSize(desiredMapHalfSize);

        double pixelsPerLogical = playerMapController.GetPixelsPerLogical();
        double logicalRange = playerMapController.GetLogicalRange();
        float tileHeightPx = (float)(logicalRange * pixelsPerLogical);

        float spriteAspect = 1f;
        var img = targetGraphic as Image;
        var raw = targetGraphic as RawImage;
        if (img != null && img.sprite != null && img.sprite.rect.height > 0f)
        {
            spriteAspect = img.sprite.rect.width / img.sprite.rect.height;
        }
        else if (raw != null && raw.texture != null)
        {
            spriteAspect = (float)raw.texture.width / Mathf.Max(1f, (float)raw.texture.height);
        }

        float tileWidthPx = tileHeightPx * spriteAspect;

        float scaleFactor = parentCanvas != null ? parentCanvas.scaleFactor : 1f;

        RectTransform rt = targetGraphic.rectTransform;
        rt.sizeDelta = new Vector2(tileWidthPx / scaleFactor, tileHeightPx / scaleFactor);

        Debug.Log($"[MapTileSizeApplier] Applied tile size (px) W={tileWidthPx} H={tileHeightPx}, UI sizeDelta W={rt.sizeDelta.x} H={rt.sizeDelta.y}, scaleFactor={scaleFactor}");
    }

    void Start()
    {
#if UNITY_EDITOR
        if (Application.isPlaying) ApplyOnce();
#else
        ApplyOnce();
#endif
    }
}