using GroqSharp;
using Newtonsoft.Json;
using ShopBot.Config;

namespace ShopBot.Services;

public class AIService
{
    private readonly IGroqClient _client;

    public AIService()
    {
        _client = new GroqClient(AppConfig.GroqApiKey, AppConfig.GroqModel);
    }

    public async Task<List<ProductCandidate>> ExtractOrganicProducts(string scrapedData) 
        => await ExtractOrganicProducts("Amazon", scrapedData);

    public async Task<List<ProductCandidate>> ExtractOrganicProducts(string platform, string scrapedData)
    {
        string prompt = $@"
Analyze these {platform} search results. Identify the top 3 ORGANIC products (skip ads/sponsored).
Return ONLY a JSON array of objects with 'Title' and 'Url'.
Data:
{scrapedData}";

        try
        {
            string response = await _client.CreateChatCompletionAsync(new GroqSharp.Models.Message { Role = GroqSharp.Models.MessageRole.User, Content = prompt });
            return ParseJson<List<ProductCandidate>>(response) ?? new List<ProductCandidate>();
        }
        catch { return new List<ProductCandidate>(); }
    }

    public async Task<string?> IdentifyCartButton(string elementsData)
    {
        string prompt = $@"
Identify the 'Add to Cart' button from these elements. Return ONLY the ID or exact text of the button.
If not found, return 'NOT_FOUND'.
Elements:
{elementsData}";

        try
        {
            string response = await _client.CreateChatCompletionAsync(new GroqSharp.Models.Message { Role = GroqSharp.Models.MessageRole.User, Content = prompt });
            return response.Trim().Replace("\"", "");
        }
        catch { return "NOT_FOUND"; }
    }

    private T? ParseJson<T>(string response)
    {
        try {
            int start = response.IndexOf("[");
            int end = response.LastIndexOf("]");
            if (start != -1 && end != -1) response = response.Substring(start, end - start + 1);
            return JsonConvert.DeserializeObject<T>(response);
        } catch { return default; }
    }

    public class ProductCandidate
    {
        public string Title { get; set; } = "";
        public string Url   { get; set; } = "";
    }
}
