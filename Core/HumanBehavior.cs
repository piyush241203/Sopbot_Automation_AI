// HumanBehavior.cs placeholder
using OpenQA.Selenium;
using OpenQA.Selenium.Interactions;
using ShopBot.Config;

namespace ShopBot.Core;

/// <summary>
/// Simulates realistic human interaction: typing delays, mouse jitter,
/// random pauses, and scrolling so the browser looks like a real user.
/// </summary>
public static class HumanBehavior
{
    private static readonly Random _rng = new();

    // ── Typing ───────────────────────────────────────────────────────────────

    public static async Task TypeLikeHuman(IWebElement element, string text)
    {
        element.Click();
        await RandomShortPause();

        foreach (char ch in text)
        {
            element.SendKeys(ch.ToString());
            int delay = _rng.Next(AppConfig.MinTypingDelay, AppConfig.MaxTypingDelay);

            // Occasional longer hesitation (fat-finger moment)
            if (_rng.Next(100) < 8)
                delay += _rng.Next(300, 700);

            await Task.Delay(delay);
        }
    }

    public static async Task ClearAndType(IWebElement element, string text)
    {
        element.Click();
        await RandomShortPause();
        element.SendKeys(Keys.Control + "a");
        await Task.Delay(150);
        element.SendKeys(Keys.Delete);
        await RandomShortPause();
        await TypeLikeHuman(element, text);
    }

    // ── Mouse ────────────────────────────────────────────────────────────────

    public static async Task MoveToElementHuman(IWebDriver driver, IWebElement element)
    {
        try
        {
            var actions = new Actions(driver);

            // A few waypoint moves before landing on the target
            for (int i = 0; i < _rng.Next(2, 5); i++)
            {
                int xOff = _rng.Next(-120, 120);
                int yOff = _rng.Next(-80,  80);
                actions.MoveByOffset(xOff, yOff);
                await Task.Delay(_rng.Next(40, 120));
            }

            actions.MoveToElement(element,
                _rng.Next(-5, 5),   // slight offset so it's not pixel-perfect
                _rng.Next(-3, 3));

            actions.Perform();
            await Task.Delay(_rng.Next(150, 400));
        }
        catch
        {
            // Non-fatal — just skip the jitter
        }
    }

    public static async Task ClickLikeHuman(IWebDriver driver, IWebElement element)
    {
        await MoveToElementHuman(driver, element);
        await Task.Delay(_rng.Next(80, 200));
        element.Click();
        await RandomShortPause();
    }

    // ── Scrolling ────────────────────────────────────────────────────────────

    public static async Task ScrollDownSlowly(IWebDriver driver, int pixelsTotal = 500)
    {
        var js = (IJavaScriptExecutor)driver;
        int steps    = _rng.Next(3, 7); // Reduced steps
        int perStep  = pixelsTotal / steps;

        for (int i = 0; i < steps; i++)
        {
            int px = perStep + _rng.Next(-20, 20);
            js.ExecuteScript($"window.scrollBy(0, {px});");
            await Task.Delay(_rng.Next(80, 200)); // Reduced delay
        }
    }

    public static async Task ScrollToElement(IWebDriver driver, IWebElement element)
    {
        var js = (IJavaScriptExecutor)driver;
        js.ExecuteScript("arguments[0].scrollIntoView({behavior:'smooth', block:'center'});", element);
        await Task.Delay(_rng.Next(500, 900));
    }

    // ── Pauses ───────────────────────────────────────────────────────────────

    public static async Task RandomShortPause()
        => await Task.Delay(_rng.Next(300, 800));

    public static async Task RandomMediumPause()
        => await Task.Delay(_rng.Next(AppConfig.MinActionDelay, AppConfig.MaxActionDelay));

    public static async Task RandomLongPause()
        => await Task.Delay(_rng.Next(3000, 6000));

    public static async Task WaitForPageLoad(IWebDriver driver, int extraMs = 0)
    {
        // Shorter base delay
        if (extraMs > 0) await Task.Delay(extraMs);

        // Poll until document.readyState == 'complete'
        var js = (IJavaScriptExecutor)driver;
        int attempts = 0;
        while (attempts++ < 40)
        {
            try {
                var state = js.ExecuteScript("return document.readyState")?.ToString();
                if (state == "complete") break;
            } catch { /* driver might be busy */ }
            await Task.Delay(250); // Faster polling
        }
        
        // Minor human jitter
        await Task.Delay(_rng.Next(100, 300));
    }

    // ── Misc ─────────────────────────────────────────────────────────────────

    /// <summary>Random viewport-width hover to mimic reading the page.</summary>
    public static async Task SimulateReading(IWebDriver driver)
    {
        await ScrollDownSlowly(driver, _rng.Next(300, 800));
        await Task.Delay(_rng.Next(1200, 3000));
        // Scroll back up a bit (like a human re-reading)
        if (_rng.Next(2) == 0)
            await ScrollDownSlowly(driver, -_rng.Next(100, 250));
    }
}