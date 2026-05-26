using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SlotUI : MonoBehaviour
{
    [Header("References")]
    public Image icon;
    public Button button;

    [Header("Fallbacks")]
    public Sprite emptySprite; // 在 Inspector 指定一个占位图（推荐）

    // 诊断开关
    public bool verbose = true;
    public float waitForSetDataSeconds = 0.5f;

    private CaptureData currentData;
    private bool setDataCalled = false;

    void Awake()
    {
        if (verbose) Debug.Log($"[SlotUI][Awake] ({name}) starting. active={gameObject.activeInHierarchy}");

        if (icon == null)
            icon = GetComponentInChildren<Image>(true);

        if (button == null)
            button = GetComponentInChildren<Button>(true);

        if (button != null)
        {
            // 确保运行时有监听器（避免依赖 Inspector 指向场景对象）
            button.onClick.RemoveListener(OnClick);
            button.onClick.AddListener(OnClick);
        }

        if (icon != null)
        {
            string sname = icon.sprite != null ? icon.sprite.name : "(null)";
            if (verbose) Debug.Log($"[SlotUI][Awake] icon.sprite={sname} enabled={icon.enabled}");
        }
    }

    IEnumerator Start()
    {
        // 如果在短时间内没有收到 SetData，会警告以便调试 InventoryUI 是否调用了 Refresh
        yield return new WaitForSeconds(waitForSetDataSeconds);
        if (!setDataCalled)
        {
            string spriteName = "(none)";
            if (icon != null) spriteName = icon.sprite != null ? icon.sprite.name : "(null)";
            Debug.LogWarning($"[SlotUI][Start] ({name}) No SetData called within {waitForSetDataSeconds} s. Likely InventoryUI did not call SetData after instantiation. icon.sprite={spriteName}");
            Debug.Log($"[SlotUI][Start] ({name}) Call stack:\n{System.Environment.StackTrace}");
        }
    }

    // 被 InventoryUI 调用
    public void SetData(CaptureData data)
    {
        setDataCalled = true;
        currentData = data;

        if (data == null)
        {
            if (verbose) Debug.Log($"[SlotUI][SetData] ({name}) called with null data -> applying empty.");
            ApplyEmptySprite();
            if (button != null) button.interactable = false;
            return;
        }

        if (verbose) Debug.Log($"[SlotUI][SetData] ({name}) data.prefabName='{data.prefabName}' id='{data.id}'");

        Sprite s = null;
        try
        {
            // 1) 首先尝试项目中已有的 SpriteLoader（若存在）
            s = SpriteLoader.GetSpriteFor(data);
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[SlotUI][SetData] SpriteLoader.GetSpriteFor threw exception: {ex}");
        }

        // 2) 若仍然为 null，尝试使用 Resources.Load 进行额外诊断（便于定位资源路径问题）
        if (s == null && !string.IsNullOrEmpty(data.prefabName))
        {
            try
            {
                var test = Resources.Load<Sprite>(data.prefabName); // 仅做诊断尝试
                if (test != null)
                {
                    Debug.Log($"[SlotUI][SetData] Resources.Load found sprite for '{data.prefabName}' (name={test.name}). Using it as fallback.");
                    s = test;
                }
                else
                {
                    Debug.LogWarning($"[SlotUI][SetData] Resources.Load did NOT find sprite named '{data.prefabName}'.");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SlotUI][SetData] Resources.Load threw: {ex}");
            }
        }

        if (s != null)
        {
            icon.sprite = s;
            icon.color = Color.white;
            icon.enabled = true;
            if (verbose) Debug.Log($"[SlotUI][SetData] ({name}) applied sprite '{s.name}'.");
            if (button != null) button.interactable = true;
            return;
        }

        // 3) 都没有，使用 empty fallback
        Debug.LogWarning($"[SlotUI][SetData] ({name}) SpriteLoader returned null for '{data.prefabName}'. Using empty fallback if any.");
        ApplyEmptySprite();
        if (button != null) button.interactable = false;
    }

    void ApplyEmptySprite()
    {
        try
        {
            if (icon == null) return;

            if (emptySprite != null)
            {
                icon.sprite = emptySprite;
                icon.color = Color.white;
                icon.enabled = true;
                if (verbose) Debug.Log($"[SlotUI] Applied inspector emptySprite fallback on '{name}'.");
                return;
            }

            // 如果项目中有 SpriteLoader.GetEmptySprite，尝试使用
            Sprite loaderEmpty = null;
            try
            {
                loaderEmpty = SpriteLoader.GetEmptySprite();
            }
            catch { loaderEmpty = null; }

            if (loaderEmpty != null)
            {
                icon.sprite = loaderEmpty;
                icon.color = Color.white;
                icon.enabled = true;
                if (verbose) Debug.Log($"[SlotUI] Applied SpriteLoader empty sprite '{loaderEmpty.name}' on '{name}'.");
            }
            else
            {
                // 无任何占位图：禁用 Image（这会导致视觉上空白）
                icon.sprite = null;
                icon.enabled = false;
                Debug.Log("[SlotUI] No empty sprite available; icon disabled.");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[SlotUI] ApplyEmptySprite exception: {ex}");
        }
    }

    public void OnClick()
{
    Debug.Log($"[SlotUI] OnClick invoked. currentData is null? {currentData == null}");
    if (currentData != null)
    {
        Debug.Log($"[SlotUI] currentData.prefabName='{currentData.prefabName}' - calling DetailPanel/preview");

        // 如果你已有 DetailPanel.Show(currentData)，保持原逻辑：
        DetailPanel.Instance?.Show(currentData);

        // 直接调用 ModelPreviewController 作快速排查（临时）：
        if (ModelPreviewController.Instance != null)
        {
            // 如果 prefabName 可能包含路径，调整拼接；你为 Resources/Pets 下的预制体
            string prefabName = currentData.prefabName;
            Debug.Log($"[SlotUI] Direct Test: calling ModelPreviewController.ShowPrefab('{prefabName}')");
            ModelPreviewController.Instance.ShowPrefab(prefabName);
        }
        else
        {
            Debug.LogWarning("[SlotUI] ModelPreviewController.Instance is null at OnClick time.");
        }
    }
}
}