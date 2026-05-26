using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Capture 模式的最小实现：在前四个 captureAnchors 中选择一个并在其下实例化 capturePrefab（占位）
/// 捕捉结算处会生成一个 CaptureData 并写入 PokemonRepository（若存在）
/// </summary>
public class ARCaptureController : MonoBehaviour, IARModeController
{
    [Header("Capture (assign prefab)")]
    public GameObject capturePrefab; // 例如 CatchableCube 或 pet prefab 占位

    private List<GameObject> spawned = new List<GameObject>();
    public event Action<bool> OnSessionEnded;

    public void StartSession(Transform[] anchors, SpawnManager.SpawnPoint spawnPoint)
    {
        Debug.Log("[ARCaptureController] StartSession called. anchors=" + (anchors != null ? anchors.Length.ToString() : "null") + " spawn=" + (spawnPoint != null));
        // 选择一个 anchor（若 anchors 空则使用场景根中心）
        Transform t = ChooseAnchorOrFallback(anchors);
        if (t == null)
        {
            Debug.LogWarning("[ARCaptureController] No anchor available; aborting capture session.");
            OnSessionEnded?.Invoke(false);
            return;
        }

        if (capturePrefab == null)
        {
            Debug.LogWarning("[ARCaptureController] capturePrefab not set.");
            OnSessionEnded?.Invoke(false);
            return;
        }

        GameObject go = Instantiate(capturePrefab, t.position, t.rotation, t);
        spawned.Add(go);
        Debug.Log($"[ARCaptureController] Spawned capture prefab {capturePrefab.name} at anchor {t.name}");

        // 为快速测试：立即（或通过按钮/命中）生成 CaptureData 并写入仓库
        // 这里我们不立即写入仓库，保留真实捕捉流程触发时再写入；但为了测试按钮触发，也可以直接写入一个占位 CaptureData：
        SimulateImmediateCaptureForTest(go);
    }

    private void SimulateImmediateCaptureForTest(GameObject go)
    {
        // 这个函数仅用于开发测试：模拟一次捕捉结算并把数据写入仓库
        CaptureData data = new CaptureData()
        {
            id = Guid.NewGuid().ToString(),
            capturedAt = Time.time,
            position = go != null ? go.transform.position : Vector3.zero,
            velocity = Vector3.zero,
            prefabName = capturePrefab != null ? capturePrefab.name : "Unknown",
            gender = "unknown",
            age = UnityEngine.Random.Range(1, 10),
            personality = "calm",
            power = UnityEngine.Random.Range(1, 100)
        };

        if (PokemonRepository.Instance != null)
        {
            PokemonRepository.Instance.Add(data);
            Debug.Log($"[ARCaptureController] Simulated capture and added to repository id={data.id}");
        }
        else
        {
            Debug.LogWarning("[ARCaptureController] PokemonRepository.Instance is null; cannot add capture.");
        }

        // 结束会话（测试时短暂延迟更真实）
        OnSessionEnded?.Invoke(true);
    }

    public void EndSession()
    {
        foreach (var g in spawned)
        {
            if (g != null) Destroy(g);
        }
        spawned.Clear();
        Debug.Log("[ARCaptureController] EndSession cleaned up spawned objects.");
        OnSessionEnded?.Invoke(true);
    }

    private Transform ChooseAnchorOrFallback(Transform[] anchors)
    {
        if (anchors != null && anchors.Length > 0)
        {
            // 随机选择一个（前四个 captureAnchors）
            int idx = UnityEngine.Random.Range(0, anchors.Length);
            return anchors[idx];
        }
        // fallback: 返回场景中名为 "PlayerPoint" 的节点（如果存在）
        var fallback = GameObject.Find("PlayerPoint");
        return fallback != null ? fallback.transform : null;
    }
}