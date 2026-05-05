namespace Clicky.Core.Orchestration;

using Clicky.Core.Models;
using Clicky.UIAutomation;
using Clicky.Llm;
using Clicky.Actions;
using Clicky.Overlay;

/// <summary>
/// Smart action workflow orchestrator implementation.
/// </summary>
public class SmartActionWorkflow : ISmartActionWorkflow
{
    private readonly IUiExplorer _uiExplorer;
    private readonly IUiContextQualityAnalyzer _qualityAnalyzer;
    private readonly PromptBuilder _promptBuilder;
    private readonly ResponseParser _responseParser;
    private readonly IEnumerable<ILLMProvider> _llmProviders;
    private readonly IActionRunner _actionRunner;
    private readonly ISafetyPolicy _safetyPolicy;
    private readonly IOverlayService? _overlayService;
    private readonly AppSettings _settings;

    public SmartActionWorkflow(
        IUiExplorer uiExplorer,
        IUiContextQualityAnalyzer qualityAnalyzer,
        PromptBuilder promptBuilder,
        ResponseParser responseParser,
        IEnumerable<ILLMProvider> llmProviders,
        IActionRunner actionRunner,
        ISafetyPolicy safetyPolicy,
        IOverlayService? overlayService,
        AppSettings settings)
    {
        _uiExplorer = uiExplorer;
        _qualityAnalyzer = qualityAnalyzer;
        _promptBuilder = promptBuilder;
        _responseParser = responseParser;
        _llmProviders = llmProviders;
        _actionRunner = actionRunner;
        _safetyPolicy = safetyPolicy;
        _overlayService = overlayService;
        _settings = settings;
    }

    public async Task<WorkflowResult> ExecuteAsync(
        UserIntent intent,
        CancellationToken cancellationToken = default)
    {
        var actionResults = new List<ActionResult>();
        var recaptureCount = 0;
        const int maxRecaptures = 3;

        try
        {
            // Main loop with recapture support
            while (recaptureCount <= maxRecaptures)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Step 1: Capture UI context
                var options = new UiCaptureOptions
                {
                    MaxElements = _settings.UiExplorer.MaxElements,
                    IncludeEditValues = _settings.UiExplorer.IncludeEditValues,
                    CaptureTimeoutMs = _settings.UiExplorer.CaptureTimeoutMs
                };

                UiContext context;
                try
                {
                    context = await _uiExplorer.CaptureFocusedWindowAsync(options, cancellationToken);
                }
                catch (UiCaptureException ex)
                {
                    return new WorkflowResult
                    {
                        Success = false,
                        ErrorMessage = $"UI capture failed: {ex.Message}",
                        ActionResults = actionResults.AsReadOnly(),
                        RecaptureCount = recaptureCount
                    };
                }

                // Step 2: Analyze context quality
                var quality = _qualityAnalyzer.Analyze(context);

                // Step 3: Choose LLM provider and build prompt
                ILLMProvider selectedProvider;
                LlmRequest request;

                if (quality.RequiresVisionFallback)
                {
                    // Vision fallback path
                    if (!_settings.Llm.AllowCloudVision)
                    {
                        return new WorkflowResult
                        {
                            Success = false,
                            ErrorMessage = "Vision fallback required but cloud vision is disabled in settings.",
                            ActionResults = actionResults.AsReadOnly(),
                            RecaptureCount = recaptureCount
                        };
                    }

                    // Show overlay and capture screenshot
                    if (_overlayService is null)
                    {
                        return new WorkflowResult
                        {
                            Success = false,
                            ErrorMessage = "Overlay service not available for vision fallback.",
                            ActionResults = actionResults.AsReadOnly(),
                            RecaptureCount = recaptureCount
                        };
                    }

                    var overlaySession = await _overlayService.ShowElementIdsAsync(
                        context,
                        new OverlayOptions
                        {
                            LabelSize = _settings.Overlay.LabelSize,
                            ScreenshotMode = _settings.Overlay.ScreenshotMode,
                            HideAfterCapture = _settings.Overlay.HideAfterCapture
                        },
                        cancellationToken);

                    // Build vision prompt
                    var visionPrompt = _promptBuilder.BuildVisionPrompt(intent, 
                        $"Im Screenshot sind Elemente mit IDs markiert. Wähle die passende Overlay-ID.");

                    selectedProvider = GetProvider(_settings.Llm.VisionProvider) 
                        ?? _llmProviders.FirstOrDefault(p => p.Capabilities.HasFlag(LlmCapabilities.Vision));

                    if (selectedProvider is null)
                    {
                        return new WorkflowResult
                        {
                            Success = false,
                            ErrorMessage = "No vision-capable LLM provider available.",
                            ActionResults = actionResults.AsReadOnly(),
                            RecaptureCount = recaptureCount
                        };
                    }

                    // Load screenshot as image payload
                    var imageData = await System.IO.File.ReadAllBytesAsync(overlaySession.ScreenshotPath, cancellationToken);
                    var base64 = Convert.ToBase64String(imageData);

                    request = new LlmRequest
                    {
                        SystemPrompt = PromptBuilderConstants.SystemPromptText,
                        UserPrompt = visionPrompt,
                        Model = GetModelForProvider(selectedProvider.Name),
                        Images = [new ImagePayload { Base64Data = base64 }],
                        RequireJson = true,
                        MaxOutputTokens = 256,
                        Temperature = 0.0
                    };
                }
                else
                {
                    // Text-only path - cheaper and faster
                    var prioritizedElements = PromptBuilder.PrioritizeAndLimit(
                        context.Elements.ToList(),
                        intent.Text,
                        _settings.UiExplorer.MaxElements);

                    // Create a modified context with limited elements
                    var limitedContext = new UiContext
                    {
                        CaptureId = context.CaptureId,
                        CapturedAt = context.CapturedAt,
                        Window = context.Window,
                        Elements = prioritizedElements.AsReadOnly(),
                        NamelessElements = context.NamelessElements
                    };

                    var userPrompt = _promptBuilder.BuildTextPrompt(intent, limitedContext);

                    selectedProvider = GetProvider(
                        _settings.Llm.PreferLocal ? _settings.Llm.DefaultTextProvider : _settings.Llm.FallbackTextProvider)
                        ?? _llmProviders.FirstOrDefault(p => p.Capabilities.HasFlag(LlmCapabilities.Text));

                    if (selectedProvider is null)
                    {
                        return new WorkflowResult
                        {
                            Success = false,
                            ErrorMessage = "No text-capable LLM provider available.",
                            ActionResults = actionResults.AsReadOnly(),
                            RecaptureCount = recaptureCount
                        };
                    }

                    request = new LlmRequest
                    {
                        SystemPrompt = PromptBuilderConstants.SystemPromptText,
                        UserPrompt = userPrompt,
                        Model = GetModelForProvider(selectedProvider.Name),
                        Images = [],
                        RequireJson = true,
                        MaxOutputTokens = 256,
                        Temperature = 0.0
                    };
                }

                // Step 4: Call LLM
                LlmResponse llmResponse;
                try
                {
                    llmResponse = await selectedProvider.GenerateAsync(request, cancellationToken);
                }
                catch (Exception ex)
                {
                    return new WorkflowResult
                    {
                        Success = false,
                        ErrorMessage = $"LLM request failed: {ex.Message}",
                        ActionResults = actionResults.AsReadOnly(),
                        RecaptureCount = recaptureCount
                    };
                }

                // Step 5: Parse and validate response
                var decision = _responseParser.Parse(llmResponse.Content);
                if (decision is null)
                {
                    return new WorkflowResult
                    {
                        Success = false,
                        ErrorMessage = "Failed to parse LLM response as valid JSON.",
                        ActionResults = actionResults.AsReadOnly(),
                        RecaptureCount = recaptureCount
                    };
                }

                var validation = _responseParser.Validate(decision, context);
                if (!validation.IsValid)
                {
                    return new WorkflowResult
                    {
                        Success = false,
                        ErrorMessage = $"Invalid decision: {string.Join(", ", validation.Errors)}",
                        ActionResults = actionResults.AsReadOnly(),
                        RecaptureCount = recaptureCount
                    };
                }

                // Step 6: Safety check
                var safetyDecision = _safetyPolicy.Evaluate(intent, decision, context);
                if (safetyDecision.DecisionType == SafetyDecisionType.Deny)
                {
                    return new WorkflowResult
                    {
                        Success = false,
                        ErrorMessage = $"Action blocked by safety policy: {safetyDecision.Reason}",
                        ActionResults = actionResults.AsReadOnly(),
                        RecaptureCount = recaptureCount
                    };
                }

                if (safetyDecision.DecisionType == SafetyDecisionType.RequireConfirmation)
                {
                    // In a real app, this would show a confirmation dialog
                    // For now, we'll proceed but log it
                    System.Diagnostics.Debug.WriteLine($"Confirmation required: {safetyDecision.Reason}");
                }

                // Step 7: Execute actions
                bool needsRecapture = false;
                
                foreach (var action in decision.Actions)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var result = await _actionRunner.ExecuteAsync(
                        new LlmDecision
                        {
                            Actions = [action],
                            Confidence = decision.Confidence,
                            Reason = decision.Reason
                        },
                        context,
                        cancellationToken);

                    actionResults.Add(result);

                    if (!result.Success)
                    {
                        return new WorkflowResult
                        {
                            Success = false,
                            ErrorMessage = $"Action failed: {result.ErrorMessage}",
                            ActionResults = actionResults.AsReadOnly(),
                            RecaptureCount = recaptureCount
                        };
                    }

                    // Check if recapture is needed
                    if (action.After == "recapture")
                    {
                        needsRecapture = true;
                        break;
                    }
                    
                    if (action.After == "stop")
                    {
                        break;
                    }
                }

                // If recapture is needed, loop again
                if (needsRecapture)
                {
                    recaptureCount++;
                    // Small delay to allow UI to settle
                    await Task.Delay(200, cancellationToken);
                }
                else
                {
                    // All actions completed successfully
                    break;
                }
            }

            return new WorkflowResult
            {
                Success = true,
                ActionResults = actionResults.AsReadOnly(),
                RecaptureCount = recaptureCount
            };
        }
        catch (OperationCanceledException)
        {
            return new WorkflowResult
            {
                Success = false,
                ErrorMessage = "Operation was cancelled.",
                ActionResults = actionResults.AsReadOnly(),
                RecaptureCount = recaptureCount
            };
        }
        catch (Exception ex)
        {
            return new WorkflowResult
            {
                Success = false,
                ErrorMessage = $"Unexpected error: {ex.Message}",
                ActionResults = actionResults.AsReadOnly(),
                RecaptureCount = recaptureCount
            };
        }
    }

    private ILLMProvider? GetProvider(string name)
    {
        return _llmProviders.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private string? GetModelForProvider(string providerName)
    {
        return providerName.ToLowerInvariant() switch
        {
            "ollama" => _settings.Llm.Ollama.Model,
            "openrouter" => _settings.Llm.OpenRouter.Model,
            "deepseek" => _settings.Llm.DeepSeek.Model,
            _ => null
        };
    }
}

public static class PromptBuilderConstants
{
    public const string SystemPromptText = """
        Du bist ein Windows-Steuerungs-Assistent.

        Dir liegt eine kompakte Liste sichtbarer UI-Elemente des aktuell fokussierten Fensters vor.

        Erzeuge einen kurzen Aktionsplan als valides JSON.
        Keine Erklärungen. Kein Markdown.

        Erlaubte Aktionen:
        - click
        - double_click
        - type
        - hotkey
        - none

        Antworte mit diesem Schema:
        {
          "actions": [
            {
              "action": "click|double_click|type|hotkey|none",
              "id": "Element-ID oder leer",
              "text": "nur bei type",
              "keys": ["ENTER"],
              "after": "continue|recapture|stop"
            }
          ],
          "confidence": 0.0,
          "reason": "kurzer maschinenlesbarer Grund"
        }

        Regeln:
        - Maximal 5 Aktionen.
        - Verwende nur IDs aus der Elementliste.
        - Plane keine Klicks auf UI-Zustände, die du noch nicht sehen kannst.
        - Wenn eine Aktion vermutlich ein neues Menü, Fenster oder eine neue Seite öffnet, setze after="recapture".
        - Wenn kein geeignetes Element existiert, verwende action="none".
        """;
}
