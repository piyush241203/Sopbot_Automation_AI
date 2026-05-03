// CredentialManager.cs placeholder
using Newtonsoft.Json;
using ShopBot.Config;
using ShopBot.Models;

namespace ShopBot.Core;

public class CredentialManager
{
    private CredentialStore _store;

    public CredentialManager()
    {
        _store = Load();
    }

    // ── public API ──────────────────────────────────────────────────────────

    public UserCredential GetOrPrompt(string platform)
    {
        var cred = _store.Credentials
            .FirstOrDefault(c => c.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase));

        if (cred != null)
        {
            Console.WriteLine($"[CredentialManager] Using saved credentials for {platform}.");
            return cred;
        }

        Console.WriteLine($"\n[ShopBot] No credentials found for {platform}.");
        string label = platform.Equals("flipkart", StringComparison.OrdinalIgnoreCase) ? "Phone Number" : "Email/Username";
        Console.Write($"  Enter your {platform} {label}: ");
        string email = Console.ReadLine()?.Trim() ?? "";

        Console.Write($"  Enter your {platform} password: ");
        string password = ReadPasswordMasked();

        cred = new UserCredential { Platform = platform, Email = email, Password = password };
        _store.Credentials.Add(cred);
        Save();

        Console.WriteLine($"[CredentialManager] Credentials saved for {platform}.");
        return cred;
    }

    public void SaveCookies(string platform, string cookieJson)
    {
        var cred = _store.Credentials
            .FirstOrDefault(c => c.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase));

        if (cred == null) return;

        cred.SessionCookies = cookieJson;
        cred.CookieExpiry   = DateTime.UtcNow.AddHours(AppConfig.CookieMaxAgeHours);

        var cookieFile = Path.Combine(AppConfig.CookieDir, $"{platform.ToLower()}_cookies.json");
        File.WriteAllText(cookieFile, cookieJson);

        Save();
        Console.WriteLine($"[CredentialManager] Session cookies saved for {platform}.");
    }

    public string? LoadCookies(string platform)
    {
        var cred = _store.Credentials
            .FirstOrDefault(c => c.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase));

        if (cred?.SessionCookies == null) return null;
        if (cred.CookieExpiry == null || DateTime.UtcNow > cred.CookieExpiry)
        {
            Console.WriteLine($"[CredentialManager] Cookies for {platform} expired — will re-login.");
            cred.SessionCookies = null;
            cred.CookieExpiry   = null;
            Save();
            return null;
        }

        return cred.SessionCookies;
    }

    // ── private helpers ─────────────────────────────────────────────────────

    private static string ReadPasswordMasked()
    {
        var sb = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace && sb.Length > 0)
            {
                sb.Remove(sb.Length - 1, 1);
                Console.Write("\b \b");
            }
            else if (key.Key != ConsoleKey.Backspace)
            {
                sb.Append(key.KeyChar);
                Console.Write('*');
            }
        }
        Console.WriteLine();
        return sb.ToString();
    }

    private CredentialStore Load()
    {
        AppConfig.EnsureDirectories();
        if (!File.Exists(AppConfig.CredentialFile))
            return new CredentialStore();

        try
        {
            var json = File.ReadAllText(AppConfig.CredentialFile);
            return JsonConvert.DeserializeObject<CredentialStore>(json) ?? new CredentialStore();
        }
        catch
        {
            Console.WriteLine("[CredentialManager] Warning: could not read credentials file. Starting fresh.");
            return new CredentialStore();
        }
    }

    private void Save()
    {
        var json = JsonConvert.SerializeObject(_store, Formatting.Indented);
        File.WriteAllText(AppConfig.CredentialFile, json);
    }
}