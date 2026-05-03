// AppConfig.cs placeholder
namespace ShopBot.Config;

public static class AppConfig
{
    public static readonly string DataDir         = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
    public static readonly string CredentialFile  = Path.Combine(DataDir, "credentials.json");
    public static readonly string CookieDir       = Path.Combine(DataDir, "cookies");

    // Groq
    public static string GroqApiKey { get; set; } = Environment.GetEnvironmentVariable("GROQ_API_KEY") ?? "";
    public static string GroqModel  { get; set; } = "llama3-70b-8192";

    // Human-behavior delays (milliseconds)
    public static int MinTypingDelay   { get; set; } = 80;
    public static int MaxTypingDelay   { get; set; } = 220;
    public static int MinActionDelay   { get; set; } = 800;
    public static int MaxActionDelay   { get; set; } = 2200;
    public static int PageLoadWait     { get; set; } = 1000;

    // Selenium
    public static int ImplicitWaitSec  { get; set; } = 10;
    public static int PageTimeoutSec   { get; set; } = 30;
    public static bool Headless        { get; set; } = false;

    // Cookie freshness (hours)
    public static int CookieMaxAgeHours { get; set; } = 12;

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(CookieDir);
    }
}