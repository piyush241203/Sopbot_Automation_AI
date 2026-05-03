// PlatformBase.cs placeholder
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using ShopBot.Core;
using ShopBot.Models;

namespace ShopBot.Automation;

/// <summary>
/// Abstract base every platform handler inherits from.
/// Provides shared helpers; each platform overrides Login, Search, AddToCart.
/// </summary>
public abstract class PlatformBase
{
    public    readonly BrowserManager   Browser;
    protected readonly CredentialManager Creds;
    protected readonly Random           Rng = new();

    public abstract string PlatformName { get; }
    public abstract string BaseUrl      { get; }

    protected PlatformBase(BrowserManager browser, CredentialManager creds)
    {
        Browser = browser;
        Creds   = creds;
    }

    // ── Main workflow ────────────────────────────────────────────────────

    public virtual async Task<TaskResult> BuyAsync(string product)
    {
        try
        {
            Console.WriteLine($"\n[{PlatformName}] Starting buy flow for: {product}");

            await EnsureLoggedIn();

            Console.WriteLine($"[{PlatformName}] Searching for \"{product}\"...");
            var searchResult = await SearchProduct(product);
            if (!searchResult.Success)
                return searchResult;

            Console.WriteLine($"[{PlatformName}] Selecting best result...");
            var selectResult = await SelectBestResult(product);
            if (!selectResult.Success)
                return selectResult;

            Console.WriteLine($"[{PlatformName}] Checking availability...");
            bool available = await IsProductAvailable();
            if (!available)
            {
                Console.WriteLine($"[{PlatformName}] Top result out of stock. Trying next result...");
                Browser.Driver.Navigate().Back();
                await HumanBehavior.WaitForPageLoad(Browser.Driver);
                selectResult = await SelectSecondResult();
                if (!selectResult.Success)
                    return new TaskResult { Success = false, Message = "Product is out of stock on all top results." };
            }

            Console.WriteLine($"[{PlatformName}] Adding to cart...");
            var cartResult = await AddToCart();
            if (!cartResult.Success)
                return cartResult;

            Console.WriteLine($"[{PlatformName}] Proceeding to checkout...");
            var checkoutResult = await ProceedToCheckout();
            if (!checkoutResult.Success)
                return checkoutResult;

            // Pause for user review
            Console.WriteLine($"\n✅ [{PlatformName}] Order page reached!");
            Console.WriteLine("   Review your order details above.");
            Console.Write("   Type [confirm / yes / proceed] to place order, or [cancel] to abort: ");
            string confirm = Console.ReadLine()?.Trim().ToLower() ?? "";

            if (confirm is "confirm" or "yes" or "proceed" or "y")
            {
                var placeResult = await PlaceOrder();
                return placeResult;
            }
            else
            {
                Console.WriteLine($"[{PlatformName}] Order cancelled by user.");
                return new TaskResult { Success = true, Message = "Order cancelled at user request." };
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{PlatformName}] Error: {ex.Message}");
            return new TaskResult { Success = false, Message = ex.Message };
        }
    }

    // ── Methods subclasses implement ─────────────────────────────────────

    protected abstract Task LoginAsync(string email, string password);
    protected abstract Task<TaskResult> SearchProduct(string query);
    protected abstract Task<TaskResult> SelectBestResult(string query);
    protected abstract Task<TaskResult> SelectSecondResult();
    protected abstract Task<bool>       IsProductAvailable();
    protected abstract Task<TaskResult> AddToCart();
    protected abstract Task<TaskResult> ProceedToCheckout();
    protected abstract Task<TaskResult> PlaceOrder();

    // ── Shared: login with cookie caching ────────────────────────────────

    protected async Task EnsureLoggedIn()
    {
        var savedCookies = Creds.LoadCookies(PlatformName);
        if (savedCookies != null)
        {
            Console.WriteLine($"[{PlatformName}] Restoring saved session...");
            Browser.ImportCookies(savedCookies, BaseUrl);
            Browser.NavigateTo(BaseUrl);
            await HumanBehavior.WaitForPageLoad(Browser.Driver);

            if (await IsLoggedIn())
            {
                Console.WriteLine($"[{PlatformName}] Session restored ✓");
                return;
            }
            Console.WriteLine($"[{PlatformName}] Session expired. Logging in again...");
        }

        var cred = Creds.GetOrPrompt(PlatformName);
        Browser.NavigateTo(BaseUrl);
        await HumanBehavior.WaitForPageLoad(Browser.Driver);

        await LoginAsync(cred.Email, cred.Password);
        await HumanBehavior.WaitForPageLoad(Browser.Driver, 1000);

        // Save fresh cookies
        var newCookies = Browser.ExportCookies();
        Creds.SaveCookies(PlatformName, newCookies);
    }

    protected virtual async Task<bool> IsLoggedIn()
    {
        await Task.Delay(500);
        return false; // override per platform
    }

    // ── Shared helpers ────────────────────────────────────────────────────

    protected void WaitAndClick(By by, int timeoutSec = 15)
    {
        var el = Browser.FindSafe(by, timeoutSec)
            ?? throw new Exception($"Element not found: {by}");
        el.Click();
    }

    protected IWebElement WaitForElement(By by, int timeoutSec = 15)
    {
        return Browser.FindSafe(by, timeoutSec)
            ?? throw new Exception($"Element not found: {by}");
    }

    protected bool ElementExists(By by, int timeoutSec = 5)
        => Browser.FindSafe(by, timeoutSec) != null;

    protected string CurrentUrl => Browser.Driver.Url;
}