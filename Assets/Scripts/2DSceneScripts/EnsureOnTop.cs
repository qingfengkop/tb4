// EnsureOnTop.cs
using UnityEngine;
public class EnsureOnTop : MonoBehaviour {
    void Start() {
        // 把 UI 对象放到父节点最后，保证在同层级中绘制最上层
        transform.SetAsLastSibling();
    }
}