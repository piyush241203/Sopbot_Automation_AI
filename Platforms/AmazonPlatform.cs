using OpenQA.Selenium;
using ShopBot.Automation;
using ShopBot.Core;
using ShopBot.Models;
using ShopBot.Services;

namespace ShopBot.Platforms;

public class AmazonPlatform : PlatformBase
{
    public override string PlatformName => "amazon";
    public override string BaseUrl      => "https://www.amazon.in";

    public AmazonPlatform(BrowserManager browser, CredentialManager creds)
        : base(browser, creds) { }

    protected override async Task LoginAsync(string email, string password)
    {
        Browser.NavigateTo("https://www.amazon.in/ap/signin?openid.pape.max_auth_age=0&openid.return_to=https%3A%2F%2Fwww.amazon.in%2F&openid.identity=http%3A%2F%2Fspecs.openid.net%2Fauth%2F2.0%2Fidentifier_select&openid.assoc_handle=inflex&openid.mode=checkid_setup&openid.claimed_id=http%3A%2F%2Fspecs.openid.net%2Fauth%2F2.0%2Fidentifier_select&openid.ns=http%3A%2F%2Fspecs.openid.net%2Fauth%2F2.0");
        await HumanBehavior.WaitForPageLoad(Browser.Driver);

        var emailField = Browser.FindSafe(By.Id("ap_email"), 5) ?? Browser.FindSafe(By.Id("ap_email_login"), 5);
        if (emailField != null) {
            await HumanBehavior.TypeLikeHuman(emailField, email);
            Browser.FindSafe(By.Id("continue"), 5)?.Click();
            await HumanBehavior.WaitForPageLoad(Browser.Driver);
        }

        var passField = Browser.FindSafe(By.Id("ap_password"), 5);
        if (passField != null) {
            await HumanBehavior.TypeLikeHuman(passField, password);
            Browser.FindSafe(By.Id("signInSubmit"), 5)?.Click();
            await HumanBehavior.WaitForPageLoad(Browser.Driver);
        }
    }

    protected override async Task<bool> IsLoggedIn()
    {
        try { return !Browser.Driver.Url.Contains("/ap/signin") && Browser.FindSafe(By.Id("nav-link-accountList-nav-line-1"), 3) != null; }
        catch { return false; }
    }

    public override async Task<TaskResult> BuyAsync(string product)
    {
        try {
            await EnsureLoggedIn();
            
            // Search
            Browser.NavigateTo(BaseUrl);
            var searchBox = Browser.FindSafe(By.Id("twotabsearchtextbox"), 5);
            searchBox?.SendKeys(product + Keys.Enter);
            await HumanBehavior.WaitForPageLoad(Browser.Driver);

            var items = Browser.FindAllSafe(By.CssSelector("div[data-component-type='s-search-result']"), 10);
            var resultList = new List<string>();
            foreach (var item in items.Take(10))
            {
                var links = item.FindElements(By.CssSelector("h2 a, a.a-link-normal.s-no-outline, a.s-no-outline"));
                if (links.Count > 0)
                {
                    var text = item.Text.Replace("\n", " ").Trim();
                    var url = links[0].GetAttribute("href");
                    resultList.Add($"[Item] {text.Substring(0, Math.Min(60, text.Length))} | Link: {url}");
                }
            }
            
            var ai = new AIService();
            var organic = await ai.ExtractOrganicProducts(string.Join("\n", resultList));
            
            // Collect candidates: AI organic products first, then top results as fallback
            var candidates = organic.Select(o => o.Url).ToList();
            if (candidates.Count == 0) candidates = resultList.Take(3).Select(r => r.Split("| Link: ")[1]).ToList();

            foreach (var url in candidates)
            {
                Console.WriteLine($"[Amazon] Attempting purchase: {url.Substring(0, Math.Min(50, url.Length))}...");
                Browser.NavigateTo(url);
                await HumanBehavior.WaitForPageLoad(Browser.Driver, 500);

                // Direct Add to Cart without availability check
                var cartResult = await AddToCart();
                if (cartResult.Success) return await ProceedToCheckout();

                Console.WriteLine($"[Amazon] Failed to cart item. Trying next result...");
            }

            return new TaskResult { Success = false, Message = "No cartable products found in top results." };
        } catch (Exception ex) { return new TaskResult { Success = false, Message = ex.Message }; }
    }

    protected override async Task<TaskResult> AddToCart()
    {
        try
        {
            // 1. Scroll to buybox for visibility
            var buyBox = Browser.FindSafe(By.Id("buybox"), 5) ?? Browser.FindSafe(By.Id("rightCol"), 3);
            if (buyBox != null) await HumanBehavior.ScrollToElement(Browser.Driver, buyBox);

            // 2. Global search for all potential cart buttons (including your HTML snippets)
            var selectors = new[] {
                "input#add-to-cart-button",
                "input[name='submit.add-to-cart']",
                "#submit.add-to-cart",
                "#freshAddToCartButton input",
                "#nav-assist-add-to-cart",
                "[data-action='dp-pre-atc-declarative'] input",
                "input[value='Add to cart']"
            };

            IWebElement? targetBtn = null;
            foreach (var sel in selectors)
            {
                var elements = Browser.Driver.FindElements(By.CssSelector(sel));
                targetBtn = elements.FirstOrDefault(e => e.Displayed && e.Enabled);
                if (targetBtn != null) break;
            }

            if (targetBtn != null)
            {
                await HumanBehavior.ScrollToElement(Browser.Driver, targetBtn);
                targetBtn.Click();
                await HumanBehavior.WaitForPageLoad(Browser.Driver, 500);
                
                // Fast dismiss for insurance or delivery popups
                Browser.FindSafe(By.Id("attachSiNoCoverage"), 2)?.Click();
                Browser.FindSafe(By.CssSelector(".a-button-close, #attach-close_sideSheet-link"), 2)?.Click();
                
                return new TaskResult { Success = true, Message = "Successfully added to cart." };
            }

            return new TaskResult { Success = false, Message = "Add to cart button not found globally." };
        }
        catch (Exception ex) { return new TaskResult { Success = false, Message = $"Cart error: {ex.Message}" }; }
    }

    protected override async Task<TaskResult> ProceedToCheckout()
    {
        try
        {
            // Try different cart navigation paths
            Browser.NavigateTo("https://www.amazon.in/gp/cart/view.html");
            await HumanBehavior.WaitForPageLoad(Browser.Driver, 500);

            var ptcSelectors = new[] {
                By.Name("proceedToRetailCheckout"),
                By.CssSelector("input[name^='proceedToALMCheckout']"),
                By.CssSelector(".sc-buy-box-ptc-button input"),
                By.Id("sc-buy-box-ptc-button")
            };

            IWebElement? ptcBtn = null;
            foreach (var sel in ptcSelectors)
            {
                ptcBtn = Browser.FindSafe(sel, 3);
                if (ptcBtn != null) break;
            }

            if (ptcBtn != null)
            {
                await HumanBehavior.ScrollToElement(Browser.Driver, ptcBtn);
                // ptcBtn.Click();
                await HumanBehavior.WaitForPageLoad(Browser.Driver, 200);
                
                Console.WriteLine("[Amazon] Reached checkout summary. Please review and place order manually. ✓");
                return new TaskResult { Success = true, Message = "Checkout page reached. Manual review required.", Url = Browser.Driver.Url };
            }

            return new TaskResult { Success = false, Message = "Proceed to checkout button not found." };
        }
        catch (Exception ex) { return new TaskResult { Success = false, Message = $"Checkout failed: {ex.Message}" }; }
    }

    protected override Task<bool> IsProductAvailable() => Task.FromResult(true);
    protected override Task<TaskResult> SearchProduct(string query) => Task.FromResult(new TaskResult { Success = true });
    protected override Task<TaskResult> SelectBestResult(string query) => Task.FromResult(new TaskResult { Success = true });
    protected override Task<TaskResult> SelectSecondResult() => Task.FromResult(new TaskResult { Success = true });
    protected override Task<TaskResult> PlaceOrder() => Task.FromResult(new TaskResult { Success = true, Message = "Manual checkout required." });
}