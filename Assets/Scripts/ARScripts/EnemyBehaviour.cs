using System;
using UnityEngine;

public class EnemyBehaviour : MonoBehaviour, IARHitTarget
{
    public bool defeated = false;

    public void OnHit(HitInfo info)
    {
        if (defeated) return;
        defeated = true;
        Debug.Log($"[EnemyBehaviour] Enemy hit at {info.point}. Defeated.");
        GrantBattleReward();
        Destroy(gameObject, 0.6f);
    }

    private void GrantBattleReward()
    {
        CaptureData data = new CaptureData()
        {
            id = Guid.NewGuid().ToString(),
            capturedAt = Time.time,
            position = transform.position,
            velocity = Vector3.zero,
            prefabName = "BattleSpoils",
            gender = "unknown",
            age = UnityEngine.Random.Range(1, 10),
            personality = "fierce",
            power = UnityEngine.Random.Range(20, 200)
        };

        if (PokemonRepository.Instance != null)
            PokemonRepository.Instance.Add(data);

        if (CaptureUIManager.Instance != null)
            CaptureUIManager.Instance.ShowCaptureSuccess("BattleReward", data);
    }
}