using UnityEngine;

public class SceneSwitcher : MonoBehaviour
{
    public void LoadARScene()
    {
        SceneTransition.LoadScene("ARScene");
    }
}