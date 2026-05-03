// BrowserManager.cs placeholder
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using ShopBot.Config;
using Newtonsoft.Json;

namespace ShopBot.Core;

public class BrowserManager : IDisposable
{
    private IWebDriver? _driver;
    private bool _disposed;

    public IWebDriver Driver => _driver ?? throw new InvalidOperationException("Browser not started.");

    public void Start()
    {
        var options = new ChromeOptions();

        if (AppConfig.Headless)
            options.AddArgument("--headless=new");

        // Anti-detection flags
        options.AddArgument("--no-sandbox");
        options.AddArgument("--disable-blink-features=AutomationControlled");
        options.AddExcludedArgument("enable-automation");
        options.AddAdditionalOption("useAutomationExtension", false);
        options.AddArgument("--disable-infobars");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--start-maximized");
        options.AddArgument("--window-size=1366,768");
        options.AddArgument("--lang=en-IN");

        // Realistic user-agent
        options.AddArgument(
            "--user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
            "AppleWebKit/537.36 (KHTML, like Gecko) " +
            "Chrome/122.0.0.0 Safari/537.36");

        var service = ChromeDriverService.CreateDefaultService();
        service.SuppressInitialDiagnosticInformation = true;
        service.HideCommandPromptWindow = true;

        _driver = new ChromeDriver(service, options,
            TimeSpan.FromSeconds(AppConfig.PageTimeoutSec));

        _driver.Manage().Timeouts().ImplicitWait =
            TimeSpan.FromSeconds(AppConfig.ImplicitWaitSec);
        _driver.Manage().Timeouts().PageLoad =
            TimeSpan.FromSeconds(AppConfig.PageTimeoutSec);

        // Patch navigator.webdriver to false
        ((IJavaScriptExecutor)_driver).ExecuteScript(
            "Object.defineProperty(navigator,'webdriver',{get:()=>undefined})");

        Console.WriteLine("[Browser] Chrome started.");
    }

    public void NavigateTo(string url)
    {
        Driver.Navigate().GoToUrl(url);
    }

    // ── Cookie persistence ────────────────────────────────────────────────

    public string ExportCookies()
    {
        var cookies = Driver.Manage().Cookies.AllCookies
            .Select(c => new CookieDto
            {
                Name     = c.Name,
                Value    = c.Value,
                Domain   = c.Domain,
                Path     = c.Path,
                Expiry   = c.Expiry,
                IsSecure = c.Secure,
                IsHttpOnly = c.IsHttpOnly
            }).ToList();
        return JsonConvert.SerializeObject(cookies);
    }

    public void ImportCookies(string cookieJson, string baseUrl)
    {
        try
        {
            // Try to navigate, but don't crash if network is flaky
            try { Driver.Navigate().GoToUrl(baseUrl); }
            catch { Console.WriteLine("[Browser] Warning: Initial navigation failed, attempting cookie injection anyway..."); }

            Driver.Manage().Cookies.DeleteAllCookies();

            var cookies = JsonConvert.DeserializeObject<List<CookieDto>>(cookieJson);
            if (cookies == null) return;

            foreach (var dto in cookies)
            {
                try
                {
                    var cookie = new Cookie(dto.Name, dto.Value, dto.Domain, dto.Path, dto.Expiry);
                    Driver.Manage().Cookies.AddCookie(cookie);
                }
                catch { /* skip */ }
            }
            Console.WriteLine("[Browser] Session cookies imported.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Browser] Session restore skipped: {ex.Message}");
        }
    }

    // ── Safe element helpers ──────────────────────────────────────────────

    public IWebElement? FindSafe(By by, int timeoutSec = 10)
    {
        try
        {
            var wait = new OpenQA.Selenium.Support.UI.WebDriverWait(
                Driver, TimeSpan.FromSeconds(timeoutSec));
            return wait.Until(d =>
            {
                var el = d.FindElement(by);
                return (el.Displayed && el.Enabled) ? el : null;
            });
        }
        catch { return null; }
    }

    public List<IWebElement> FindAllSafe(By by, int timeoutSec = 10)
    {
        try 
        { 
            var wait = new OpenQA.Selenium.Support.UI.WebDriverWait(Driver, TimeSpan.FromSeconds(timeoutSec));
            return wait.Until(d => {
                var results = d.FindElements(by).ToList();
                return results.Count > 0 ? results : null;
            }) ?? new List<IWebElement>();
        }
        catch { return new List<IWebElement>(); }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _driver?.Quit(); }
        catch { /* ignore on exit */ }
        _driver = null;
    }

    private class CookieDto
    {
        public string Name      { get; set; } = "";
        public string Value     { get; set; } = "";
        public string? Domain   { get; set; }
        public string? Path     { get; set; }
        public DateTime? Expiry { get; set; }
        public bool IsSecure    { get; set; }
        public bool IsHttpOnly  { get; set; }
    }
}