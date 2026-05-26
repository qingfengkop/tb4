using System.Collections;
using UnityEngine;
using TMPro;

public class BattleSpawner : MonoBehaviour
{
    [Header("Spawn Points")]
    public Transform playerSpawnPoint;
    public Transform enemySpawnPoint;

    [Header("Resources")]
    public string petResourcePath = "Pets";

    [Header("Popup")]
    public GameObject popupTemplate;
    public string playerPopupText = "Go!";
    public string enemyPopupText = "A challenger appears!";
    public float popupDuration = 1.5f;
    public float popupRise = 80f;

    private GameObject currentPlayerModel;
    private GameObject currentEnemyModel;

    public void RequestSpawn()
    {
        ClearCurrent();
        SpawnPlayerModel();
        SpawnEnemyModel();
    }

    public void ClearCurrent()
    {
        if (currentPlayerModel != null) { Destroy(currentPlayerModel); currentPlayerModel = null; }
        if (currentEnemyModel != null) { Destroy(currentEnemyModel); currentEnemyModel = null; }
    }

    private void SpawnPlayerModel()
    {
        if (playerSpawnPoint == null) return;

        GameObject prefab = PickFromRepository();
        if (prefab == null) return;

        currentPlayerModel = Instantiate(prefab, playerSpawnPoint.position, playerSpawnPoint.rotation);
        currentPlayerModel.AddComponent<PetRotator>();

        StartCoroutine(ShowPopup(playerPopupText));
    }

    private void SpawnEnemyModel()
    {
        if (enemySpawnPoint == null) return;

        GameObject prefab = PickFromResources();
        if (prefab == null) return;

        currentEnemyModel = Instantiate(prefab, enemySpawnPoint.position, enemySpawnPoint.rotation);
        currentEnemyModel.AddComponent<PetRotator>();

        StartCoroutine(ShowPopup(enemyPopupText));
    }

    private GameObject PickFromRepository()
    {
        if (PokemonRepository.Instance == null) return null;
        var all = PokemonRepository.Instance.GetAll();
        if (all == null || all.Count == 0) return null;
        var data = all[Random.Range(0, all.Count)];
        return Resources.Load<GameObject>(petResourcePath + "/" + data.prefabName);
    }

    private GameObject PickFromResources()
    {
        var arr = Resources.LoadAll<GameObject>(petResourcePath);
        if (arr == null || arr.Length == 0) return null;
        return arr[Random.Range(0, arr.Length)];
    }

    IEnumerator ShowPopup(string text)
    {
        if (popupTemplate == null) yield break;

        var go = Instantiate(popupTemplate, popupTemplate.transform.parent);
        var tmp = go.GetComponent<TMP_Text>();
        if (tmp != null) tmp.text = text;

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
