// TaskExecutor.cs placeholder
using ShopBot.Core;
using ShopBot.Models;
using ShopBot.Services;

namespace ShopBot.Services;

/// <summary>
/// Takes a ParsedCommand and executes the appropriate automation flow.
/// </summary>
public class TaskExecutor
{
    private readonly BrowserManager   _browser;
    private readonly CredentialManager _creds;
    private readonly PlatformRouter   _router;

    public TaskExecutor(BrowserManager browser, CredentialManager creds)
    {
        _browser = browser;
        _creds   = creds;
        _router  = new PlatformRouter(browser, creds);
    }

    public async Task<TaskResult> ExecuteAsync(ParsedCommand cmd)
    {
        return cmd.Type switch
        {
            CommandType.Buy         => await ExecuteBuy(cmd),
            CommandType.Search      => await ExecuteSearch(cmd),
            CommandType.OpenWebsite => await ExecuteOpenWebsite(cmd),
            CommandType.Quit        => new TaskResult { Success = true, Message = "Goodbye!" },
            _                       => new TaskResult { Success = false, Message = $"I don't know how to handle: '{cmd.RawInput}'" }
        };
    }

    // ── Buy ───────────────────────────────────────────────────────────────

    private async Task<TaskResult> ExecuteBuy(ParsedCommand cmd)
    {
        if (string.IsNullOrWhiteSpace(cmd.Product))
            return new TaskResult { Success = false, Message = "Please specify a product to buy." };

        if (cmd.Platform != null)
        {
            // Specific platform requested
            try
            {
                var platform = _router.Resolve(cmd.Platform, cmd.Product);
                return await platform.BuyAsync(cmd.Product);
            }
            catch (NotSupportedException ex)
            {
                return new TaskResult { Success = false, Message = ex.Message };
            }
        }
        else
        {
            // Auto-select: try platforms in default order
            Console.WriteLine($"[Executor] No platform specified. Will try: {string.Join(", ", _router.GetDefaultOrder())}");
            foreach (var pName in _router.GetDefaultOrder())
            {
                try
                {
                    Console.WriteLine($"\n[Executor] Trying {pName}...");
                    var platform = _router.Resolve(pName, cmd.Product);
                    var result   = await platform.BuyAsync(cmd.Product);
                    if (result.Success)
                        return result;

                    Console.WriteLine($"[Executor] {pName} failed ({result.Message}). Trying next platform...");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Executor] {pName} error: {ex.Message}. Trying next...");
                }
            }
            return new TaskResult { Success = false, Message = "Could not complete purchase on any available platform." };
        }
    }

    // ── Search ────────────────────────────────────────────────────────────

    private async Task<TaskResult> ExecuteSearch(ParsedCommand cmd)
    {
        if (string.IsNullOrWhiteSpace(cmd.Product))
            return new TaskResult { Success = false, Message = "Please specify what to search for." };

        var platformName = cmd.Platform ?? "amazon";
        try
        {
            var platform = _router.Resolve(platformName, cmd.Product);

            // Just navigate and search — no buy
            _browser.NavigateTo(platform.BaseUrl);
            await HumanBehavior.WaitForPageLoad(_browser.Driver);

            Console.WriteLine($"[Executor] Searching '{cmd.Product}' on {platformName}...");
            var searchResult = await InvokeSearch(platform, cmd.Product);
            return searchResult;
        }
        catch (Exception ex)
        {
            return new TaskResult { Success = false, Message = ex.Message };
        }
    }

    private static async Task<TaskResult> InvokeSearch(Automation.PlatformBase platform, string query)
    {
        // Use reflection to call the protected SearchProduct method (it's internal to the hierarchy)
        // Instead we call BuyAsync up to search and bail after — simpler: just reuse BuyAsync structure
        // Actually cleanest: just open the URL with search query directly
        var url = platform.PlatformName switch
        {
            "amazon"   => $"https://www.amazon.in/s?k={Uri.EscapeDataString(query)}",
            "flipkart" => $"https://www.flipkart.com/search?q={Uri.EscapeDataString(query)}",
            "meesho"   => $"https://www.meesho.com/search?q={Uri.EscapeDataString(query)}",
            "blinkit"  => $"https://blinkit.com/s/?q={Uri.EscapeDataString(query)}",
            _          => $"https://www.amazon.in/s?k={Uri.EscapeDataString(query)}"
        };

        platform.Browser.NavigateTo(url);   // browser is accessible via property
        await HumanBehavior.WaitForPageLoad(platform.Browser.Driver);

        return new TaskResult { Success = true, Message = $"Search results loaded for '{query}'.", Url = url };
    }

    // ── Open website ──────────────────────────────────────────────────────

    private async Task<TaskResult> ExecuteOpenWebsite(ParsedCommand cmd)
    {
        string url = cmd.Extra.TryGetValue("url", out var u) ? u : "";
        if (string.IsNullOrWhiteSpace(url))
            return new TaskResult { Success = false, Message = "No URL specified." };

        if (!url.StartsWith("http"))
            url = "https://" + url;

        Console.WriteLine($"[Executor] Opening {url}...");
        _browser.NavigateTo(url);
        await HumanBehavior.WaitForPageLoad(_browser.Driver);

        return new TaskResult { Success = true, Message = $"Opened {url}", Url = url };
    }
}