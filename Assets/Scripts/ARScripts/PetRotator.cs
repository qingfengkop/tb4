using UnityEngine;

/// <summary>
/// 让模型绕 Y 轴持续旋转，用于 AR 场景展示。
/// </summary>
public class PetRotator : MonoBehaviour
{
    public float speed = 30f;
    public bool randomDirection = true;

    private float dir;

    void Awake()
    {
        dir = randomDirection && Random.value > 0.5f ? -1f : 1f;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, speed * dir * Time.deltaTime, Space.World);
    }
}
