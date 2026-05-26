using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MissingScriptFinder : MonoBehaviour
{
    [ContextMenu("Find Missing Scripts in Scene")]
    void FindMissing()
    {
#if UNITY_EDITOR
        var all = GameObject.FindObjectsOfType<GameObject>();
        foreach (var go in all)
        {
            var components = go.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == null)
                {
                    Debug.Log($"Missing script in GameObject: {GetFullPath(go)}", go);
                }
            }
        }
#endif
    }

    string GetFullPath(GameObject go)
    {
        string path = go.name;
        Transform t = go.transform.parent;
        while (t != null)
        {
            path = t.name + "/" + path;
            t = t.parent;
        }
        return path;
    }
}