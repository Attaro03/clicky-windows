namespace Clicky.Llm;

/// <summary>
/// LLM-Provider für Ollama (lokale Modelle).
/// Unterstützt Text-only und JSON-Modus.
/// </summary>
public sealed class OllamaProvider : ILLMProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly string _defaultModel;

    public string Name => "Ollama";

    public LlmCapabilities Capabilities => 
        LlmCapabilities.Text | LlmCapabilities.JsonMode | LlmCapabilities.Local;

    public OllamaProvider(string baseUrl = "http://localhost:11434", string defaultModel = "llama3.1")
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _defaultModel = defaultModel;
        _httpClient = new HttpClient();
    }

    public async Task<LlmResponse> GenerateAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        var model = request.Model ?? _defaultModel;
        
        var payload = new
        {
            model = model,
            prompt = request.UserPrompt,
            system = request.SystemPrompt,
            stream = false,
            format = request.RequireJson ? "json" : null,
            options = new
            {
                temperature = request.Temperature,
                num_predict = request.MaxOutputTokens
            }
        };

        var json = System.Text.Json.JsonSerializer.Serialize(payload);
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync($"{_baseUrl}/api/generate", content, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new LlmException($"Ollama API error: {response.StatusCode} - {error}");
        }

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = System.Text.Json.JsonSerializer.Deserialize<OllamaGenerateResponse>(responseJson);

        if (result == null || string.IsNullOrEmpty(result.Response))
        {
            throw new LlmException("Ollama returned empty response");
        }

        return new LlmResponse
        {
            Content = result.Response,
            Model = model,
            Provider = Name,
            Usage = new TokenUsage
            {
                PromptTokens = result.PromptEvalCount,
                CompletionTokens = result.EvalCount,
                TotalTokens = result.PromptEvalCount + result.EvalCount
            }
        };
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}

/// <summary>
/// Response-Modell für Ollama Generate API
/// </summary>
internal sealed record OllamaGenerateResponse
{
    public string Model { get; init; } = "";
    public string Response { get; init; } = "";
    public bool Done { get; init; }
    public int PromptEvalCount { get; init; }
    public int EvalCount { get; init; }
};
