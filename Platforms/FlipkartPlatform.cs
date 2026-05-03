using OpenQA.Selenium;
using ShopBot.Automation;
using ShopBot.Core;
using ShopBot.Models;
using ShopBot.Services;

namespace ShopBot.Platforms;

public class FlipkartPlatform : PlatformBase
{
    public override string PlatformName => "flipkart";
    public override string BaseUrl      => "https://www.flipkart.com";

    public FlipkartPlatform(BrowserManager browser, CredentialManager creds)
        : base(browser, creds) { }

    public override async Task<TaskResult> BuyAsync(string product)
    {
        try
        {
            await EnsureLoggedIn();

            // Search - Fast entry
            // Avoid redundant navigation if EnsureLoggedIn already put us on the home page
            if (!Browser.Driver.Url.StartsWith(BaseUrl, StringComparison.OrdinalIgnoreCase))
            {
                Browser.NavigateTo(BaseUrl);
            }

            // Dismiss login popup if it reappears - Fast check
            var close = Browser.FindSafe(By.XPath("//button[contains(@class,'_2doB4z') or @aria-label='Close']"), 1);
            close?.Click();

            var searchBox = Browser.FindSafe(By.Name("q"), 2);
            if (searchBox == null)
            {
                // Fallback for different home page versions
                searchBox = Browser.FindSafe(By.XPath("//input[@name='q']"), 1);
            }
            
            searchBox?.SendKeys(product + Keys.Enter);
            await HumanBehavior.WaitForPageLoad(Browser.Driver);

            // Scrape results
            // div[data-id] is the most reliable container for products on Flipkart
            var items = Browser.FindAllSafe(By.CssSelector("div[data-id]"), 10);
            var resultList = new List<string>();
            foreach (var item in items.Take(20))
            {
                try {
                    // Skip sponsored if possible
                    if (item.Text.Contains("Sponsored", StringComparison.OrdinalIgnoreCase)) continue;

                    var links = item.FindElements(By.CssSelector("a[href*='/p/']"));
                    if (links.Count > 0)
                    {
                        var text = item.Text.Replace("\n", " ").Trim();
                        var url = links[0].GetAttribute("href");
                        if (!string.IsNullOrEmpty(url))
                        {
                            // Clean up url (remove query params for shorter string)
                            if (url.Contains("?")) url = url.Split('?')[0];
                            resultList.Add($"[Item] {text.Substring(0, Math.Min(100, text.Length))} | Link: {url}");
                        }
                    }
                } catch { /* skip individual item errors */ }
            }

            if (resultList.Count == 0)
            {
                Console.WriteLine("[Flipkart] No products found with primary selector. Trying fallback...");
                items = Browser.FindAllSafe(By.CssSelector("div._1AtVbE, div._13oc-S, div._4ddWXP"), 5);
                foreach (var item in items.Take(10))
                {
                    var links = item.FindElements(By.CssSelector("a[href*='/p/']"));
                    if (links.Count > 0)
                    {
                        var url = links[0].GetAttribute("href");
                        if (!string.IsNullOrEmpty(url)) resultList.Add($"[Fallback] {item.Text.Substring(0, Math.Min(50, item.Text.Length))} | Link: {url}");
                    }
                }
            }

            var ai = new AIService();
            var organic = await ai.ExtractOrganicProducts("Flipkart", string.Join("\n", resultList));

            var candidates = organic.Select(o => o.Url).ToList();
            if (candidates.Count == 0) candidates = resultList.Take(3).Select(r => r.Contains("| Link: ") ? r.Split("| Link: ")[1] : "").Where(s => !string.IsNullOrEmpty(s)).ToList();

            foreach (var url in candidates)
            {
                Console.WriteLine($"[Flipkart] Attempting purchase: {url.Substring(0, Math.Min(60, url.Length))}...");
                Browser.NavigateTo(url);
                await HumanBehavior.WaitForPageLoad(Browser.Driver);

                var cartResult = await AddToCart();
                if (cartResult.Success) return await ProceedToCheckout();

                Console.WriteLine("[Flipkart] Failed to cart item. Trying next result...");
            }

            return new TaskResult { Success = false, Message = "No cartable products found in top results." };
        }
        catch (Exception ex) { return new TaskResult { Success = false, Message = ex.Message }; }
    }

    // ── Login ─────────────────────────────────────────────────────────────

    protected override async Task LoginAsync(string phoneNumber, string password)
    {
        Console.WriteLine("[Flipkart] Navigating to login page...");
        Browser.NavigateTo("https://www.flipkart.com/account/login");
        await HumanBehavior.WaitForPageLoad(Browser.Driver);

        // Target the phone number field. Flipkart often uses an input with class _2IX_2- or similar, 
        // but it usually has a type of text or tel.
        var phoneField = Browser.FindSafe(By.XPath("//input[contains(@class,'_2IX_2-') and (@type='text' or @type='tel')]"), 10)
                      ?? Browser.FindSafe(By.XPath("//span[contains(text(), 'Enter Email/Mobile number')]/../../input"), 5)
                      ?? Browser.FindSafe(By.CssSelector("input._2IX_2-._249u-e._3mctPa"), 5);

        if (phoneField == null)
        {
            Console.WriteLine("[Flipkart] Error: Phone number input field not found. Trying fallback...");
            phoneField = Browser.FindSafe(By.XPath("//input[@type='text']"), 5);
        }

        if (phoneField != null)
        {
            await HumanBehavior.TypeLikeHuman(phoneField, phoneNumber);
            await HumanBehavior.RandomShortPause();

            var continueBtn = Browser.FindSafe(By.XPath("//button[@type='submit' or contains(., 'CONTINUE') or contains(., 'Continue')]"), 5);
            if (continueBtn != null)
            {
                await HumanBehavior.ClickLikeHuman(Browser.Driver, continueBtn);
                Console.WriteLine("[Flipkart] Phone number submitted. Waiting for OTP...");
            }
        }
        else
        {
            throw new Exception("Could not find phone number input field on Flipkart.");
        }

        // Wait for user to enter OTP manually
        Console.WriteLine("\n[ACTION REQUIRED] Please enter the OTP in the browser window and click 'Login'.");
        Console.WriteLine("The bot will wait for you to complete the login...");

        // Wait loop until either logged in or timeout
        int timeoutSec = 120; // 2 minutes for OTP
        while (timeoutSec > 0)
        {
            if (await IsLoggedIn())
            {
                Console.WriteLine("[Flipkart] Login detected! Proceeding...");
                return;
            }
            await Task.Delay(2000);
            timeoutSec -= 2;
        }

        throw new Exception("Login timed out or failed.");
    }

    protected override async Task<bool> IsLoggedIn()
    {
        try
        {
            var url = Browser.Driver.Url;
            if (url.Contains("/account/login")) return false;
            
            // Fast combined check for "My Account", "Logout", or profile icon
            var accountMenu = Browser.FindSafe(By.XPath("//div[contains(text(), 'My Account') or contains(text(), 'Sign Out') or @title='My Account'] | //div[contains(@class, '1ps9Cc')] | //a[contains(@class, '1TOYsz')]"), 1);
            
            if (accountMenu != null) return true;

            // Conversely, check if Login button is MISSING - also fast
            var loginBtn = Browser.FindSafe(By.XPath("//a[contains(@href, '/account/login') and contains(., 'Login')]"), 1);
            return loginBtn == null;
        }
        catch { return false; }
    }

    // ── Search ────────────────────────────────────────────────────────────

    protected override async Task<TaskResult> SearchProduct(string query)
    {
        try
        {
            if (!Browser.Driver.Url.StartsWith(BaseUrl, StringComparison.OrdinalIgnoreCase))
            {
                Browser.NavigateTo(BaseUrl);
            }

            // Dismiss login popup - Fast
            var close = Browser.FindSafe(By.XPath("//button[contains(@class,'_2doB4z') or @aria-label='close']"), 1);
            if (close != null) await HumanBehavior.ClickLikeHuman(Browser.Driver, close);

            var searchBox = WaitForElement(By.Name("q"), 3);
            await HumanBehavior.ClearAndType(searchBox, query);
            searchBox.SendKeys(Keys.Return);
            await HumanBehavior.WaitForPageLoad(Browser.Driver);

            return new TaskResult { Success = true, Message = "Search complete." };
        }
        catch (Exception ex)
        {
            return new TaskResult { Success = false, Message = $"Search failed: {ex.Message}" };
        }
    }

    // ── Select results ────────────────────────────────────────────────────

    protected override async Task<TaskResult> SelectBestResult(string query) => await SelectResult(0);
    protected override async Task<TaskResult> SelectSecondResult() => await SelectResult(1);

    private async Task<TaskResult> SelectResult(int index)
    {
        try
        {
            await HumanBehavior.ScrollDownSlowly(Browser.Driver, 300);

            var results = Browser.FindAllSafe(
                By.CssSelector("div[data-id] a.s1fGnm, div._4rR01T a, a._1fQZEK, a.s1fGnm"));

            if (results.Count <= index)
                return new TaskResult { Success = false, Message = "Not enough search results." };

            var target = results[index];
            await HumanBehavior.ScrollToElement(Browser.Driver, target);
            await HumanBehavior.ClickLikeHuman(Browser.Driver, target);

            // Flipkart opens in new tab
            if (Browser.Driver.WindowHandles.Count > 1)
            {
                Browser.Driver.SwitchTo().Window(Browser.Driver.WindowHandles.Last());
            }
            await HumanBehavior.WaitForPageLoad(Browser.Driver, 100);

            return new TaskResult { Success = true, Message = "Product page opened.", Url = CurrentUrl };
        }
        catch (Exception ex)
        {
            return new TaskResult { Success = false, Message = $"Could not select result: {ex.Message}" };
        }
    }

    // ── Availability ──────────────────────────────────────────────────────

    protected override async Task<bool> IsProductAvailable()
    {
        bool outOfStock = ElementExists(
            By.XPath("//*[contains(text(),'Sold Out') or contains(text(),'Out of Stock')]"), 1);
        return !outOfStock;
    }

    // ── Add to cart ───────────────────────────────────────────────────────

    protected override async Task<TaskResult> AddToCart()
    {
        try
        {
            // Faster check for availability
            if (!await IsProductAvailable())
                return new TaskResult { Success = false, Message = "Product is out of stock." };

            // Combined selectors for Flipkart's "Add to Cart", "Buy Now", or "Buy with EMI"
            var addBtn = Browser.FindSafe(By.XPath("//button[contains(.,'Add to cart') or contains(.,'ADD TO CART') or contains(.,'Buy Now') or contains(.,'BUY NOW') or contains(.,'Buy with EMI')] | //div[text()='Add to cart' or text()='ADD TO CART'] | //button[contains(@class, '_2KpZ6l') and contains(@class, '_2U9u47')]"), 3);

            if (addBtn == null)
            {
                // Last ditch: look for any button that looks like a cart button
                var allButtons = Browser.Driver.FindElements(By.TagName("button"));
                addBtn = allButtons.FirstOrDefault(b => b.Text.Contains("CART", StringComparison.OrdinalIgnoreCase) || b.Text.Contains("BUY", StringComparison.OrdinalIgnoreCase));
            }

            if (addBtn == null)
                return new TaskResult { Success = false, Message = "Add to Cart button not found." };

            await HumanBehavior.ScrollToElement(Browser.Driver, addBtn);
            await HumanBehavior.ClickLikeHuman(Browser.Driver, addBtn);
            
            // Wait for cart to update or redirect - Fast check
            await HumanBehavior.WaitForPageLoad(Browser.Driver);
            
            // Success check
            if (Browser.Driver.Url.Contains("/checkout/init") || Browser.Driver.Url.Contains("/viewcart") || Browser.Driver.Url.Contains("/checkout/login"))
            {
                Console.WriteLine("[Flipkart] Item added to cart and reached checkout/cart ✓");
                return new TaskResult { Success = true, Message = "Added to cart." };
            }

            return new TaskResult { Success = true, Message = "Add to cart triggered." };
        }
        catch (Exception ex)
        {
            return new TaskResult { Success = false, Message = $"Add to cart failed: {ex.Message}" };
        }
    }

    // ── Checkout ──────────────────────────────────────────────────────────

    protected override async Task<TaskResult> ProceedToCheckout()
    {
        try
        {
            Browser.NavigateTo("https://www.flipkart.com/viewcart");
            await HumanBehavior.WaitForPageLoad(Browser.Driver);
            // Removed SimulateReading

            var checkoutBtn = Browser.FindSafe(
                By.XPath("//button[contains(.,'Place Order') or contains(.,'PLACE ORDER')]"), 3);

            if (checkoutBtn != null)
            {
                await HumanBehavior.ScrollToElement(Browser.Driver, checkoutBtn);
                Console.WriteLine("[Flipkart] Reached cart. Proceeding to order summary...");
                await HumanBehavior.ClickLikeHuman(Browser.Driver, checkoutBtn);
                await HumanBehavior.WaitForPageLoad(Browser.Driver);
            }

            Console.WriteLine("[Flipkart] Reached checkout summary. Please review and place order manually. ✓");
            return new TaskResult { Success = true, Message = "Checkout page reached. Manual review required.", Url = CurrentUrl };
        }
        catch (Exception ex)
        {
            return new TaskResult { Success = false, Message = $"Checkout failed: {ex.Message}" };
        }
    }

    // ── Place order ───────────────────────────────────────────────────────

    protected override async Task<TaskResult> PlaceOrder()
    {
        try
        {
            await HumanBehavior.ScrollDownSlowly(Browser.Driver, 400);
            await HumanBehavior.RandomMediumPause();

            var continueBtn = Browser.FindSafe(
                By.XPath("//button[contains(text(),'Continue') or contains(text(),'CONTINUE')]"), 8);
            if (continueBtn != null)
            {
                await HumanBehavior.ClickLikeHuman(Browser.Driver, continueBtn);
                await HumanBehavior.WaitForPageLoad(Browser.Driver, 1000);
            }

            var placeBtn = Browser.FindSafe(
                By.XPath("//button[contains(text(),'Place Order') or contains(text(),'PLACE ORDER')]"), 10);

            if (placeBtn == null)
                return new TaskResult { Success = false, Message = "Place Order button not found." };

            await HumanBehavior.ScrollToElement(Browser.Driver, placeBtn);
            await HumanBehavior.ClickLikeHuman(Browser.Driver, placeBtn);
            await HumanBehavior.WaitForPageLoad(Browser.Driver, 2000);

            Console.WriteLine("[Flipkart] Order placed! ✓");
            return new TaskResult { Success = true, Message = "Order placed successfully!", Url = CurrentUrl };
        }
        catch (Exception ex)
        {
            return new TaskResult { Success = false, Message = $"Place order failed: {ex.Message}" };
        }
    }
}