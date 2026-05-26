using UnityEngine;
using System;

public class CatchableCube : MonoBehaviour
{
    [Header("Meta")]
    public string captureName = "PetX";
    public string captureId = "";

    [Header("Generation settings")]
    public string[] personalityPool = new string[] { "Brave", "Calm", "Timid", "Cheerful" };
    public int minAge = 1;
    public int maxAge = 10;
    public int basePower = 100;
    public float powerVariance = 0.2f; // +/-20%

    // Event to notify spawner / others that this pet was captured
    public event Action<CaptureData> OnCapturedEvent;

    // Called by ARShootBall on collision
    public void OnCaptured(CaptureData data)
    {
        if (data == null) data = new CaptureData();

        // ensure id
        if (string.IsNullOrEmpty(data.id))
            data.id = string.IsNullOrEmpty(captureId) ? Guid.NewGuid().ToString("N") : captureId;

        // ensure prefabName / name
        if (string.IsNullOrEmpty(data.prefabName))
            data.prefabName = captureName;

        // timestamp
        if (data.capturedAt <= 0f)
            data.capturedAt = Time.time;

        // position / velocity
        if (data.position == Vector3.zero)
            data.position = transform.position;
        if (data.velocity == Vector3.zero && TryGetComponent<Rigidbody>(out var r))
            data.velocity = r.velocity;

        // generate attributes if missing
        if (string.IsNullOrEmpty(data.gender))
            data.gender = UnityEngine.Random.value < 0.5f ? "Male" : "Female";

        if (data.age <= 0)
            data.age = UnityEngine.Random.Range(minAge, maxAge + 1);

        if (string.IsNullOrEmpty(data.personality))
        {
            if (personalityPool != null && personalityPool.Length > 0)
            {
                int idx = UnityEngine.Random.Range(0, personalityPool.Length);
                data.personality = personalityPool[idx];
            }
            else data.personality = "Neutral";
        }

        if (data.power <= 0)
        {
            float mul = 1f + UnityEngine.Random.Range(-powerVariance, powerVariance);
            data.power = Mathf.Max(1, Mathf.RoundToInt(basePower * mul));
        }

        // save captureId locally
        if (string.IsNullOrEmpty(captureId))
            captureId = data.id;

        Debug.Log($"[CatchableCube] Captured {captureName} -> {data}");

        // UI feedback
        if (CaptureUIManager.Instance != null)
        {
            CaptureUIManager.Instance.ShowCaptureSuccess(captureName, data);
        }

        // Persist to local repository
        if (PokemonRepository.Instance != null)
        {
            PokemonRepository.Instance.Add(data);
        }
        else
        {
            Debug.LogWarning("[CatchableCube] PokemonRepository not found in scene.");
        }

        // notify subscribers (e.g., PetSpawner)
        OnCapturedEvent?.Invoke(data);

        // destroy the pet gameobject (or play VFX then destroy)
        Destroy(gameObject);
    }
}