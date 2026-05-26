using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// ModelPreviewController (增强日志)
/// - 从 Resources/Pets/{prefabName} 加载并实例化
/// - 自动创建 RenderTexture 并赋给 previewCamera + previewRawImage
/// - 打印详尽日志用于排查
/// </summary>
public class ModelPreviewController : MonoBehaviour
{
    public static ModelPreviewController Instance { get; private set; }

    [Header("References")]
    public Camera previewCamera;
    public Transform previewRoot;
    public RawImage previewRawImage;
    public Light previewLight;

    [Header("RenderTexture")]
    public int textureSize = 512;
    public RenderTextureFormat rtFormat = RenderTextureFormat.ARGB32;
    public Color backgroundColor = new Color(0f, 0f, 0f, 0f);

    [Header("Auto-fit")]
    public float fitPadding = 1.15f;

    GameObject currentInstance;
    RenderTexture rt;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Debug.Log("[ModelPreview] Duplicate Instance destroyed"); Destroy(gameObject); return; }

        Debug.Log("[ModelPreview] Awake: init, checking references...");
        LogRefs();

        EnsureRenderTexture();
    }

    void LogRefs()
    {
        Debug.Log($"[ModelPreview] previewCamera assigned={(previewCamera!=null)} previewRoot assigned={(previewRoot!=null)} previewRawImage assigned={(previewRawImage!=null)} previewLight assigned={(previewLight!=null)}");
        if (previewCamera != null)
        {
            Debug.Log($"[ModelPreview] previewCamera active={previewCamera.gameObject.activeInHierarchy} enabled={previewCamera.enabled} cullingMask={previewCamera.cullingMask}");
        }
        if (previewRoot != null)
        {
            Debug.Log($"[ModelPreview] previewRoot worldPos={previewRoot.position} parent={(previewRoot.parent!=null?previewRoot.parent.name:"null")} scale={previewRoot.lossyScale}");
            if (IsChildOfCanvas(previewRoot))
                Debug.LogWarning("[ModelPreview] previewRoot is child of a Canvas! It should NOT be under a Canvas (move it to scene root). This can cause masking/visibility issues.");
        }
        if (previewRawImage != null)
        {
            Debug.Log($"[ModelPreview] previewRawImage rect={previewRawImage.rectTransform.rect} hierarchyIndex={previewRawImage.transform.GetSiblingIndex()}");
        }
    }

    bool IsChildOfCanvas(Transform t)
    {
        if (t == null) return false;
        Transform cur = t;
        while (cur != null)
        {
            if (cur.GetComponent<Canvas>() != null) return true;
            cur = cur.parent;
        }
        return false;
    }

    void OnDestroy()
    {
        Debug.Log("[ModelPreview] OnDestroy: cleaning up");
        ClearPreview();
        if (rt != null)
        {
            if (previewCamera != null) previewCamera.targetTexture = null;
            rt.Release();
            Destroy(rt);
            rt = null;
            Debug.Log("[ModelPreview] RenderTexture released");
        }
        if (Instance == this) Instance = null;
    }

    void EnsureRenderTexture()
    {
        if (previewCamera == null || previewRawImage == null)
        {
            Debug.LogWarning("[ModelPreview] EnsureRenderTexture aborted: previewCamera or previewRawImage is null");
            return;
        }

        if (rt == null || rt.width != textureSize || rt.height != textureSize)
        {
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
            rt = new RenderTexture(textureSize, textureSize, 16, rtFormat);
            rt.name = "ModelPreview_RT";
            rt.Create();
            previewCamera.targetTexture = rt;
            previewRawImage.texture = rt;
            previewCamera.backgroundColor = backgroundColor;
            Debug.Log($"[ModelPreview] Created RenderTexture size={textureSize}x{textureSize} format={rtFormat} and assigned to camera & rawImage");
        }
    }

    public void ShowPrefab(string prefabName)
    {
        Debug.Log($"[ModelPreview] ShowPrefab called with prefabName='{prefabName}'");
        EnsureRenderTexture();
        ClearPreview();

        if (previewRawImage != null)
        {
            // 尝试把 RawImage 置顶以避免被 UI 覆盖（调试用）
            previewRawImage.transform.SetAsLastSibling();
            Debug.Log("[ModelPreview] previewRawImage.SetAsLastSibling() called to bring preview to front for debugging");
        }

        if (string.IsNullOrEmpty(prefabName))
        {
            Debug.LogWarning("[ModelPreview] prefabName empty -> nothing to show");
            return;
        }

        string path = $"Pets/{prefabName}";
        Debug.Log($"[ModelPreview] Loading Resources at '{path}'");
        GameObject prefab = Resources.Load<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogError($"[ModelPreview] Resources.Load returned null for path '{path}'. Check that the prefab exists under Assets/Resources/Pets/ and name matches exactly (case-sensitive).");
            return;
        }

        currentInstance = Instantiate(prefab, previewRoot);
        Debug.Log($"[ModelPreview] Instantiate ok: name='{currentInstance.name}', parent='{previewRoot.name}'");
        currentInstance.transform.localPosition = Vector3.zero;
        currentInstance.transform.localRotation = Quaternion.identity;
        currentInstance.transform.localScale = Vector3.one;

        int previewLayer = LayerMask.NameToLayer("Preview");
        if (previewLayer == -1)
        {
            Debug.LogError("[ModelPreview] Layer 'Preview' not found! Create it in Tags & Layers. Aborting layer assignment.");
        }
        else
        {
            SetLayerRecursive(currentInstance, previewLayer);
            Debug.Log($"[ModelPreview] Set layer 'Preview' (id={previewLayer}) for instantiated object and children");
            // 检查 camera culling
            if ((previewCamera.cullingMask & (1 << previewLayer)) == 0)
            {
                Debug.LogWarning($"[ModelPreview] PreviewCamera.cullingMask does NOT include the Preview layer (id={previewLayer}). PreviewCamera won't see instantiated object.");
            }
        }

        // 打印实例的 transform 信息
        Debug.Log($"[ModelPreview] currentInstance localPos={currentInstance.transform.localPosition} localScale={currentInstance.transform.localScale} active={currentInstance.activeSelf}");

        // 如果实例没有 Renderer，则打印并创建占位 cube 以便能看到
        Renderer[] rends = currentInstance.GetComponentsInChildren<Renderer>(true);
        Debug.Log($"[ModelPreview] found {rends.Length} renderers in prefab");
        if (rends.Length == 0)
        {
            Debug.LogWarning("[ModelPreview] No Renderer found in instantiated prefab. Creating debug placeholder cube so you can see previewRoot rotation.");
            GameObject dbg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dbg.name = "ModelPreview_DebugCube";
            dbg.transform.SetParent(previewRoot, false);
            dbg.transform.localPosition = Vector3.zero;
            dbg.transform.localScale = Vector3.one * 0.5f;
            int previewLayerId = LayerMask.NameToLayer("Preview");
            if (previewLayerId != -1) SetLayerRecursive(dbg, previewLayerId);
        }

        StartCoroutine(AutoFitCoroutine(currentInstance));
    }

    public void ClearPreview()
    {
        if (currentInstance != null)
        {
            Debug.Log($"[ModelPreview] Destroying currentInstance '{currentInstance.name}'");
            Destroy(currentInstance);
            currentInstance = null;
        }
    }

    void SetLayerRecursive(GameObject go, int layer)
    {
        if (go == null) return;
        go.layer = layer;
        foreach (Transform t in go.transform)
        {
            SetLayerRecursive(t.gameObject, layer);
        }
    }

    IEnumerator AutoFitCoroutine(GameObject go)
    {
        yield return null; // 等一帧以确保 renderer 可用
        if (go == null) { Debug.LogWarning("[ModelPreview] AutoFit aborted: go is null"); yield break; }
        if (previewCamera == null || previewRoot == null) { Debug.LogWarning("[ModelPreview] AutoFit aborted: previewCamera or previewRoot null"); yield break; }

        if (!CalculateBounds(go, out Bounds bounds))
        {
            Debug.LogWarning("[ModelPreview] AutoFit: CalculateBounds returned false");
            yield break;
        }

        Debug.Log($"[ModelPreview] AutoFit bounds center={bounds.center} size={bounds.size}");
        Vector3 centerOffset = bounds.center;
        go.transform.localPosition = -centerOffset;

        float maxSize = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        if (maxSize <= 0.0001f) { Debug.LogWarning("[ModelPreview] maxSize too small, skipping camera reposition"); yield break; }

        float fov = previewCamera.fieldOfView * Mathf.Deg2Rad;
        float distance = (maxSize * fitPadding) / (2.0f * Mathf.Tan(fov / 2.0f));

        Vector3 camForward = previewCamera.transform.forward.normalized;
        previewCamera.transform.position = previewRoot.position - camForward * distance;
        previewCamera.transform.LookAt(previewRoot.position);
        Debug.Log($"[ModelPreview] Camera positioned at {previewCamera.transform.position}, distance={distance}");
    }

    bool CalculateBounds(GameObject go, out Bounds outBounds)
    {
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0)
        {
            outBounds = new Bounds(Vector3.zero, Vector3.one * 0.01f);
            return false;
        }
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        Vector3 localCenter = go.transform.InverseTransformPoint(b.center);
        Vector3 localSize = b.size;
        outBounds = new Bounds(localCenter, localSize);
        Debug.Log($"[ModelPreview] Calculated world bounds center={b.center} size={b.size} -> localCenter={localCenter} localSize={localSize}");
        return true;
    }
}