namespace Clicky.Llm;

/// <summary>
/// LLM-Provider für DeepSeek (günstige Cloud-Modelle).
/// OpenAI-kompatible API, Text-only.
/// </summary>
public sealed class DeepSeekProvider : ILLMProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _defaultModel;
    private const string BaseUrl = "https://api.deepseek.com/v1";

    public string Name => "DeepSeek";

    public LlmCapabilities Capabilities => 
        LlmCapabilities.Text | LlmCapabilities.JsonMode;

    public DeepSeekProvider(string apiKey, string defaultModel = "deepseek-chat")
    {
        _apiKey = apiKey;
        _defaultModel = defaultModel;
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task<LlmResponse> GenerateAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        var model = request.Model ?? _defaultModel;

        var messages = new List<object>
        {
            new { role = "system", content = request.SystemPrompt },
            new { role = "user", content = request.UserPrompt }
        };

        var payload = new
        {
            model = model,
            messages = messages,
            max_tokens = request.MaxOutputTokens,
            temperature = request.Temperature,
            response_format = request.RequireJson ? new { type = "json_object" } : null
        };

        var jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        var content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync($"{BaseUrl}/chat/completions", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new LlmException($"DeepSeek API error: {response.StatusCode} - {error}");
        }

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = System.Text.Json.JsonSerializer.Deserialize<DeepSeekResponse>(responseJson);

        if (result?.Choices == null || result.Choices.Length == 0 || string.IsNullOrEmpty(result.Choices[0].Message?.Content))
        {
            throw new LlmException("DeepSeek returned empty response");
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

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}

/// <summary>
/// Response-Modell für DeepSeek Chat Completions
/// </summary>
internal sealed record DeepSeekResponse
{
    public string? Id { get; init; }
    public string? Model { get; init; }
    public DeepSeekChoice[] Choices { get; init; } = [];
    public DeepSeekUsage? Usage { get; init; }
}

internal sealed record DeepSeekChoice
{
    public int Index { get; init; }
    public DeepSeekMessage Message { get; init; } = new();
    public string FinishReason { get; init; } = "";
}

internal sealed record DeepSeekMessage
{
    public string Role { get; init; } = "";
    public string? Content { get; init; }
}

internal sealed record DeepSeekUsage
{
    public int PromptTokens { get; init; }
    public int CompletionTokens { get; init; }
    public int TotalTokens { get; init; }
};
