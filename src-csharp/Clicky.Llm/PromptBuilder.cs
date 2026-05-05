namespace Clicky.Llm;

using Clicky.Core.Models;
using System.Text.Json;

/// <summary>
/// Builds prompts for LLM consumption.
/// </summary>
public class PromptBuilder
{
    public string BuildTextPrompt(UserIntent intent, UiContext context)
    {
        var compactJson = SerializeCompactContext(context);

        return $"""
            Benutzerabsicht:
            {intent.Text}

            Aktueller UI-Kontext:
            {compactJson}

            Aufgabe:
            Wähle das beste Element und erstelle einen Aktionsplan.
            """;
    }

    public string BuildVisionPrompt(UserIntent intent, string overlayInstruction)
    {
        return $"""
            Benutzerabsicht:
            {intent.Text}

            {overlayInstruction}

            Im Screenshot sind namenlose UI-Elemente mit farbigen IDs markiert.
            Wähle die sichtbare Overlay-ID des Elements, das geklickt werden soll.

            Antworte ausschließlich als JSON.
            """;
    }

    private static string SerializeCompactContext(UiContext context)
    {
        // Create compact JSON representation using short field names
        var compactObj = new
        {
            w = new
            {
                title = context.Window.Title,
                app = context.Window.ProcessName,
                r = new[] { 
                    (int)context.Window.Bounds.X,
                    (int)context.Window.Bounds.Y,
                    (int)context.Window.Bounds.Width,
                    (int)context.Window.Bounds.Height
                }
            },
            e = context.Elements.Select(el => new
            {
                id = el.Id,
                t = el.ControlType,
                n = el.Name ?? "",
                a = el.AutomationId ?? "",
                r = new[] {
                    (int)el.Bounds.X,
                    (int)el.Bounds.Y,
                    (int)el.Bounds.Width,
                    (int)el.Bounds.Height
                },
                h = el.HelpText ?? ""
            }).ToArray()
        };

        return JsonSerializer.Serialize(compactObj, new JsonSerializerOptions
        {
            WriteIndented = false,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });
    }

    public static List<UiElementRef> PrioritizeAndLimit(
        List<UiElementRef> elements,
        string userIntent,
        int maxElements = 60)
    {
        var intentWords = userIntent
            .ToLowerInvariant()
            .Split(new[] { ' ', ',', '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet();

        // Score elements by relevance to user intent
        var scored = elements.Select(el =>
        {
            double score = el.Score;

            // Boost if name contains intent words
            if (!string.IsNullOrWhiteSpace(el.Name))
            {
                var nameWords = el.Name.ToLowerInvariant()
                    .Split(new[] { ' ', ',', '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);
                
                foreach (var word in nameWords)
                {
                    if (intentWords.Contains(word))
                        score += 5;
                }
            }

            // Boost if help text contains intent words
            if (!string.IsNullOrWhiteSpace(el.HelpText))
            {
                var helpWords = el.HelpText.ToLowerInvariant()
                    .Split(new[] { ' ', ',', '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);
                
                foreach (var word in helpWords)
                {
                    if (intentWords.Contains(word))
                        score += 3;
                }
            }

            return (Element: el, Score: score);
        });

        // Sort by score and take top N
        return scored
            .OrderByDescending(x => x.Score)
            .Take(maxElements)
            .Select(x => x.Element)
            .ToList();
    }
}
