using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Battle 模式占位实现：在 playerAnchor / enemyAnchor 下实例化 playerPrefab / enemyPrefab 并触发占位战斗流程（HUD 可在此处接入）
/// 战斗结束后可产生奖励并写入仓库（此处示例生成一只战斗奖励的宠物）
/// </summary>
public class ARBattleController : MonoBehaviour, IARModeController
{
    [Header("Battle prefabs")]
    public GameObject playerPrefab;
    public GameObject enemyPrefab;

    private List<GameObject> spawned = new List<GameObject>();
    public event Action<bool> OnSessionEnded;

    public void StartSession(Transform[] anchors, SpawnManager.SpawnPoint spawnPoint)
    {
        Debug.Log("[ARBattleController] StartSession. anchors=" + (anchors != null ? anchors.Length.ToString() : "null"));

        // Expect anchors length >= 2: [playerAnchor, enemyAnchor]
        Transform playerAnchor = null;
        Transform enemyAnchor = null;

        if (anchors != null && anchors.Length >= 2)
        {
            playerAnchor = anchors[0];
            enemyAnchor = anchors[1];
        }
        else
        {
            playerAnchor = GameObject.Find("PlayerPoint")?.transform;
            enemyAnchor = GameObject.Find("EnemyPoint")?.transform;
        }

        if (playerPrefab == null || enemyPrefab == null)
        {
            Debug.LogWarning("[ARBattleController] playerPrefab or enemyPrefab not set.");
            OnSessionEnded?.Invoke(false);
            return;
        }

        if (playerAnchor == null || enemyAnchor == null)
        {
            Debug.LogWarning("[ARBattleController] playerAnchor or enemyAnchor missing.");
            OnSessionEnded?.Invoke(false);
            return;
        }

        var p = Instantiate(playerPrefab, playerAnchor.position, playerAnchor.rotation, playerAnchor);
        var e = Instantiate(enemyPrefab, enemyAnchor.position, enemyAnchor.rotation, enemyAnchor);

        spawned.Add(p);
        spawned.Add(e);

        Debug.Log("[ARBattleController] Spawned player and enemy prefabs for battle.");

        // 占位：立即结束并发放一个奖励（示例）
        SimulateBattleAndGrantReward((p.transform.position + e.transform.position) * 0.5f);
    }

    private void SimulateBattleAndGrantReward(Vector3 pos)
    {
        // 简单示例：胜利后奖励一只宠物（写入仓库）
        CaptureData reward = new CaptureData()
        {
            id = Guid.NewGuid().ToString(),
            capturedAt = Time.time,
            position = pos,
            velocity = Vector3.zero,
            prefabName = "BattleRewardCreature",
            gender = "female",
            age = UnityEngine.Random.Range(1, 10),
            personality = "brave",
            power = UnityEngine.Random.Range(20, 150)
        };

        if (PokemonRepository.Instance != null)
        {
            PokemonRepository.Instance.Add(reward);
            Debug.Log($"[ARBattleController] Battle reward created and saved id={reward.id}");
        }
        else Debug.LogWarning("[ARBattleController] PokemonRepository.Instance is null; cannot save reward.");

        OnSessionEnded?.Invoke(true);
    }

    public void EndSession()
    {
        foreach (var g in spawned)
        {
            if (g != null) Destroy(g);
        }
        spawned.Clear();
        Debug.Log("[ARBattleController] EndSession cleaned up spawned objects.");
        OnSessionEnded?.Invoke(true);
    }
}