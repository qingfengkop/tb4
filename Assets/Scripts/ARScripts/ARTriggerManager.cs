using UnityEngine;

public class ARTriggerManager : MonoBehaviour
{
    public enum ARMode
    {
        None,
        Capture,
        Chest,
        Battle
    }

    [Header("References")]
    public PetSpawner petSpawner;
    public ChestSpawner chestSpawner;
    public BattleSpawner battleSpawner;

    [Header("Button Names (按名称查找)")]
    [Tooltip("场景中「捕捉」按钮的 GameObject 名称")]
    public string captureButtonName = "BtnCapture";
    [Tooltip("场景中「宝箱」按钮的 GameObject 名称")]
    public string chestButtonName = "BtnChest";
    [Tooltip("场景中「对战」按钮的 GameObject 名称")]
    public string battleButtonName = "BtnBattle";

    [Header("Debug")]
    public bool debugLog = true;

    public ARMode CurrentMode { get; private set; } = ARMode.None;

    void Start()
    {
        CurrentMode = ARMode.None;

        // 按名称在场景中查找按钮并绑定（不依赖序列化引用，场景跳转安全）
        BindButton(captureButtonName, ActivateCaptureMode);
        BindButton(chestButtonName, ActivateChestMode);
        BindButton(battleButtonName, ActivateBattleMode);

        // 诊断：检查 EventSystem
        var es = FindObjectOfType<UnityEngine.EventSystems.EventSystem>();
        if (es == null)
            Debug.LogError("[ARTriggerManager] ⚠ 场景中缺少 EventSystem！");
        else if (debugLog)
            Debug.Log($"[ARTriggerManager] EventSystem 就绪: {es.name}");

        // 诊断：检查关键引用
        if (petSpawner == null) Debug.LogError("[ARTriggerManager] ⚠ petSpawner 未赋值！");
        if (chestSpawner == null) Debug.LogError("[ARTriggerManager] ⚠ chestSpawner 未赋值！");
        if (battleSpawner == null) Debug.LogError("[ARTriggerManager] ⚠ battleSpawner 未赋值！");

        if (debugLog)
            Debug.Log("[ARTriggerManager] 初始化完成。");
    }

    private void BindButton(string goName, UnityEngine.Events.UnityAction action)
    {
        if (string.IsNullOrEmpty(goName))
        {
            Debug.LogError("[ARTriggerManager] ⚠ 按钮名称为空！");
            return;
        }

        var go = GameObject.Find(goName);
        if (go == null)
        {
            Debug.LogError($"[ARTriggerManager] ⚠ 场景中未找到按钮: {goName}");
            return;
        }

        var btn = go.GetComponent<UnityEngine.UI.Button>();
        if (btn == null)
        {
            Debug.LogError($"[ARTriggerManager] ⚠ {goName} 上无 Button 组件！");
            return;
        }

        btn.onClick.AddListener(action);
        if (debugLog)
            Debug.Log($"[ARTriggerManager] 已绑定按钮: {goName}");
    }

    void OnDestroy()
    {
        UnbindButton(captureButtonName, ActivateCaptureMode);
        UnbindButton(chestButtonName, ActivateChestMode);
        UnbindButton(battleButtonName, ActivateBattleMode);
    }

    private void UnbindButton(string goName, UnityEngine.Events.UnityAction action)
    {
        if (string.IsNullOrEmpty(goName)) return;
        var go = GameObject.Find(goName);
        if (go == null) return;
        var btn = go.GetComponent<UnityEngine.UI.Button>();
        if (btn != null) btn.onClick.RemoveListener(action);
    }

    public void ActivateCaptureMode()
    {
        ClearCurrentMode();
        CurrentMode = ARMode.Capture;

        if (debugLog)
            Debug.Log("[ARTriggerManager] ActivateCaptureMode");

        if (petSpawner != null)
        {
            petSpawner.RequestSpawn();
        }
        else
        {
            Debug.LogWarning("[ARTriggerManager] PetSpawner is null.");
        }
    }

    public void ActivateChestMode()
    {
        ClearCurrentMode();
        CurrentMode = ARMode.Chest;

        if (debugLog)
            Debug.Log("[ARTriggerManager] ActivateChestMode");

        if (chestSpawner != null)
        {
            var method = chestSpawner.GetType().GetMethod("RequestSpawn");
            if (method != null)
            {
                method.Invoke(chestSpawner, null);
            }
            else
            {
                Debug.LogWarning("[ARTriggerManager] Chest spawner has no RequestSpawn() method.");
            }
        }
        else
        {
            Debug.LogWarning("[ARTriggerManager] chestSpawner is null.");
        }
    }

    public void ActivateBattleMode()
    {
        ClearCurrentMode();
        CurrentMode = ARMode.Battle;

        if (debugLog)
            Debug.Log("[ARTriggerManager] ActivateBattleMode");

        if (battleSpawner != null)
        {
            var method = battleSpawner.GetType().GetMethod("RequestSpawn");
            if (method != null)
            {
                method.Invoke(battleSpawner, null);
            }
            else
            {
                Debug.LogWarning("[ARTriggerManager] Battle spawner has no RequestSpawn() method.");
            }
        }
        else
        {
            Debug.LogWarning("[ARTriggerManager] battleSpawner is null.");
        }
    }

    public void ClearCurrentMode()
    {
        if (debugLog)
            Debug.Log($"[ARTriggerManager] ClearCurrentMode: previous = {CurrentMode}");

        CurrentMode = ARMode.None;

        if (petSpawner != null)
        {
            var existingPet = GameObject.FindWithTag("Pet");
            if (existingPet != null) Destroy(existingPet);
        }

        if (chestSpawner != null)
        {
            var method = chestSpawner.GetType().GetMethod("ClearCurrent");
            if (method != null)
            {
                method.Invoke(chestSpawner, null);
            }
        }

        if (battleSpawner != null)
        {
            var method = battleSpawner.GetType().GetMethod("ClearCurrent");
            if (method != null)
            {
                method.Invoke(battleSpawner, null);
            }
        }
    }
}