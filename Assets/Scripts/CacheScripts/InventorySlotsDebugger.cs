using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[DisallowMultipleComponent]
public class InventorySlotsDebugger : MonoBehaviour
{
    [Tooltip("指向你的 InventoryUI 脚本所在的 GameObject（可以直接拖 InventoryUI 的 GameObject）")]
    public MonoBehaviour inventoryUIScript; // assign InventoryUI instance object in inspector

    [Tooltip("是否自动在 Start 时运行检测")]
    public bool autoRun = true;

    void Start()
    {
        if (autoRun) RunCheck();
    }

    [ContextMenu("Run Inventory Slot Check")]
    public void RunCheck()
    {
        Debug.Log("[InventorySlotsDebugger] ===== Start Check =====");

        if (inventoryUIScript == null)
        {
            Debug.LogError("[InventorySlotsDebugger] inventoryUIScript 未指派。请把 InventoryUI 的 GameObject 拖到这里。");
            return;
        }
           
        // 通过反射读取常见字段（slotsContainer, slotPrefab, maxSlots 等），兼容不同 InventoryUI 实现
        var t = inventoryUIScript.GetType();
        var slotsContainerField = t.GetField("slotsContainer");
        var slotPrefabField = t.GetField("slotPrefab");
        var maxSlotsField = t.GetField("maxSlots");

        object slotsContainerObj = slotsContainerField != null ? slotsContainerField.GetValue(inventoryUIScript) : null;
        object slotPrefabObj = slotPrefabField != null ? slotPrefabField.GetValue(inventoryUIScript) : null;
        object maxSlotsObj = maxSlotsField != null ? maxSlotsField.GetValue(inventoryUIScript) : null;

        Debug.Log($"[InventorySlotsDebugger] InventoryUI type: {t.Name}");
        Debug.Log($"[InventorySlotsDebugger] slotsContainerField present: {slotsContainerField != null}  value: {slotsContainerObj}");
        Debug.Log($"[InventorySlotsDebugger] slotPrefabField present: {slotPrefabField != null}  value: {slotPrefabObj}");
        Debug.Log($"[InventorySlotsDebugger] maxSlotsField present: {maxSlotsField != null}  value: {maxSlotsObj}");

#if UNITY_EDITOR
        // 判断 slotPrefab 是否是 Prefab Asset（Project 中的 Asset）还是场景实例
        if (slotPrefabObj is GameObject goPrefab)
        {
            var assetPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(goPrefab);
            if (!string.IsNullOrEmpty(assetPath))
                Debug.Log($"[InventorySlotsDebugger] slotPrefab appears to be a Prefab asset. Asset Path: {assetPath}");
            else
                Debug.LogWarning("[InventorySlotsDebugger] slotPrefab does NOT appear to be a Prefab asset (it may be a scene instance).");
        }
#endif

        // 检查 slotsContainer children（实例化的 slots）
        if (slotsContainerObj is Transform container)
        {
            int childCount = container.childCount;
            Debug.Log($"[InventorySlotsDebugger] slotsContainer child count: {childCount}");
            for (int i = 0; i < childCount; i++)
            {
                var child = container.GetChild(i);
                InspectSlotInstance(child.gameObject, i);
            }

            if (childCount == 0)
            {
                Debug.LogWarning("[InventorySlotsDebugger] slotsContainer 没有子对象（未实例化任何 slot）。这通常说明 InventoryUI 在 Awake/Start 阶段没有成功实例化 slotPrefab。");
            }
        }
        else
        {
            Debug.LogWarning("[InventorySlotsDebugger] slotsContainer 不是 Transform 或为 null。请检查 InventoryUI 的 slotsContainer 字段是否正确指向场景中的容器对象。");
        }

        // 如果 slotPrefab 存在，临时 Instantiate 一个副本做深入检查（不加入到逻辑，仅用于检测 prefab 本身是否包含 SlotUI/Image/Button）
        if (slotPrefabObj is GameObject slotPrefabGO)
        {
            Debug.Log("[InventorySlotsDebugger] Instantiating a temporary prefab copy to inspect its components...");
            var temp = Instantiate(slotPrefabGO);
            temp.name = "TEMP_SlotDbg";
            InspectSlotInstance(temp, -1);
            // 立刻销毁（在 Play 模式销毁）
            StartCoroutine(DestroyTempAfterFrame(temp));
        }
        else
        {
            Debug.LogWarning("[InventorySlotsDebugger] slotPrefabObj 不是 GameObject（null 或其它类型）。");
        }

        Debug.Log("[InventorySlotsDebugger] ===== End Check =====");
    }

    IEnumerator DestroyTempAfterFrame(GameObject temp)
    {
        yield return null;
        if (temp != null) Destroy(temp);
    }

    void InspectSlotInstance(GameObject slotGO, int index)
    {
        string prefix = index >= 0 ? $"[Slot #{index}]" : "[Slot Temp]";
        Debug.Log($"{prefix} Inspecting GameObject '{slotGO.name}'");

        var slotUI = slotGO.GetComponent("SlotUI");
        if (slotUI == null)
        {
            Debug.LogWarning($"{prefix} SlotUI component NOT found on prefab instance. This is likely the reason slots appear empty.");
        }
        else
        {
            Debug.Log($"{prefix} SlotUI component found (Type: {slotUI.GetType().Name})");
            // 尝试通过反射读取常见的字段 icon/button
            var t = slotUI.GetType();
            var iconField = t.GetField("icon");
            var buttonField = t.GetField("button");

            object iconObj = iconField != null ? iconField.GetValue(slotUI) : null;
            object buttonObj = buttonField != null ? buttonField.GetValue(slotUI) : null;

            Debug.Log($"{prefix} SlotUI.icon field present: {iconField != null}  value: {iconObj}");
            Debug.Log($"{prefix} SlotUI.button field present: {buttonField != null}  value: {buttonObj}");

            // 更具体的检查 Image / Button 状态：
            var img = slotGO.GetComponentInChildren<UnityEngine.UI.Image>(true);
            if (img != null)
            {
                Debug.Log($"{prefix} Found Image in children: name={img.gameObject.name}, sprite={(img.sprite!=null?img.sprite.name:"(null)")}, enabled={img.enabled}, color.a={img.color.a}");
            }
            else
            {
                Debug.LogWarning($"{prefix} No Image found in children.");
            }

            var btn = slotGO.GetComponentInChildren<UnityEngine.UI.Button>(true);
            if (btn != null)
            {
                Debug.Log($"{prefix} Found Button in children: name={btn.gameObject.name}, interactable={btn.interactable}");
                // Note: Cannot reliably enumerate persistent listeners at runtime without editor API.
            }
            else
            {
                Debug.LogWarning($"{prefix} No Button found in children.");
            }
        }
    }
}