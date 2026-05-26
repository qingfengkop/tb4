using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TrajectoryDebugger : MonoBehaviour
{
    public Rigidbody rb;
    public float simDuration = 2f;
    public int simSteps = 60;
    public Color trajColor = Color.red;
    void Start()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
    }
    void OnDrawGizmos()
    {
        if (rb == null) return;
        Gizmos.color = trajColor;
        // simulate using current rb.velocity, ignore drag for analytical prediction
        Vector3 pos = transform.position;
        Vector3 vel = rb.velocity;
        float g = Mathf.Abs(Physics.gravity.y);
        int steps = Mathf.Max(10, simSteps);
        float dt = simDuration / steps;
        Vector3 p = pos;
        Vector3 v = vel;
        for (int i = 0; i < steps; i++)
        {
            // Simple Euler integrate including drag effect if you want: here we ignore Rigidbody.drag
            v += Physics.gravity * dt;
            p += v * dt;
            Gizmos.DrawSphere(p, 0.02f);
        }
    }

    void Update()
    {
        if (rb == null) return;
        // 每帧打印一次初速度与起始高度（发射后你可看第一个输出）
        // 注意：在正式使用时把这些注释掉以免日志太多
        Debug.Log($"ball pos.y={transform.position.y:F3}, rb.velocity={rb.velocity}, gravity={Physics.gravity}, drag={rb.drag}");
        enabled = false; // 只打印一次，移除此行可持续打印
    }
}