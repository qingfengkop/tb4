using System.Collections;
using UnityEngine;
using TMPro;

public class ChestSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    public Transform spawnPoint;
    public Transform spawnParent;
    public string chestResourcePath = "chest";

    [Header("Popup")]
    public GameObject popupTemplate;
    public string popupText = "Treasure found!";
    public float popupDuration = 1.5f;
    public float popupRise = 80f;

    private GameObject currentChest;

    public void RequestSpawn()
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("[ChestSpawner] spawnPoint is null.");
            return;
        }

        if (currentChest != null) { Destroy(currentChest); currentChest = null; }

        GameObject prefab = Resources.Load<GameObject>(chestResourcePath);
        if (prefab == null)
        {
            Debug.LogError($"[ChestSpawner] Could not load prefab from Resources/{chestResourcePath}");
            return;
        }

        currentChest = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation, spawnParent);
        currentChest.name = "chest";

        StartCoroutine(ShowPopup());
        Debug.Log("[ChestSpawner] Chest spawned.");
    }

    public void ClearCurrent()
    {
        if (currentChest != null) { Destroy(currentChest); currentChest = null; }
    }

    IEnumerator ShowPopup()
    {
        if (popupTemplate == null) yield break;

        var go = Instantiate(popupTemplate, popupTemplate.transform.parent);
        var tmp = go.GetComponent<TMP_Text>();
        if (tmp != null) tmp.text = popupText;

        float elapsed = 0f;
        Vector3 startPos = go.transform.position;
        while (elapsed < popupDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / popupDuration;
            go.transform.position = startPos + Vector3.up * (popupRise * t);
            if (tmp != null) tmp.alpha = 1f - t;
            yield return null;
        }
        Destroy(go);
    }
}
