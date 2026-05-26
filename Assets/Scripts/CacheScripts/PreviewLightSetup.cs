using UnityEngine;

/// <summary>
/// PreviewLightSetup: 在运行时为 preview 相机/预览根创建三点光并指定 Preview layer.
/// 挂在与你的 ModelPreviewController 同一 GameObject 上，给 previewCamera 和 previewRoot 赋值即可。
/// </summary>
[ExecuteAlways]
public class PreviewLightSetup : MonoBehaviour
{
    public Camera previewCamera;
    public Transform previewRoot;
    public string previewLayerName = "Preview";

    [Header("Key/Fill/Rim settings")]
    public bool createOnStart = true;
    public float keyIntensity = 1.2f;
    public float fillIntensity = 0.45f;
    public float rimIntensity = 0.9f;
    public bool enableShadowsOnKey = false; // 桌面可以 true，移动端建议 false

    GameObject keyGO, fillGO, rimGO;

    void Start()
    {
        if (!Application.isPlaying) return;
        if (createOnStart) CreateOrUpdateLights();
    }

    // 可从 Inspector 或代码手动调用以刷新位置/层
    public void CreateOrUpdateLights()
    {
        if (previewCamera == null || previewRoot == null)
        {
            Debug.LogWarning("[PreviewLightSetup] previewCamera or previewRoot is null.");
            return;
        }

        int previewLayer = LayerMask.NameToLayer(previewLayerName);
        if (previewLayer == -1)
        {
            Debug.LogWarning($"[PreviewLightSetup] Layer '{previewLayerName}' not found. Please create it.");
            return;
        }

        // Key light: 放在相机前上方
        if (keyGO == null) keyGO = new GameObject("Preview_KeyLight");
        SetupLight(keyGO, LightType.Spot, keyIntensity, Color.white * 1.0f, previewLayer, enableShadowsOnKey);
        PositionLightRelative(keyGO.transform, previewCamera.transform, previewRoot.position, forwardOffset: 0.6f, upOffset: 0.3f, rightOffset: 0.25f, angle: 45f);

        // Fill light: 左/下侧弱光
        if (fillGO == null) fillGO = new GameObject("Preview_FillLight");
        SetupLight(fillGO, LightType.Point, fillIntensity, Color.white, previewLayer, false);
        PositionLightRelative(fillGO.transform, previewCamera.transform, previewRoot.position, forwardOffset: 0.5f, upOffset: 0.1f, rightOffset: -0.6f, angle: 0f);

        // Rim light: 在模型后方，做轮廓
        if (rimGO == null) rimGO = new GameObject("Preview_RimLight");
        SetupLight(rimGO, LightType.Spot, rimIntensity, new Color(0.9f, 0.95f, 1f), previewLayer, false);
        PositionLightRelative(rimGO.transform, previewCamera.transform, previewRoot.position, forwardOffset: -0.6f, upOffset: 0.5f, rightOffset: -0.2f, angle: 20f);

        // 把灯放为 previewCamera 的子对象（或你希望的管理对象）以便随相机移动
        keyGO.transform.SetParent(previewCamera.transform, true);
        fillGO.transform.SetParent(previewCamera.transform, true);
        rimGO.transform.SetParent(previewCamera.transform, true);
    }

    void SetupLight(GameObject go, LightType type, float intensity, Color col, int layer, bool shadows)
    {
        var l = go.GetComponent<Light>();
        if (l == null) l = go.AddComponent<Light>();
        l.type = type;
        l.intensity = intensity;
        l.color = col;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        l.shadowStrength = 0.6f;
        l.range = 2.5f;
        if (type == LightType.Spot) l.spotAngle = 60f;
        // 只影响 Preview layer
        l.cullingMask = 1 << layer;
        go.layer = layer;
    }

    void PositionLightRelative(Transform lightT, Transform camT, Vector3 targetPos, float forwardOffset = 0.6f, float upOffset = 0.3f, float rightOffset = 0.0f, float angle = 30f)
    {
        Vector3 basePos = camT.position + camT.forward * forwardOffset + camT.up * upOffset + camT.right * rightOffset;
        lightT.position = basePos;
        lightT.LookAt(targetPos);
        if (angle != 0f)
        {
            lightT.Rotate(camT.right, -angle, Space.World); // 使其有俯仰偏角
        }
    }

    // 编辑器中也允许手动刷新
    void OnValidate()
    {
        if (!Application.isPlaying) return;
    }
}