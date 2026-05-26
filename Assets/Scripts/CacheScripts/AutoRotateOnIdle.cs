using UnityEngine;

public class AutoRotateOnIdle : MonoBehaviour
{
    public Transform target;
    public float speed = 10f;
    public float idleDelay = 3f;

    float lastInputTime;

    void Update()
    {
        if (Input.anyKey || Input.touchCount > 0 || Input.GetMouseButton(0))
        {
            lastInputTime = Time.time;
            return;
        }

        if (target == null) return;

        if (Time.time - lastInputTime > idleDelay)
        {
            target.Rotate(Vector3.up, speed * Time.deltaTime, Space.World);
            // 不频繁打印，只有在开始自转时打印一次
            if (Mathf.Abs(Time.time - lastInputTime - idleDelay) < 0.02f)
            {
                Debug.Log("[AutoRotateOnIdle] Idle rotation started");
            }
        }
    }
}