// CommandParser.cs placeholder
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ShopBot.Config;
using ShopBot.Models;
using GroqSharp;
using GroqSharp.Models;

namespace ShopBot.Services;

/// <summary>
/// Uses the Groq API (LLaMA-3 70B) to parse free-text user commands
/// into a structured ParsedCommand. Falls back to a simple regex parser
/// if no API key is configured.
/// </summary>
public class CommandParser
{
    private readonly HttpClient _http = new();

    private const string SystemPrompt = """
        You are a command parser for an e-commerce automation bot.
        Extract intent from the user's message and return ONLY valid JSON — no markdown, no explanation.

        Schema:
        {
          "type":     "buy" | "search" | "open_website" | "quit" | "unknown",
          "product":  "<product name or empty string>",
          "platform": "<amazon|flipkart|null>",
          "extra":    { "<key>": "<value>" }
        }

        Rules:
        - If platform is not mentioned, set it to null.
        - Handle misspellings: "flipcart", "flip", "cart" -> "flipkart"; "amzon", "amz" -> "amazon".
        - If an unsupported platform like "blinkit", "meesho", "myntra" is entered, set platform to null (bot will auto-select best from amazon/flipkart).
        - Normalise platform names: "flipkart" or "amazon" ONLY.
        - If command is "quit","exit","bye","stop" set type to "quit".
        - product should be clean search-ready text e.g. "iPhone 15" not "an iphone fifteen".
        """;

    public async Task<ParsedCommand> ParseAsync(string input)
    {
        // ── Try Groq first ───────────────────────────────────────────────
        if (!string.IsNullOrWhiteSpace(AppConfig.GroqApiKey))
        {
            try { return await ParseViaGroq(input); }
            catch (Exception ex)
            {
                Console.WriteLine($"[Parser] Groq error ({ex.Message}), falling back to local parser.");
            }
        }

        // ── Local regex fallback ─────────────────────────────────────────
        return ParseLocally(input);
    }

    // ── Groq API ──────────────────────────────────────────────────────────

    private async Task<ParsedCommand> ParseViaGroq(string input)
    {
        var client = new GroqClient(AppConfig.GroqApiKey, "llama3-8b-8192"); // Use 8b for better availability
        
        try
        {
            string combinedPrompt = $"{SystemPrompt}\n\nUser Input: {input}";
            var response = await client.CreateChatCompletionAsync(
                new GroqSharp.Models.Message { Role = GroqSharp.Models.MessageRole.User, Content = combinedPrompt }
            );
            
            return DeserializeCommand(response, input);
        }
        catch (Exception ex)
        {
            throw new Exception($"Groq API Error: {ex.Message}");
        }
    }

    // ── Local keyword parser ──────────────────────────────────────────────

    private static ParsedCommand ParseLocally(string input)
    {
        input = input.Trim();
        var lower = input.ToLowerInvariant();

        if (lower is "quit" or "exit" or "bye" or "stop" or "q")
            return new ParsedCommand { Type = CommandType.Quit, RawInput = input };

        var cmd = new ParsedCommand { RawInput = input };

        // Detect platform
        var amazonKeywords = new[] { "amazon", "amzon", "amz" };
        var flipkartKeywords = new[] { "flipkart", "flipcart", "flip", "flpkrt" };

        if (amazonKeywords.Any(k => lower.Contains(k))) cmd.Platform = "amazon";
        else if (flipkartKeywords.Any(k => lower.Contains(k))) cmd.Platform = "flipkart";

        // Detect buy intent
        if (lower.StartsWith("buy ") || lower.Contains(" buy ") || lower.Contains("purchase") || lower.Contains("order"))
        {
            cmd.Type = CommandType.Buy;

            // Extract product name and clean it
            var product = lower;
            
            // Remove common verbs
            var verbs = new[] { "buy ", "purchase ", "order ", "get ", "shop " };
            foreach (var v in verbs) if (product.StartsWith(v)) product = product.Substring(v.Length);

            // Remove platform noise
            var platformNoise = new[] { "on ", "from ", "at ", "in " };
            var platforms = new[] { "flipkart", "flipcart", "flip", "amazon", "amzon", "amz" };

            foreach (var p in platforms)
            {
                foreach (var noise in platformNoise)
                {
                    product = product.Replace(noise + p, "");
                }
            }

            cmd.Product = System.Globalization.CultureInfo.CurrentCulture.TextInfo
                .ToTitleCase(product.Trim());
            return cmd;
        }

        if (lower.StartsWith("search") || lower.StartsWith("find") || lower.StartsWith("look"))
        {
            cmd.Type = CommandType.Search;
            cmd.Product = input.Replace("search ", "").Replace("find ", "").Replace("look for ", "").Trim();
            return cmd;
        }

        if (lower.StartsWith("open ") || lower.StartsWith("go to ") || lower.StartsWith("visit "))
        {
            cmd.Type = CommandType.OpenWebsite;
            cmd.Extra["url"] = lower.Replace("open ", "").Replace("go to ", "").Replace("visit ", "").Trim();
            return cmd;
        }

        cmd.Type = CommandType.Unknown;
        return cmd;
    }

    private static ParsedCommand DeserializeCommand(string json, string rawInput)
    {
        try
        {
            var obj = JObject.Parse(json.Trim());
            var typeStr = obj["type"]?.ToString() ?? "unknown";
            var type = typeStr switch
            {
                "buy"          => CommandType.Buy,
                "search"       => CommandType.Search,
                "open_website" => CommandType.OpenWebsite,
                "quit"         => CommandType.Quit,
                _              => CommandType.Unknown
            };
            var extra = new Dictionary<string, string>();
            if (obj["extra"] is JObject extraObj)
                foreach (var prop in extraObj.Properties())
                    extra[prop.Name] = prop.Value.ToString();

            return new ParsedCommand
            {
                Type     = type,
                Product  = obj["product"]?.ToString() ?? "",
                Platform = obj["platform"]?.Type == JTokenType.Null ? null : obj["platform"]?.ToString(),
                Extra    = extra,
                RawInput = rawInput
            };
        }
        catch
        {
            return ParseLocally(rawInput);
        }
    }
}