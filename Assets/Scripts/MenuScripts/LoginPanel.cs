using UnityEngine;
using TMPro;

/// <summary>
/// 登录/注册面板。拖�? InputField �? Button，自动绑�? AccountManager API�?
/// </summary>
public class LoginPanel : MonoBehaviour
{
    public GameObject panelRoot;
    public TMP_InputField usernameInput;
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public TMP_Text messageText;

    void Start()
    {
        Root.SetActive(false);
    }

    private GameObject Root => panelRoot != null ? panelRoot : gameObject;

    public void Open()  { Root.SetActive(true); }
    public void Close() { Root.SetActive(false); }

    public void OnRegister()
    {
        if (AccountManager.Instance == null) return;

        bool ok = AccountManager.Instance.Register(
            usernameInput.text.Trim(),
            emailInput.text.Trim(),
            passwordInput.text
        );

        ShowMessage(ok ? "Registered!" : "Username taken or invalid.");
        if (ok) { ClearInputs(); Close(); }
    }

    public void OnLogin()
    {
        if (AccountManager.Instance == null) return;

        bool ok = AccountManager.Instance.Login(
            usernameInput.text.Trim(),
            passwordInput.text
        );

        ShowMessage(ok ? "Logged in!" : "Wrong username or password.");
        if (ok) { ClearInputs(); Close(); }
    }

    private void ClearInputs()
    {
        if (usernameInput != null) usernameInput.text = "";
        if (emailInput != null) emailInput.text = "";
        if (passwordInput != null) passwordInput.text = "";
    }

    private void ShowMessage(string msg)
    {
        if (messageText != null) messageText.text = msg;
        Debug.Log("[LoginPanel] " + msg);
    }
}
