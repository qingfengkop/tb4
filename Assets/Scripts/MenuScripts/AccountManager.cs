using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// 轻量本地账号系统。用户名 + 邮箱 + 密码注册，SHA256 哈希存储。
/// </summary>
public class AccountManager : MonoBehaviour
{
    public static AccountManager Instance { get; private set; }

    public string CurrentAccount { get; private set; }

    private string AccountFile => Path.Combine(Application.persistentDataPath, "accounts.json");
    private List<AccountEntry> accounts = new List<AccountEntry>();

    [Serializable]
    private class AccountEntry
    {
        public string username;
        public string email;
        public string passwordHash;
    }

    [Serializable]
    private class AccountListWrapper
    {
        public List<AccountEntry> list = new List<AccountEntry>();
        public string lastLogin;
    }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadAccounts(); // 只读账号列表，不登录
    }

    void Start()
    {
        // 等 PokemonRepository 就绪后再自动登录
        if (!string.IsNullOrEmpty(lastLoginUser))
            SwitchToAccount(lastLoginUser);
    }

    private string lastLoginUser;

    // ==================== 公开 API ====================

    /// <summary>注册新账号。成功返回 true，用户名已存在返回 false。</summary>
    public bool Register(string username, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return false;

        if (accounts.Exists(a => a.username == username))
            return false;

        accounts.Add(new AccountEntry
        {
            username = username,
            email = email,
            passwordHash = Hash(password)
        });
        SaveAccounts();
        SwitchToAccount(username); // 注册即登录，当场创建专属数据文件
        return true;
    }

    /// <summary>登录。成功返回 true 并切换宠物数据，失败返回 false。</summary>
    public bool Login(string username, string password)
    {
        var acc = accounts.Find(a => a.username == username);
        if (acc == null) return false;
        if (acc.passwordHash != Hash(password)) return false;

        SwitchToAccount(username);
        return true;
    }

    /// <summary>获取所有已注册的用户名。</summary>
    public List<string> GetAccounts()
    {
        var list = new List<string>();
        foreach (var a in accounts) list.Add(a.username);
        return list;
    }

    /// <summary>删除账号。需验证密码。</summary>
    public bool DeleteAccount(string username, string password)
    {
        var acc = accounts.Find(a => a.username == username);
        if (acc == null || acc.passwordHash != Hash(password)) return false;

        accounts.Remove(acc);
        SaveAccounts();

        // 删数据文件
        var dataPath = DataPathFor(username);
        if (File.Exists(dataPath)) File.Delete(dataPath);

        if (CurrentAccount == username)
        {
            CurrentAccount = null;
            PokemonRepository.ClearInstance();
        }
        return true;
    }

    /// <summary>获取当前账号的宠物数据路径（供 PokemonRepository 使用）。</summary>
    public string GetDataPath()
    {
        return string.IsNullOrEmpty(CurrentAccount)
            ? Path.Combine(Application.persistentDataPath, "captured_pets.json")
            : DataPathFor(CurrentAccount);
    }

    // ==================== 内部 ====================

    private void SwitchToAccount(string username)
    {
        // 先存当前账号数据
        if (!string.IsNullOrEmpty(CurrentAccount) && PokemonRepository.Instance != null)
            PokemonRepository.Instance.SaveToPath(DataPathFor(CurrentAccount));

        CurrentAccount = username;
        SaveLastLogin(username);

        if (PokemonRepository.Instance != null)
            PokemonRepository.Instance.LoadFromPath(DataPathFor(username));
    }

    private static string DataPathFor(string username) =>
        Path.Combine(Application.persistentDataPath, $"data_{username}.json");

    private static string Hash(string input)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        var sb = new StringBuilder();
        foreach (var b in bytes) sb.Append(b.ToString("x2"));
        return sb.ToString();
    }

    private void LoadAccounts()
    {
        try
        {
            if (File.Exists(AccountFile))
            {
                var json = File.ReadAllText(AccountFile);
                var wrapper = JsonUtility.FromJson<AccountListWrapper>(json);
                accounts = wrapper?.list ?? new List<AccountEntry>();

                lastLoginUser = wrapper?.lastLogin;
            }
        }
        catch (Exception e) { Debug.LogWarning($"[AccountManager] Load failed: {e.Message}"); }
    }

    private void SaveAccounts()
    {
        var wrapper = new AccountListWrapper { list = accounts, lastLogin = CurrentAccount };
        File.WriteAllText(AccountFile, JsonUtility.ToJson(wrapper, true));
    }

    private void SaveLastLogin(string username)
    {
        var wrapper = new AccountListWrapper { list = accounts, lastLogin = username };
        File.WriteAllText(AccountFile, JsonUtility.ToJson(wrapper, true));
    }
}
