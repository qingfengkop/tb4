using UnityEngine;

public class ARBallCtrl : MonoBehaviour
{
    public static ARBallCtrl Instance;

    [Header("生成参数")]
    public Transform PosInsBall;
    public string ballsFolder = "Balls";
    public Vector3 spawnLocalOffset = new Vector3(0f, -0.2f, 0.8f);
    public AudioClip launchSound;
    public AudioClip hitSound;

    private GameObject[] balls;

    void Awake()
    {
        // 处理 DontDestroyOnLoad 残留在旧场景中的旧组件
        var old = Instance;
        Instance = this;
        if (old != null && old != this)
            Destroy(old); // 只毁组件，不动 GameObject
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        balls = Resources.LoadAll<GameObject>(ballsFolder);
        if (balls == null || balls.Length == 0)
        {
            Debug.LogError($"[ARBallCtrl] Resources/{ballsFolder} 中未找到球预制体");
            return;
        }

        InsNewBall();
    }

    public void InsNewBall()
    {
        if (balls == null || balls.Length == 0)
        {
            Debug.LogError("[ARBallCtrl] InsNewBall: 未加载到球预制体");
            return;
        }

        Vector3 spawnPos;
        Quaternion spawnRot;

        if (PosInsBall != null)
        {
            spawnPos = PosInsBall.TransformPoint(spawnLocalOffset);
            spawnRot = PosInsBall.rotation;
        }
        else if (Camera.main != null)
        {
            spawnPos = Camera.main.transform.TransformPoint(spawnLocalOffset);
            spawnRot = Camera.main.transform.rotation;
        }
        else
        {
            spawnPos = spawnLocalOffset;
            spawnRot = Quaternion.identity;
        }

        var prefab = balls[0];
        GameObject ball = Instantiate(prefab, spawnPos, spawnRot);

        // 绑定到摄像机下，手机旋转时球保持在屏幕固定位置
        if (PosInsBall != null)
            ball.transform.SetParent(PosInsBall, true);
        else if (Camera.main != null)
            ball.transform.SetParent(Camera.main.transform, true);

        ball.name = prefab.name;
        ball.tag = "Ball";

        if (ball.GetComponentInChildren<Collider>() == null)
            ball.AddComponent<SphereCollider>().isTrigger = false;

        Rigidbody rb = ball.GetComponentInChildren<Rigidbody>();
        if (rb == null) rb = ball.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = true;

        ARShootBall handler = ball.GetComponent<ARShootBall>();
        if (handler == null) handler = ball.AddComponent<ARShootBall>();
        if (Camera.main != null) handler.cam = Camera.main;
        if (launchSound != null) handler.launchSound = launchSound;
        if (hitSound != null) handler.hitSound = hitSound;

        Debug.Log($"[ARBallCtrl] InsNewBall: {ball.name}");
    }
}
