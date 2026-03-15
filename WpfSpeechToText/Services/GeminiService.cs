using System.Net.Http;
using System.Text;
using System.Text.Json;
using WpfSpeechToText.Models;

namespace WpfSpeechToText.Services;

public sealed class GeminiService : IGeminiService
{
    private readonly HttpClient _httpClient;
    private const string ApiKeyEnvironmentVariable = "GEMINI_API_KEY";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GeminiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<GeminiResponse> ProcessCommandAsync(string userSpeech, IReadOnlyList<Car> inventory, CancellationToken ct = default)
    {
        var apiKey = Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable)?.Trim();
        if (string.IsNullOrEmpty(apiKey))
            throw new InvalidOperationException(
                $"The environment variable '{ApiKeyEnvironmentVariable}' is not set. " +
                "Please set it to your Gemini API key.");

        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-lite:generateContent?key={apiKey}";

        var systemPrompt = BuildSystemPrompt(inventory);
        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = $"{systemPrompt}\n\nUser command: {userSpeech}" } }
                }
            }
        };

        var json = JsonSerializer.Serialize(requestBody, JsonOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync(endpoint, content, ct);

        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = TryExtractErrorMessage(responseBody) ?? response.ReasonPhrase ?? "Unknown error";
            throw new HttpRequestException($"Gemini API call failed ({(int)response.StatusCode}): {errorMessage}");
        }

        return ParseGeminiResponse(responseBody);
    }

    private static string BuildSystemPrompt(IReadOnlyList<Car> inventory)
    {
        var inventoryJson = JsonSerializer.Serialize(inventory, JsonOptions);

        return $$"""
            You are a car dealership inventory assistant. You help manage a car inventory through voice commands.

            Current inventory:
            {{inventoryJson}}

            Respond with a single JSON object (no markdown, no code fences) with this exact schema:
            {
              "action": "add" | "remove" | "update" | "query",
              "message": "A friendly confirmation or answer to display to the user",
              "vin": "The VIN of the car to remove or update (for remove/update actions)",
              "car": { "vin": "...", "make": "...", "model": "...", "year": 0, "color": "...", "price": 0, "mileage": 0 }
            }

            Rules:
            - For "add": Generate a unique VIN (e.g., "VIN-" + 8 random alphanumeric chars) if the user doesn't provide one. Fill in the car object with all details from the user's speech. Set reasonable defaults for missing fields (price=0, mileage=0, color="Unknown").
            - For "remove": Resolve the user's description (e.g., "the blue Honda") to the matching VIN from the inventory. Set the "vin" field.
            - For "update": Resolve the car description to a VIN. Set "vin" to identify the car and "car" with the full updated car data (merge existing data with changes).
            - For "query": Just answer the question in "message". No vin or car needed.
            - Always be helpful and conversational in the "message" field.
            - If you cannot determine the action, use "query" and explain in "message".
            """;
    }

    public static GeminiResponse ParseGeminiResponse(string responseBody)
    {
        using var doc = JsonDocument.Parse(responseBody);
        var root = doc.RootElement;

        var text = root
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString() ?? string.Empty;

        // Strip markdown code fences if present
        text = text.Trim();
        if (text.StartsWith("```"))
        {
            var firstNewline = text.IndexOf('\n');
            if (firstNewline >= 0)
                text = text[(firstNewline + 1)..];
        }
        if (text.EndsWith("```"))
        {
            text = text[..^3];
        }
        text = text.Trim();

        return JsonSerializer.Deserialize<GeminiResponse>(text, JsonOptions)
               ?? throw new InvalidOperationException("Failed to parse Gemini response as GeminiResponse.");
    }

    private static string? TryExtractErrorMessage(string responseBody)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseBody);
            if (doc.RootElement.TryGetProperty("error", out var errorElement))
            {
                if (errorElement.TryGetProperty("message", out var messageElement))
                    return messageElement.GetString();
            }
        }
        catch (JsonException) { }
        return null;
    }
}
