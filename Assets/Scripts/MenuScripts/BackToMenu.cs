using UnityEngine;

public class BackToMenu : MonoBehaviour
{
    public void Go()
    {
        SceneTransition.LoadScene("Menu");
    }
}
