using UnityEngine;
using System;

/// <summary>
/// 命中目标契约：可被投射物（ARShootBall）击中
/// </summary>
public interface IARHitTarget
{
    /// <summary>
    /// 投射物击中目标时回调
    /// </summary>
    /// <param name="info">命中信息（碰撞点、投射物、速度等）</param>
    void OnHit(HitInfo info);
}

/// <summary>
/// 投射物击中信息（简单封装）
/// </summary>
public struct HitInfo
{
    public Vector3 point;
    public Vector3 velocity;
    public GameObject projectile;
    public Collision collision;
}