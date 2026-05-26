using UnityEngine;
using UnityEngine.EventSystems;

public class PreviewInteraction : MonoBehaviour
{
    [Header("References")]
    public Transform targetRoot;
    public Camera previewCamera;
    public RectTransform interactionArea;

    [Header("Interaction")]
    public float rotateSpeed = 0.25f;
    public float zoomSpeed = 0.02f;
    public float minDistance = 0.5f;
    public float maxDistance = 5f;

    private Vector3 lastPointer;
    private bool dragging = false;

    void Update()
    {
        if (targetRoot == null || previewCamera == null) return;

        // 鼠标/单指按下开始拖拽
        if (Input.GetMouseButtonDown(0))
        {
            bool allow = true;
            if (interactionArea != null)
            {
                allow = RectTransformUtility.RectangleContainsScreenPoint(interactionArea, Input.mousePosition, null);
            }
            else
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) allow = false;
            }

            if (allow)
            {
                dragging = true;
                lastPointer = Input.mousePosition;
                Debug.Log("[PreviewInteraction] Dragging started at " + lastPointer);
            }
            else dragging = false;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            if (dragging) Debug.Log("[PreviewInteraction] Dragging ended");
            dragging = false;
        }

        if (dragging)
        {
            Vector3 cur = Input.mousePosition;
            Vector3 delta = cur - lastPointer;
            float yaw = -delta.x * rotateSpeed;
            float pitch = delta.y * rotateSpeed;

            targetRoot.Rotate(Vector3.up, yaw, Space.World);
            targetRoot.Rotate(Vector3.right, pitch, Space.Self);

            lastPointer = cur;
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 1e-6f)
        {
            ZoomByDelta(-scroll * 5f);
            Debug.Log($"[PreviewInteraction] MouseScroll zoom delta={scroll}");
        }

        if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);
            if (t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved)
            {
                Vector2 prev0 = t0.position - t0.deltaPosition;
                Vector2 prev1 = t1.position - t1.deltaPosition;
                float prevDist = (prev0 - prev1).magnitude;
                float curDist = (t0.position - t1.position).magnitude;
                float delta = (curDist - prevDist) * zoomSpeed;
                ZoomByDelta(-delta);
                Debug.Log($"[PreviewInteraction] Touch pinch zoom delta={delta}");
            }
        }
    }

    void ZoomByDelta(float delta)
    {
        if (previewCamera == null || targetRoot == null) return;
        Vector3 dir = (previewCamera.transform.position - targetRoot.position).normalized;
        float curDist = Vector3.Distance(previewCamera.transform.position, targetRoot.position);
        float newDist = Mathf.Clamp(curDist + delta, minDistance, maxDistance);
        previewCamera.transform.position = targetRoot.position + dir * newDist;
        Debug.Log($"[PreviewInteraction] ZoomByDelta: curDist={curDist:F3} newDist={newDist:F3}");
    }
}