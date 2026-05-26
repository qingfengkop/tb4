using UnityEngine;

public class RaycastTester : MonoBehaviour
{
    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Camera cam = Camera.main;
            Ray r = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            Debug.Log("[RaycastTester] Shoot ray from " + Input.mousePosition);
            if (Physics.Raycast(r, out hit, 100f))
            {
                Debug.Log("[RaycastTester] Hit: " + hit.collider.name + " (obj: " + hit.collider.gameObject.name + ")");
            }
            else
            {
                Debug.Log("[RaycastTester] No hit");
            }
        }
    }
}