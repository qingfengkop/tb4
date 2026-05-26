using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(LineRenderer))]
public class ARShootBall : MonoBehaviour
{
    [Header("摄像机")]
    public Camera cam;

    [Header("发射参数")]
    [Tooltip("水平发射速度（米/秒），决定球的初速度大小")]
    public float launchSpeed = 8f;
    [Tooltip("手指拖拽灵敏度：屏幕像素 → 角度（度/像素）。值越大越灵敏")]
    public float angleSensitivity = 0.15f;
    [Tooltip("水平偏航最大角度（±度），手指左右拖拽转动发射方向的上限")]
    public float maxYawAngle = 60f;
    [Tooltip("俯仰最大角度（±度），手指上下拖拽抬升/压低弹道的上限")]
    public float maxPitchAngle = 70f;
    [Tooltip("最小拖拽距离（像素），低于此值视为误触，不发射")]
    public float minFlickDistance = 15f;
    [Tooltip("发射后是否脱离父节点（通常勾选）")]
    public bool detachOnShoot = true;

    [Header("物理参数")]
    [Tooltip("线性阻力，影响球飞行中的减速")]
    public float linearDrag = 0.3f;
    [Tooltip("发射时附加的旋转扭矩")]
    public float angularTorque = 2f;
    [Tooltip("球体生存时间（秒），到时自动销毁")]
    public float lifetime = 5f;

    [Header("音效")]
    public AudioClip launchSound;
    public AudioClip hitSound;

    [Header("弹道预览")]
    public LineRenderer lineRenderer;
    [Tooltip("预览线采样点数")]
    public int predictedPoints = 60;
    [Tooltip("预览模拟时间步长（秒），越小越精细")]
    public float predictedTimestep = 0.03f;
    [Tooltip("发射前是否显示预览弹道")]
    public bool showPredictedBeforeLaunch = true;

    // 内部状态
    private bool isDragging;
    private bool isLaunched;
    private Vector2 dragStartScreen;
    private Vector2 dragCurrentScreen;
    private Rigidbody rb;
    private float depthDistance;
    private List<Vector3> actualPositions = new List<Vector3>();
    private Coroutine destroyCoroutine;

    void Reset()
    {
        cam = Camera.main;
        lineRenderer = GetComponent<LineRenderer>();
    }

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = true;
        rb.drag = linearDrag;

        if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
            lineRenderer.useWorldSpace = true;
        }

        depthDistance = Vector3.Distance(cam != null ? cam.transform.position : Vector3.zero, transform.position);
        if (depthDistance <= 0f) depthDistance = 1.5f;
    }

    void Update()
    {
        if (!isDragging || isLaunched || cam == null) return;

        dragCurrentScreen = Input.mousePosition;

        // 球体跟随手指位置（在摄像机前方深度处）
        Ray r = cam.ScreenPointToRay(dragCurrentScreen);
        Vector3 worldPoint = r.GetPoint(depthDistance);

        if (transform.IsChildOf(cam.transform))
            transform.localPosition = cam.transform.InverseTransformPoint(worldPoint);
        else
            transform.position = worldPoint;

        // 绘制预览弹道
        if (showPredictedBeforeLaunch)
        {
            Vector2 dragDelta = dragCurrentScreen - dragStartScreen;
            if (dragDelta.magnitude >= minFlickDistance)
            {
                Vector3 predictedVel = ComputeLaunchVelocity(dragDelta);
                DrawPredictedTrajectory(transform.position, predictedVel);
            }
            else if (lineRenderer != null)
            {
                lineRenderer.positionCount = 0;
            }
        }
    }

    void OnMouseDown()
    {
        if (isLaunched) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        isDragging = true;
        dragStartScreen = Input.mousePosition;
        dragCurrentScreen = dragStartScreen;

        rb.isKinematic = true;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        if (lineRenderer != null) lineRenderer.positionCount = 0;
    }

    void OnMouseUp()
    {
        if (isLaunched || !isDragging) return;
        isDragging = false;

        Vector2 dragDelta = dragCurrentScreen - dragStartScreen;
        float dragDist = dragDelta.magnitude;

        if (dragDist < minFlickDistance)
        {
            if (lineRenderer != null) lineRenderer.positionCount = 0;
            return;
        }

        Launch(dragDelta);
    }

    // ==========================================
    // 核心：拖拽矢量 → 发射方向
    // ==========================================

    /// <summary>
    /// 根据拖拽矢量计算发射初速度。
    /// dx → 水平偏航角（绕世界 Y 轴旋转发射方向）
    /// dy → 俯仰角（弹道上抛角度）
    /// </summary>
    private Vector3 ComputeLaunchVelocity(Vector2 dragDelta)
    {
        if (cam == null) return transform.forward * launchSpeed;

        // 水平偏航：手指左右拖拽 → 摄像机前方绕 Y 轴旋转
        float yawDeg = dragDelta.x * angleSensitivity;
        yawDeg = Mathf.Clamp(yawDeg, -maxYawAngle, maxYawAngle);

        // 俯仰：手指上下拖拽 → 弹道上抛角度
        float pitchDeg = dragDelta.y * angleSensitivity;
        pitchDeg = Mathf.Clamp(pitchDeg, -maxPitchAngle, maxPitchAngle);

        // 摄像机前方在水平面上的投影
        Vector3 camForwardFlat = new Vector3(cam.transform.forward.x, 0f, cam.transform.forward.z);
        if (camForwardFlat.sqrMagnitude < 1e-6f) camForwardFlat = Vector3.forward;
        camForwardFlat.Normalize();

        // 绕世界 Y 轴偏航
        Vector3 yawedDir = Quaternion.AngleAxis(yawDeg, Vector3.up) * camForwardFlat;

        // 绕摄像机右轴俯仰
        Vector3 rightAxis = cam.transform.right;
        Vector3 launchDir = Quaternion.AngleAxis(pitchDeg, rightAxis) * yawedDir;
        launchDir.Normalize();

        // 分离水平和垂直速度
        Vector3 horizDir = new Vector3(launchDir.x, 0f, launchDir.z);
        if (horizDir.sqrMagnitude < 1e-6f) horizDir = yawedDir;
        horizDir.Normalize();

        float pitchRad = pitchDeg * Mathf.Deg2Rad;
        Vector3 horizVel = horizDir * launchSpeed;
        float vertVel = launchSpeed * Mathf.Tan(pitchRad);

        return horizVel + Vector3.up * vertVel;
    }

    private void Launch(Vector2 dragDelta)
    {
        Vector3 finalVelocity = ComputeLaunchVelocity(dragDelta);

        if (detachOnShoot && transform.parent != null)
            transform.parent = null;

        rb.isKinematic = false;
        rb.velocity = finalVelocity;
        rb.AddTorque(transform.right * angularTorque, ForceMode.VelocityChange);
        rb.drag = linearDrag;

        actualPositions.Clear();
        actualPositions.Add(transform.position);
        UpdateLineFromPositions(actualPositions);

        isLaunched = true;

        if (launchSound != null)
            AudioSource.PlayClipAtPoint(launchSound, transform.position);

        if (ARBallCtrl.Instance != null)
            ARBallCtrl.Instance.InsNewBall();

        if (destroyCoroutine != null) StopCoroutine(destroyCoroutine);
        destroyCoroutine = StartCoroutine(DestroyAfterSeconds(lifetime));
    }

    // ==========================================
    // 弹道预览
    // ==========================================

    private void DrawPredictedTrajectory(Vector3 startPos, Vector3 startVel)
    {
        if (lineRenderer == null) return;

        int points = Mathf.Max(2, predictedPoints);
        lineRenderer.positionCount = points;

        for (int i = 0; i < points; i++)
        {
            float simT = i * predictedTimestep;
            // 含线性阻力近似：v *= (1 - drag * dt) 每步衰减
            float drag = Mathf.Clamp01(linearDrag);
            float decay = Mathf.Pow(1f - drag * predictedTimestep, i);
            Vector3 vel = startVel * decay;
            Vector3 grav = Physics.gravity * simT;
            Vector3 p = startPos + startVel * simT + 0.5f * grav * simT * simT;

            // 阻力对位移的修正（简化：有效速度折半）
            float dragFactor = drag > 0.001f
                ? (1f - Mathf.Pow(1f - drag * predictedTimestep, i)) / (drag * predictedTimestep * i + 1e-6f)
                : 1f;
            p = startPos + startVel * dragFactor * simT + 0.5f * Physics.gravity * simT * simT;

            lineRenderer.SetPosition(i, p);
        }
    }

    void FixedUpdate()
    {
        if (!isLaunched) return;

        actualPositions.Add(transform.position);
        if (actualPositions.Count > 200) actualPositions.RemoveAt(0);
        UpdateLineFromPositions(actualPositions);
    }

    private void UpdateLineFromPositions(List<Vector3> positions)
    {
        if (lineRenderer == null) return;
        if (positions == null || positions.Count == 0)
        {
            lineRenderer.positionCount = 0;
            return;
        }
        lineRenderer.positionCount = positions.Count;
        for (int i = 0; i < positions.Count; i++)
            lineRenderer.SetPosition(i, positions[i]);
    }

    IEnumerator DestroyAfterSeconds(float sec)
    {
        yield return new WaitForSeconds(sec);
        Destroy(gameObject);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!isLaunched) return;

        bool hit = false;

        var hitTarget = collision.collider.GetComponentInParent<IARHitTarget>();
        if (hitTarget != null)
        {
            HitInfo info = new HitInfo
            {
                point = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position,
                velocity = rb != null ? rb.velocity : Vector3.zero,
                projectile = gameObject,
                collision = collision
            };
            hitTarget.OnHit(info);
            hit = true;
        }
        else
        {
            var catchable = collision.collider.GetComponent<CatchableCube>();
            if (catchable != null)
            {
                CaptureData data = new CaptureData
                {
                    id = System.Guid.NewGuid().ToString(),
                    capturedAt = Time.time,
                    position = catchable.transform.position,
                    velocity = rb != null ? rb.velocity : Vector3.zero,
                    prefabName = catchable.captureName
                };
                catchable.OnCaptured(data);
                hit = true;
            }
        }

        if (hit && hitSound != null)
            AudioSource.PlayClipAtPoint(hitSound, transform.position);

        Destroy(gameObject);
    }
}
