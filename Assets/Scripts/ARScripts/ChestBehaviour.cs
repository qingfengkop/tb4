using System;
using System.Collections.Generic;
using UnityEngine;

public class ChestBehaviour : MonoBehaviour
{
    [Header("Integration (optional)")]
    [Tooltip("If set, use this PetSpawner's resource path as source for random prefabName. Otherwise fallbackResourcePath is used.")]
    public PetSpawner petSpawner;
    [Tooltip("Used if petSpawner is null. Relative to Assets/Resources (e.g. \"Pets\").")]
    public string fallbackResourcePath = "Pets";

    [Header("Generated pet attributes")]
    public string[] personalityPool = new string[] { "Brave", "Calm", "Timid", "Cheerful" };
    public int minAge = 1;
    public int maxAge = 10;
    public int basePower = 100;
    [Tooltip("fraction, e.g. 0.2 => +/-20%")]
    public float powerVariance = 0.2f;

    [Header("Behavior")]
    [Tooltip("If true, the chest will be destroyed after being opened.")]
    public bool destroyOnOpen = true;
    [Tooltip("If true, multiple collisions won't retrigger the open logic.")]
    public bool singleUse = true;

    private bool opened = false;

    // collision: ball -> open chest
    void OnCollisionEnter(Collision collision)
    {
        if (opened && singleUse) return;

        if (collision == null) return;

        // prefer checking ARShootBall component, fallback to tag "Ball"
        bool isBall = false;
        if (collision.collider != null)
        {
            if (collision.collider.GetComponent<ARShootBall>() != null) isBall = true;
            else if (collision.gameObject != null && collision.gameObject.CompareTag("Ball")) isBall = true;
        }

        if (!isBall) return;

        // mark opened early to avoid reentry
        if (singleUse) opened = true;

        // build capture data
        CaptureData data = CreateRandomCaptureData(collision);

        // persist to repository
        if (PokemonRepository.Instance != null)
        {
            PokemonRepository.Instance.Add(data);
            Debug.Log($"[ChestBehaviour] Added random pet to repository: {data}");
        }
        else
        {
            Debug.LogWarning("[ChestBehaviour] PokemonRepository.Instance is null. Cannot add capture data.");
        }

        // show UI panel
        if (CaptureUIManager.Instance != null)
        {
            CaptureUIManager.Instance.ShowCaptureSuccess(data.prefabName, data);
        }
        else
        {
            Debug.LogWarning("[ChestBehaviour] CaptureUIManager.Instance is null. Cannot show capture UI.");
        }

        // optionally play open VFX / SFX here (left to you)

        if (destroyOnOpen)
        {
            // give a short delay to let UI/popups settle if needed
            Destroy(gameObject, 0.05f);
        }
    }

    // Create CaptureData similar to CatchableCube.OnCaptured randomization
    private CaptureData CreateRandomCaptureData(Collision collision)
    {
        CaptureData data = new CaptureData();
        data.id = Guid.NewGuid().ToString("N");
        data.capturedAt = Time.time;

        // prefer the collision point; fallback to chest pos
        if (collision.contactCount > 0)
            data.position = collision.GetContact(0).point;
        else
            data.position = transform.position;

        // try get ball rb velocity
        Vector3 vel = Vector3.zero;
        if (collision.collider != null && collision.collider.attachedRigidbody != null)
            vel = collision.collider.attachedRigidbody.velocity;
        data.velocity = vel;

        // determine prefabName: try PetSpawner -> its petResourcePath -> Resources load; else fallbackResourcePath
        string prefabName = "PetX";
        GameObject chosenPrefab = GetRandomPrefabFromResources(out prefabName);
        data.prefabName = prefabName;

        // random gender
        data.gender = (UnityEngine.Random.value < 0.5f) ? "Male" : "Female";

        // random age
        data.age = UnityEngine.Random.Range(minAge, maxAge + 1);

        // personality
        if (personalityPool != null && personalityPool.Length > 0)
            data.personality = personalityPool[UnityEngine.Random.Range(0, personalityPool.Length)];
        else
            data.personality = "Neutral";

        // power
        float mul = 1f + UnityEngine.Random.Range(-powerVariance, powerVariance);
        data.power = Mathf.Max(1, Mathf.RoundToInt(basePower * mul));

        return data;
    }

    // Try get a random prefab from Resources based on petSpawner.petResourcePath or fallbackResourcePath.
    // Returns the chosen GameObject also, and out the prefab name (string).
    private GameObject GetRandomPrefabFromResources(out string outName)
    {
        outName = "PetX";
        // 1) if petSpawner provided, use its petResourcePath
        string path = null;
        if (petSpawner != null)
        {
            try { path = petSpawner.petResourcePath; } catch { path = null; }
        }
        if (string.IsNullOrEmpty(path)) path = fallbackResourcePath;

        // Try load all GameObjects at path
        try
        {
            var arr = Resources.LoadAll<GameObject>(path);
            if (arr != null && arr.Length > 0)
            {
                var chosen = arr[UnityEngine.Random.Range(0, arr.Length)];
                outName = chosen != null ? chosen.name : outName;
                return chosen;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[ChestBehaviour] Resources.LoadAll failed: " + ex.Message);
        }

        // fallback: attempt using petSpawner.petResourcesFolder if available (compatibility)
        if (petSpawner != null)
        {
            try
            {
                var altField = petSpawner.GetType().GetField("petResourcesFolder");
                if (altField != null)
                {
                    string altPath = altField.GetValue(petSpawner) as string;
                    if (!string.IsNullOrEmpty(altPath))
                    {
                        try
                        {
                            var arr2 = Resources.LoadAll<GameObject>(altPath);
                            if (arr2 != null && arr2.Length > 0)
                            {
                                var chosen2 = arr2[UnityEngine.Random.Range(0, arr2.Length)];
                                outName = chosen2 != null ? chosen2.name : outName;
                                return chosen2;
                            }
                        }
                        catch (Exception) { }
                    }
                }
            }
            catch { }
        }

        // final fallback: try load single GameObject by path
        try
        {
            var single = Resources.Load<GameObject>(path);
            if (single != null) { outName = single.name; return single; }
        }
        catch { }

        // nothing found
        Debug.LogWarning($"[ChestBehaviour] No pet prefabs found at Resources/{path} or alternative paths. Using fallback name.");
        return null;
    }

    // Public helper for UI button: attempt to close serial port(s)
    // It will:
    //  - Try to find any component in the scene that exposes a method named "CloseSerialPort" or "CloseAll" or "Close".
    //  - If found, invoke it via reflection.
    //  - If none found, just log a warning.
    public void CloseSerialPort()
    {
        bool invoked = false;

        // Search all MonoBehaviours for common close methods and invoke the first found
        var all = FindObjectsOfType<MonoBehaviour>();
        foreach (var mb in all)
        {
            if (mb == null) continue;
            var t = mb.GetType();

            // try method names
            string[] tryNames = new string[] { "CloseSerialPort", "CloseAllSerialPorts", "CloseAll", "Close" };
            foreach (var name in tryNames)
            {
                var m = t.GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (m != null && m.GetParameters().Length == 0)
                {
                    try
                    {
                        m.Invoke(mb, null);
                        Debug.Log($"[ChestBehaviour] Invoked {name}() on component {t.Name}");
                        invoked = true;
                        break;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[ChestBehaviour] Failed to invoke {name} on {t.Name}: {ex.Message}");
                        invoked = true; // consider as attempted
                        break;
                    }
                }
            }
            if (invoked) break;
        }

        if (!invoked)
        {
            Debug.LogWarning("[ChestBehaviour] CloseSerialPort: no serial-port-managing component with Close* method found in scene. If you have a custom manager, implement a public CloseSerialPort or CloseAll method.");
        }
    }
}