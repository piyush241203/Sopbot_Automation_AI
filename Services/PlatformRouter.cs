// PlatformRouter.cs placeholder
using ShopBot.Automation;
using ShopBot.Core;
using ShopBot.Platforms;

namespace ShopBot.Services;

/// <summary>
/// Resolves a platform name string → a concrete PlatformBase instance.
/// When no platform is specified, picks the most likely one for the product category.
/// </summary>
public class PlatformRouter
{
    private readonly BrowserManager   _browser;
    private readonly CredentialManager _creds;

    // Default priority order when the user doesn't specify a platform
    private static readonly string[] DefaultOrder =
        ["amazon", "flipkart"];

    public PlatformRouter(BrowserManager browser, CredentialManager creds)
    {
        _browser = browser;
        _creds   = creds;
    }

    public PlatformBase Resolve(string? platformName, string? product = null)
    {
        var name = (platformName ?? InferPlatform(product))
            .Trim().ToLowerInvariant();

        return name switch
        {
            "amazon"   or "amazon.in"   => new AmazonPlatform(_browser, _creds),
            "flipkart" or "flip"        => new FlipkartPlatform(_browser, _creds),
            _ => new AmazonPlatform(_browser, _creds) // Default to Amazon for anything else
        };
    }

    public string[] GetDefaultOrder() => DefaultOrder;

    /// <summary>
    /// For now, just defaults to Amazon as per user preference for simplicity.
    /// </summary>
    private static string InferPlatform(string? product)
    {
        return "amazon"; 
    }
}