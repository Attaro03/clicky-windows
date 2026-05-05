namespace Clicky.Llm;

/// <summary>
/// Router für LLM-Provider. Wählt basierend auf Anfrage-Typ und Konfiguration den passenden Provider.
/// </summary>
public sealed class LlmRouter : IDisposable
{
    private readonly Dictionary<string, ILLMProvider> _providers = new();
    private readonly LlmRoutingPolicy _policy;

    public LlmRouter(LlmRoutingPolicy policy)
    {
        _policy = policy;
    }

    public void RegisterProvider(ILLMProvider provider)
    {
        _providers[provider.Name.ToLowerInvariant()] = provider;
    }

    public async Task<LlmResponse> RouteAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        var providerName = SelectProvider(request);
        
        if (!_providers.TryGetValue(providerName.ToLowerInvariant(), out var provider))
        {
            throw new LlmException($"Provider '{providerName}' not found or not registered.");
        }

        return await provider.GenerateAsync(request, cancellationToken);
    }

    private string SelectProvider(LlmRequest request)
    {
        // Privacy-Modus: Nur lokale Provider
        if (_policy.PreferLocal)
        {
            var localProvider = _providers.Values.FirstOrDefault(p => p.Capabilities.HasFlag(LlmCapabilities.Local));
            if (localProvider != null)
            {
                return localProvider.Name;
            }
        }

        // Vision-Anfrage: Vision-fähigen Provider wählen
        if (request.Images.Count > 0)
        {
            if (!_policy.AllowCloudVision)
            {
                throw new LlmException("Vision requests require cloud provider but AllowCloudVision is false.");
            }

            var visionProvider = _providers.Values.FirstOrDefault(p => p.Capabilities.HasFlag(LlmCapabilities.Vision));
            if (visionProvider != null)
            {
                return visionProvider.Name;
            }

            // Fallback auf konfigurierten Vision-Provider
            if (!string.IsNullOrEmpty(_policy.VisionProvider) && 
                _providers.ContainsKey(_policy.VisionProvider.ToLowerInvariant()))
            {
                return _policy.VisionProvider;
            }
        }

        // Text-only: Günstigen Provider wählen
        if (!string.IsNullOrEmpty(_policy.TextCheapProvider) &&
            _providers.ContainsKey(_policy.TextCheapProvider.ToLowerInvariant()))
        {
            return _policy.TextCheapProvider;
        }

        // Fallback auf Cloud-Provider
        if (!string.IsNullOrEmpty(_policy.TextCloudProvider) &&
            _providers.ContainsKey(_policy.TextCloudProvider.ToLowerInvariant()))
        {
            return _policy.TextCloudProvider;
        }

        // Letzter Ausweg: Erster verfügbarer Provider
        return _providers.Keys.FirstOrDefault() 
            ?? throw new LlmException("No LLM provider available.");
    }

    public void Dispose()
    {
        foreach (var provider in _providers.Values)
        {
            if (provider is IDisposable d)
            {
                d.Dispose();
            }
        }
    }
}

/// <summary>
/// Routing-Policy für LLM-Provider
/// </summary>
public sealed record LlmRoutingPolicy
{
    public string? TextCheapProvider { get; init; } = "ollama";
    public string? TextCloudProvider { get; init; } = "deepseek";
    public string? VisionProvider { get; init; } = "openrouter";
    public bool PreferLocal { get; init; } = true;
    public bool AllowCloudVision { get; init; } = false;
};
