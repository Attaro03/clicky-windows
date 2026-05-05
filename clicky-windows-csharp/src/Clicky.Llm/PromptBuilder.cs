using System.Text;
using System.Text.Json;
using Clicky.Core.Models;

namespace Clicky.Llm;

/// <summary>
/// Baut kompakte Prompts für LLMs mit minimalem Token-Verbrauch.
/// </summary>
public class PromptBuilder
{
    private const string SystemPromptText = @"Du bist ein Windows-Steuerungs-Assistent.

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
  ""actions"": [
    {
      ""action"": ""click|double_click|type|hotkey|none"",
      ""id"": ""Element-ID oder leer"",
      ""text"": ""nur bei type"",
      ""keys"": [""ENTER""],
      ""after"": ""continue|recapture|stop""
    }
  ],
  ""confidence"": 0.0,
  ""reason"": ""kurzer maschinenlesbarer Grund""
}

Regeln:
- Maximal 5 Aktionen.
- Verwende nur IDs aus der Elementliste.
- Plane keine Klicks auf UI-Zustände, die du noch nicht sehen kannst.
- Wenn eine Aktion vermutlich ein neues Menü, Fenster oder eine neue Seite öffnet, setze after=""recapture"".
- Wenn kein geeignetes Element existiert, verwende action=""none"".";

    /// <summary>
    /// Baut einen Text-only Prompt aus User-Anfrage und UI-Kontext.
    /// </summary>
    public string BuildTextPrompt(string userIntent, UiContext context)
    {
        var compactJson = SerializeCompactContext(context);

        var sb = new StringBuilder();
        sb.AppendLine("Benutzerabsicht:");
        sb.AppendLine(userIntent);
        sb.AppendLine();
        sb.AppendLine("Aktueller UI-Kontext:");
        sb.Append(compactJson);
        sb.AppendLine();
        sb.AppendLine();
        sb.AppendLine("Aufgabe:");
        sb.AppendLine("Wähle das beste Element und erstelle einen Aktionsplan.");

        return sb.ToString();
    }

    /// <summary>
    /// Baut einen Vision-Prompt für Screenshot-basierte Entscheidungen.
    /// </summary>
    public string BuildVisionPrompt(string userIntent, int overlayElementCount)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Benutzerabsicht:");
        sb.AppendLine(userIntent);
        sb.AppendLine();
        sb.AppendLine($"Im Screenshot sind {overlayElementCount} namenlose UI-Elemente mit farbigen IDs markiert.");
        sb.AppendLine("Wähle die sichtbare Overlay-ID des Elements, das geklickt werden soll.");
        sb.AppendLine();
        sb.AppendLine("Antworte ausschließlich als JSON:");
        sb.AppendLine(@"{");
        sb.AppendLine(@"  ""actions"": [");
        sb.AppendLine(@"    {");
        sb.AppendLine(@"      ""action"": ""click"",");
        sb.AppendLine(@"      ""overlayId"": ""1"",");
        sb.AppendLine(@"      ""after"": ""continue""");
        sb.AppendLine(@"    }");
        sb.AppendLine(@"  ],");
        sb.AppendLine(@"  ""confidence"": 0.0,");
        sb.AppendLine(@"  ""reason"": ""icon_button""");
        sb.AppendLine(@"}");

        return sb.ToString();
    }

    /// <summary>
    /// Serialisiert den UI-Kontext in ein kompaktes JSON-Format mit kurzen Feldnamen.
    /// w = window, e = elements, id = id, t = type, n = name, a = automationId, r = rect, h = helpText
    /// </summary>
    private static string SerializeCompactContext(UiContext context)
    {
        var doc = new JsonDocumentOptions { WriteIndented = false };
        
        using var stream = new MemoryStream();
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = false });

        writer.WriteStartObject();
        
        // Window (w)
        writer.WriteStartObject("w");
        writer.WriteString("title", context.Window.Title);
        writer.WriteString("app", context.Window.ProcessName);
        writer.WriteStartArray("r");
        writer.WriteNumberValue((int)context.Window.Bounds.X);
        writer.WriteNumberValue((int)context.Window.Bounds.Y);
        writer.WriteNumberValue((int)context.Window.Bounds.Width);
        writer.WriteNumberValue((int)context.Window.Bounds.Height);
        writer.WriteEndArray();
        writer.WriteEndObject();

        // Elements (e)
        writer.WriteStartArray("e");
        foreach (var element in context.Elements.Take(60)) // Maximal 60 Elemente
        {
            writer.WriteStartObject();
            writer.WriteString("id", element.Id);
            writer.WriteString("t", element.ControlType);
            
            if (!string.IsNullOrWhiteSpace(element.Name))
                writer.WriteString("n", element.Name);
            
            if (!string.IsNullOrWhiteSpace(element.AutomationId))
                writer.WriteString("a", element.AutomationId);
            
            writer.WriteStartArray("r");
            writer.WriteNumberValue((int)element.Bounds.X);
            writer.WriteNumberValue((int)element.Bounds.Y);
            writer.WriteNumberValue((int)element.Bounds.Width);
            writer.WriteNumberValue((int)element.Bounds.Height);
            writer.WriteEndArray();
            
            if (!string.IsNullOrWhiteSpace(element.HelpText))
                writer.WriteString("h", element.HelpText);
            
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        
        writer.WriteEndObject();
        writer.Flush();

        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
