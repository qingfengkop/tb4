using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class PokemonRepository : MonoBehaviour
{
    public static PokemonRepository Instance { get; private set; }
    [Tooltip("C:\\Users\\LzY\\AppData\\LocalLow\\DefaultCompany\\tb4")]
    public string saveFileName = "captured_pets.json";

    private List<CaptureData> stored = new List<CaptureData>();
    private string SavePath =>
        AccountManager.Instance != null
            ? AccountManager.Instance.GetDataPath()
            : Path.Combine(Application.persistentDataPath, saveFileName);

    // ������� event �������ݱ��ʱˢ�� UI
    public event Action OnChanged;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        // 有 AccountManager → 由它控制加载；没有 → 走通用文件（向后兼容）
        if (AccountManager.Instance == null)
            Load();
    }

    public void Add(CaptureData data)
    {
        if (data == null) return;
        stored.Add(data);
        Save();
        Debug.Log($"[PokemonRepository] Added {data.prefabName} id={data.id}. Total={stored.Count}");
        OnChanged?.Invoke();
    }

    public List<CaptureData> GetAll()
    {
        return new List<CaptureData>(stored);
    }

    public CaptureData GetById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return stored.Find(x => x.id == id);
    }

    public bool Exists(string id)
    {
        return GetById(id) != null;
    }

    public void RemoveById(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            Debug.LogWarning("[PokemonRepository] RemoveById called with null/empty id.");
            return;
        }

        var it = GetById(id);
        if (it != null)
        {
            stored.Remove(it);
            Save();
            Debug.Log($"[PokemonRepository] Removed id={id}. Remaining={stored.Count}");
            OnChanged?.Invoke();
        }
        else
        {
            Debug.LogWarning($"[PokemonRepository] RemoveById: id={id} not found. CurrentCount={stored.Count}");
            DebugPrintAll(); // �����Ų飬��ӡ��ǰ���� id/name
        }
    }

    /// <summary>存储到指定路径（供 AccountManager 切换账号时用）</summary>
    public void SaveToPath(string path)
    {
        try
        {
            Wrapper w = new Wrapper { items = stored };
            File.WriteAllText(path, JsonUtility.ToJson(w, true));
        }
        catch (Exception e) { Debug.LogError("[PokemonRepository] SaveToPath failed: " + e); }
    }

    /// <summary>从指定路径加载（供 AccountManager 切换账号时用）</summary>
    public void LoadFromPath(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var w = JsonUtility.FromJson<Wrapper>(File.ReadAllText(path));
                stored = w?.items ?? new List<CaptureData>();
            }
            else stored = new List<CaptureData>();
            OnChanged?.Invoke();
            Debug.Log($"[PokemonRepository] Loaded {stored.Count} items from {path}");
        }
        catch (Exception e) { Debug.LogError("[PokemonRepository] LoadFromPath failed: " + e); }
    }

    /// <summary>清除静态实例（供 AccountManager 注销时用）</summary>
    public static void ClearInstance()
    {
        if (Instance != null)
        {
            Instance.stored.Clear();
            Instance.OnChanged?.Invoke();
        }
    }

    public void ClearAll()
    {
        stored.Clear();
        Save();
        Debug.Log("[PokemonRepository] Cleared all stored items.");
        OnChanged?.Invoke();
    }

    private void Save()
    {
        try
        {
            Wrapper w = new Wrapper { items = stored };
            string json = JsonUtility.ToJson(w, true);
            File.WriteAllText(SavePath, json);
            Debug.Log($"[PokemonRepository] Saved {stored.Count} items to {SavePath}");
        }
        catch (Exception e)
        {
            Debug.LogError("[PokemonRepository] Save failed: " + e);
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(SavePath))
            {
                stored = new List<CaptureData>();
                Debug.Log($"[PokemonRepository] No save file found at {SavePath}. Starting with empty repository.");
                return;
            }
            string json = File.ReadAllText(SavePath);
            var w = JsonUtility.FromJson<Wrapper>(json);
            stored = w != null && w.items != null ? w.items : new List<CaptureData>();
            Debug.Log($"[PokemonRepository] Loaded {stored.Count} captured pets from {SavePath}");
        }
        catch (Exception e)
        {
            Debug.LogError("[PokemonRepository] Load failed: " + e);
            stored = new List<CaptureData>();
        }
    }

    // ���Ը������ڿ���̨��ӡ������Ŀ�� id �� prefabName�������Ų飩
    public void DebugPrintAll()
    {
        if (stored == null || stored.Count == 0)
        {
            Debug.Log("[PokemonRepository] DebugPrintAll: no items stored.");
            return;
        }

        Debug.Log($"[PokemonRepository] DebugPrintAll: total={stored.Count}");
        for (int i = 0; i < stored.Count; i++)
        {
            var it = stored[i];
            Debug.Log($"  [{i}] id={it.id} prefabName={it.prefabName}");
        }
    }

    [Serializable]
    private class Wrapper
    {
        public List<CaptureData> items;
    }
}