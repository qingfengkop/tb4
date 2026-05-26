using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class SlotDiagnostics : MonoBehaviour
{
    // 可选：把这个脚本挂在 slot prefab 上用于打印 prefab 在运行时的内部行为
    public bool verbose = true;

    private Image icon;
    private Button button;

    void Awake()
    {
        icon = GetComponentInChildren<Image>(true);
        button = GetComponentInChildren<Button>(true);

        if (verbose)
        {
            Debug.Log($"[SlotDiagnostics] Awake on '{gameObject.name}' - found Image: {(icon!=null?icon.gameObject.name:"null")}, sprite={(icon!=null && icon.sprite!=null?icon.sprite.name:"(null)")}, Button: {(button!=null?button.gameObject.name:"null")}");
        }

        if (button != null)
        {
            // 记录这次我们是否已经为 button 添加监听（示例：添加一个临时 listener 做记录）
            // 注意：如果 SlotUI 自己也添加监听，这个不会替代它；只是用于确认 Button 可用
            button.onClick.AddListener(OnTempClick);
        }
    }

    void OnTempClick()
    {
        Debug.Log($"[SlotDiagnostics] Button clicked on slot '{gameObject.name}' - (diagnostic listener).");
    }

    // 如果你有 SlotUI.SetData 方法，可以在 SlotUI 中调用这个诊断方法或在 SlotUI里嵌入日志。
    public void ReportSetDataCalled(object data)
    {
        Debug.Log($"[SlotDiagnostics] ReportSetDataCalled on '{gameObject.name}' - data is {(data==null? "null": data.ToString())}");
    }

    void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OnTempClick);
        }
    }
}