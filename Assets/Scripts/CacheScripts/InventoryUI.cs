using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    public Transform slotsContainer;
    public GameObject slotPrefab;
    public int maxSlots = 20;

    [Header("Sort")]
    public TMPro.TMP_Dropdown sortDropdown;

    private enum SortType { TimeDesc, TimeAsc, PowerDesc, PowerAsc, NameAsc, NameDesc }
    private SortType currentSort = SortType.TimeDesc;

    private List<SlotUI> slots = new List<SlotUI>();
    private Coroutine waitForRepoCoroutine;

    void Awake()
    {
        if (slotsContainer == null || slotPrefab == null)
        {
            Debug.LogError("[InventoryUI] slotsContainer or slotPrefab is not assigned.");
            enabled = false;
            return;
        }

        for (int i = slotsContainer.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying)
                Destroy(slotsContainer.GetChild(i).gameObject);
            else
                DestroyImmediate(slotsContainer.GetChild(i).gameObject);
        }

        slots.Clear();
        for (int i = 0; i < maxSlots; i++)
        {
            var go = Instantiate(slotPrefab, slotsContainer);
            go.name = $"Slot_{i}";
            var slot = go.GetComponent<SlotUI>();
            if (slot == null)
            {
                Debug.LogError("SlotPrefab must have SlotUI component.");
                continue;
            }
            slots.Add(slot);
        }

        // 初始化下拉菜单
        if (sortDropdown != null)
        {
            sortDropdown.ClearOptions();
            sortDropdown.AddOptions(new List<string>
            {
                "Time ↓", "Time ↑",
                "Power ↓", "Power ↑",
                "Name A-Z", "Name Z-A"
            });
            sortDropdown.onValueChanged.AddListener(OnSortChanged);
        }
    }

    void OnEnable()
    {
        if (!enabled) return;
        Refresh();
        if (PokemonRepository.Instance != null)
            PokemonRepository.Instance.OnChanged += Refresh;
        else if (waitForRepoCoroutine == null)
            waitForRepoCoroutine = StartCoroutine(WaitForRepositoryAndSubscribe());
    }

    void OnDisable()
    {
        if (waitForRepoCoroutine != null) { StopCoroutine(waitForRepoCoroutine); waitForRepoCoroutine = null; }
        if (PokemonRepository.Instance != null) PokemonRepository.Instance.OnChanged -= Refresh;
    }

    private IEnumerator WaitForRepositoryAndSubscribe()
    {
        float timeout = 5f, start = Time.time;
        while (PokemonRepository.Instance == null)
        {
            if (Time.time - start > timeout) { waitForRepoCoroutine = null; yield break; }
            yield return null;
        }
        PokemonRepository.Instance.OnChanged += Refresh;
        Refresh();
        waitForRepoCoroutine = null;
    }

    public void Refresh()
    {
        if (!enabled || PokemonRepository.Instance == null) return;
        var items = Sort(PokemonRepository.Instance.GetAll());
        for (int i = 0; i < slots.Count; i++)
            slots[i].SetData(i < items.Count ? items[i] : null);
    }

    private void OnSortChanged(int index)
    {
        currentSort = (SortType)index;
        Refresh();
    }

    private List<CaptureData> Sort(List<CaptureData> list)
    {
        var sorted = new List<CaptureData>(list);
        switch (currentSort)
        {
            case SortType.TimeDesc:
                sorted.Sort((a, b) => b.capturedAt.CompareTo(a.capturedAt)); break;
            case SortType.TimeAsc:
                sorted.Sort((a, b) => a.capturedAt.CompareTo(b.capturedAt)); break;
            case SortType.PowerDesc:
                sorted.Sort((a, b) => b.power.CompareTo(a.power)); break;
            case SortType.PowerAsc:
                sorted.Sort((a, b) => a.power.CompareTo(b.power)); break;
            case SortType.NameAsc:
                sorted.Sort((a, b) => string.Compare(a.prefabName, b.prefabName)); break;
            case SortType.NameDesc:
                sorted.Sort((a, b) => string.Compare(b.prefabName, a.prefabName)); break;
        }
        return sorted;
    }

    void OnDestroy()
    {
        if (sortDropdown != null) sortDropdown.onValueChanged.RemoveListener(OnSortChanged);
    }
}
