namespace Clicky.Llm;

/// <summary>
/// LLM-Provider für OpenRouter (OpenAI-kompatible API mit vielen Modellen).
/// Unterstützt Text, Vision und JSON-Modus.
/// </summary>
public sealed class OpenRouterProvider : ILLMProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _defaultModel;
    private const string BaseUrl = "https://openrouter.ai/api/v1";

    public string Name => "OpenRouter";

    public LlmCapabilities Capabilities => 
        LlmCapabilities.Text | LlmCapabilities.Vision | LlmCapabilities.JsonMode;

    public OpenRouterProvider(string apiKey, string defaultModel = "openai/gpt-4o-mini")
    {
        _apiKey = apiKey;
        _defaultModel = defaultModel;
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        _httpClient.DefaultRequestHeaders.Add("HTTP-Referer", "https://github.com/tekram/clicky-windows");
        _httpClient.DefaultRequestHeaders.Add("X-Title", "Clicky.Windows");
    }

    public async Task<LlmResponse> GenerateAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        var model = request.Model ?? _defaultModel;

        var messages = new List<object>
        {
            new { role = "system", content = request.SystemPrompt },
            new { role = "user", content = BuildUserContent(request) }
        };

        var payload = new
        {
            model = model,
            messages = messages,
            max_tokens = request.MaxOutputTokens,
            temperature = request.Temperature
        };

        // JSON-Modus aktivieren falls gewünscht
        var jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
        });

        // Für JSON-Modus: response_format hinzufügen
        if (request.RequireJson)
        {
            using var doc = System.Text.Json.JsonDocument.Parse(jsonPayload);
            var dict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(jsonPayload)!;
            dict["response_format"] = new { type = "json_object" };
            jsonPayload = System.Text.Json.JsonSerializer.Serialize(dict);
        }

        var content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync($"{BaseUrl}/chat/completions", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new LlmException($"OpenRouter API error: {response.StatusCode} - {error}");
        }

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = System.Text.Json.JsonSerializer.Deserialize<OpenRouterResponse>(responseJson);

        if (result?.Choices == null || result.Choices.Length == 0 || string.IsNullOrEmpty(result.Choices[0].Message?.Content))
        {
            throw new LlmException("OpenRouter returned empty response");
        }

        return new LlmResponse
        {
            Content = result.Choices[0].Message.Content,
            Model = result.Model ?? model,
            Provider = Name,
            Usage = new TokenUsage
            {
                PromptTokens = result.Usage?.PromptTokens ?? 0,
                CompletionTokens = result.Usage?.CompletionTokens ?? 0,
                TotalTokens = result.Usage?.TotalTokens ?? 0
            }
        };
    }

    private object BuildUserContent(LlmRequest request)
    {
        if (request.Images.Count == 0)
        {
            return request.UserPrompt;
        }

        // Vision-Modus: Text + Bilder
        var contentList = new List<object> { new { type = "text", text = request.UserPrompt } };

        foreach (var image in request.Images)
        {
            contentList.Add(new
            {
                type = "image_url",
                image_url = new
                {
                    url = image.IsBase64 ? $"data:{image.MimeType};base64,{image.Data}" : image.Data
                }
            });
        }

        return contentList;
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}

/// <summary>
/// Response-Modell für OpenRouter/OpenAI Chat Completions
/// </summary>
internal sealed record OpenRouterResponse
{
    public string? Id { get; init; }
    public string? Model { get; init; }
    public OpenRouterChoice[] Choices { get; init; } = [];
    public OpenRouterUsage? Usage { get; init; }
}

internal sealed record OpenRouterChoice
{
    public int Index { get; init; }
    public OpenRouterMessage Message { get; init; } = new();
    public string FinishReason { get; init; } = "";
}

internal sealed record OpenRouterMessage
{
    public string Role { get; init; } = "";
    public string? Content { get; init; }
}

internal sealed record OpenRouterUsage
{
    public int PromptTokens { get; init; }
    public int CompletionTokens { get; init; }
    public int TotalTokens { get; init; }
};
