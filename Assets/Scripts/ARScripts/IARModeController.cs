using UnityEngine;
using System;

/// <summary>
/// 模式 Controller 的契约接口
/// </summary>
public interface IARModeController
{
    /// <summary>
    /// 启动会话。anchors 可以为 null 或长度为 0（Controller 应处理 fallback）。
    /// spawnPoint 可为 null（表示为按钮触发 / 无地图信号）。
    /// </summary>
    void StartSession(Transform[] anchors, SpawnManager.SpawnPoint spawnPoint);

    /// <summary>
    /// 强制中止会话并清理所有实例
    /// </summary>
    void EndSession();

    /// <summary>
    /// 当会话结束时 Controller 可触发该事件（ARTriggerManager 会监听）
    /// </summary>
    event Action<bool> OnSessionEnded;
}