using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chest 模式的最小实现：在 chestAnchor 下实例化 chestPrefab（占位）
/// 简化逻辑：将 chest 设为可直接开箱并产出随机 loot（生成 CaptureData 并写入仓库）
/// </summary>
public class ARChestController : MonoBehaviour, IARModeController
{
    [Header("Chest")]
    public GameObject chestPrefab;
    public int lootCommonWeight = 70;
    public int lootRareWeight = 30;

    private List<GameObject> spawned = new List<GameObject>();
    public event Action<bool> OnSessionEnded;

    public void StartSession(Transform[] anchors, SpawnManager.SpawnPoint spawnPoint)
    {
        Debug.Log("[ARChestController] StartSession. anchors=" + (anchors != null ? anchors.Length.ToString() : "null"));

        Transform anchor = (anchors != null && anchors.Length > 0) ? anchors[0] : GameObject.Find("ChestPoint")?.transform;
        if (anchor == null)
        {
            Debug.LogWarning("[ARChestController] No chest anchor found; aborting.");
            OnSessionEnded?.Invoke(false);
            return;
        }
        if (chestPrefab == null)
        {
            Debug.LogWarning("[ARChestController] chestPrefab not set.");
            OnSessionEnded?.Invoke(false);
            return;
        }

        GameObject chest = Instantiate(chestPrefab, anchor.position, anchor.rotation, anchor);
        spawned.Add(chest);
        Debug.Log($"[ARChestController] Spawned chest {chestPrefab.name} at {anchor.name}");

        // For test: 立即开箱并授予 loot
        GrantLootAndEnd(chest.transform.position);
    }

    private void GrantLootAndEnd(Vector3 chestPos)
    {
        // 简单随机化：按权重决定普通或稀有；并把对应生成物作为 CaptureData 写入仓库
        int roll = UnityEngine.Random.Range(0, lootCommonWeight + lootRareWeight);
        string prefabName = (roll < lootCommonWeight) ? "CommonCreature" : "RareCreature";

        CaptureData data = new CaptureData()
        {
            id = Guid.NewGuid().ToString(),
            capturedAt = Time.time,
            position = chestPos,
            velocity = Vector3.zero,
            prefabName = prefabName,
            gender = (UnityEngine.Random.value > 0.5f) ? "male" : "female",
            age = UnityEngine.Random.Range(1, 10),
            personality = "lively",
            power = UnityEngine.Random.Range(10, 120)
        };

        if (PokemonRepository.Instance != null)
        {
            PokemonRepository.Instance.Add(data);
            Debug.Log($"[ARChestController] Granted loot: {prefabName} id={data.id} and saved to repository.");
        }
        else
        {
            Debug.LogWarning("[ARChestController] PokemonRepository.Instance is null; cannot save loot.");
        }

        // 结束清理
        OnSessionEnded?.Invoke(true);
    }

    public void EndSession()
    {
        foreach (var g in spawned)
        {
            if (g != null) Destroy(g);
        }
        spawned.Clear();
        Debug.Log("[ARChestController] EndSession cleaned up spawned objects.");
        OnSessionEnded?.Invoke(true);
    }
}