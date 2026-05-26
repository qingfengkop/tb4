using System.Collections;
using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public class PetSpawner : MonoBehaviour
{
	[Header("Spawn points")]
	public Transform[] spawnPoints;
	public Transform spawnParent;
	[Header("Resources path (relative to Assets/Resources)")]
	[Tooltip("e.g. \"Pets\" or \"Pets/MyPrefab\" -- do NOT start with /")]
	public string petResourcePath = "Pets";

	[Header("Popup")]
	public GameObject popupTemplate;
	public string popupText = "A wild pet appeared!";
	public float popupDuration = 1.5f;
	public float popupRise = 80f;

	[Header("Behavior")]
	[Tooltip("If true, PetSpawner will automatically spawn a pet during initialization. If false, spawning must be triggered explicitly (e.g. via UI button).")]
	public bool autoSpawnOnInit = false;

	private GameObject[] petPrefabsCache = null;
	private GameObject petPrefabCache = null;

	private GameObject currentPet;
	private bool initialized = false;

	void Awake()
	{
		LoadPrefabsFromResources_WithDiagnostics();
	}

	void Start()
	{
		ForceInit();
	}

	public void ForceInit()
	{
		EnsureSpawnPoints();
		if (!initialized) { initialized = true; Debug.Log("[PetSpawner] ForceInit: initializing."); }

		if (currentPet == null)
		{
			if (autoSpawnOnInit)
			{
				SpawnPet();
			}
			else
			{
				Debug.Log("[PetSpawner] ForceInit: autoSpawnOnInit is false; skipping auto spawn.");
			}
		}
		else
		{
			Debug.Log("[PetSpawner] ForceInit: currentPet already exists, skipping SpawnPet.");
		}
	}

	private void EnsureSpawnPoints()
	{
		if (spawnParent != null && spawnParent.childCount > 0)
		{
			spawnPoints = new Transform[spawnParent.childCount];
			for (int i = 0; i < spawnParent.childCount; i++) spawnPoints[i] = spawnParent.GetChild(i);
			Debug.Log($"[PetSpawner] EnsureSpawnPoints: found {spawnPoints.Length} under spawnParent.");
			return;
		}

		bool needFind = spawnPoints == null || spawnPoints.Length == 0;
		if (!needFind)
		{
			for (int i = 0; i < spawnPoints.Length; i++)
				if (spawnPoints[i] == null) { needFind = true; break; }
		}

		if (needFind)
		{
			var gos = GameObject.FindGameObjectsWithTag("SpawnPoint");
			if (gos != null && gos.Length > 0)
			{
				spawnPoints = new Transform[gos.Length];
				for (int i = 0; i < gos.Length; i++) spawnPoints[i] = gos[i].transform;
				Debug.Log($"[PetSpawner] EnsureSpawnPoints: auto-found {spawnPoints.Length} spawnPoints by tag.");
			}
			else
			{
				Debug.LogWarning("[PetSpawner] EnsureSpawnPoints: no spawnPoints found.");
			}
		}
	}

	private void LoadPrefabsFromResources_WithDiagnostics()
	{
		petPrefabsCache = null;
		petPrefabCache = null;

		if (string.IsNullOrEmpty(petResourcePath))
		{
			Debug.LogWarning("[PetSpawner] LoadPrefabs: petResourcePath is empty.");
			return;
		}

		string path = petResourcePath.Trim();
		if (path.StartsWith("/")) path = path.TrimStart('/');

		Debug.Log($"[PetSpawner] LoadPrefabs: attempting to load from Resources/{path} ...");

		var goArr = Resources.LoadAll<GameObject>(path);
		if (goArr != null && goArr.Length > 0)
		{
			petPrefabsCache = goArr;
			petPrefabCache = goArr[0];
			Debug.Log($"[PetSpawner] LoadPrefabs: found {goArr.Length} GameObject prefabs at Resources/{path}.");
			return;
		}

		var objs = Resources.LoadAll(path, typeof(Object));
		if (objs != null && objs.Length > 0)
		{
			Debug.Log($"[PetSpawner] LoadPrefabs: Resources.LoadAll(path, typeof(Object)) returned {objs.Length} objects at Resources/{path}.");
			var gos = new System.Collections.Generic.List<GameObject>();
			foreach (var o in objs)
			{
				if (o is GameObject go) gos.Add(go);
			}
			if (gos.Count > 0)
			{
				petPrefabsCache = gos.ToArray();
				petPrefabCache = petPrefabsCache[0];
				Debug.Log($"[PetSpawner] LoadPrefabs: after scanning objects found {petPrefabsCache.Length} GameObject(s).");
				return;
			}
		}

		var single = Resources.Load<GameObject>(path);
		if (single != null)
		{
			petPrefabCache = single;
			petPrefabsCache = new GameObject[] { single };
			Debug.Log($"[PetSpawner] LoadPrefabs: loaded single GameObject prefab Resources/{path}.");
			return;
		}

		Debug.LogError($"[PetSpawner] LoadPrefabs: no prefabs found at Resources/{path}.");
	}

	public void SpawnPet()
	{
		if (spawnPoints == null || spawnPoints.Length == 0)
		{
			Debug.LogError("[PetSpawner] SpawnPet: spawnPoints not set or empty.");
			return;
		}

		if (currentPet != null)
		{
			Destroy(currentPet);
			currentPet = null;
		}

		if ((petPrefabsCache == null || petPrefabsCache.Length == 0) && petPrefabCache == null)
		{
			LoadPrefabsFromResources_WithDiagnostics();
		}

		GameObject chosenPrefab = null;
		if (petPrefabsCache != null && petPrefabsCache.Length > 0)
		{
			chosenPrefab = petPrefabsCache[Random.Range(0, petPrefabsCache.Length)];
		}
		else if (petPrefabCache != null)
		{
			chosenPrefab = petPrefabCache;
		}
		else
		{
			Debug.LogError($"[PetSpawner] SpawnPet: Pet prefab not found at Resources/{petResourcePath}");
			return;
		}

		int idx = Random.Range(0, spawnPoints.Length);
		var sp = spawnPoints[idx];
		if (sp == null)
		{
			Debug.LogError($"[PetSpawner] SpawnPet: selected spawn point index {idx} is null.");
			return;
		}

		currentPet = Instantiate(chosenPrefab, sp.position, sp.rotation);
		currentPet.tag = "Pet";
		currentPet.AddComponent<PetRotator>();
		StartCoroutine(ShowPopup());
		Debug.Log($"[PetSpawner] SpawnPet: instantiated '{chosenPrefab.name}' at spawn index {idx}.");
	}

	public void RequestSpawn()
	{
		Debug.Log("[PetSpawner] RequestSpawn called by UI.");
		EnsureSpawnPoints();
		LoadPrefabsFromResources_WithDiagnostics();
		SpawnPet();
	}

	public void OnPetCaptured()
	{
		if (currentPet != null) Destroy(currentPet);
		StartCoroutine(RespawnDelay(1.5f));
	}

	IEnumerator RespawnDelay(float delay)
	{
		yield return new WaitForSeconds(delay);
		EnsureSpawnPoints();
		SpawnPet();
	}

	public void SetAutoSpawnOnInit(bool enable)
	{
		autoSpawnOnInit = enable;
		Debug.Log($"[PetSpawner] SetAutoSpawnOnInit -> {autoSpawnOnInit}");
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
