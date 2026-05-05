# Clicky.Windows - C#/.NET Portierung

Eine Windows-native Automatisierungsanwendung basierend auf dem Electron/TypeScript-Konzept von tekram/clicky-windows.

## Architektur

Die Anwendung folgt einem **UIA-First Ansatz**: Zuerst wird der Desktopzustand lokal per UI Automation textlich erfasst, bevor Screenshots an LLMs gesendet werden. Dies spart Kosten, verbessert den Datenschutz und erhöht die Zuverlässigkeit.

### Kernmodule

1. **Clicky.App.Wpf** - WPF-Hauptanwendung mit Tray, Hotkeys und Shell
2. **Clicky.Core** - Gemeinsame Modelle, Konfiguration und Interfaces
3. **Clicky.UIAutomation** - UI-Explorer mit Quality Analyzer für Chromium-Erkennung
4. **Clicky.Overlay** - Transparentes Win32-Overlay mit Click-Through
5. **Clicky.Llm** - Multi-Provider-Routing (Ollama, OpenRouter, DeepSeek)
6. **Clicky.Actions** - Action Runner mit Safety Policy
7. **Clicky.Voice** - Voice Input mit NAudio und STT-Providern

## Haupt-Workflow

```
User sagt/schreibt Aktion
    ↓
Hotkey / Voice löst SmartActionWorkflow aus
    ↓
UIExplorer liest fokussiertes Fenster lokal aus
    ↓
UIContextQualityAnalyzer bewertet Kontext
    ↓
Wenn gut: Text-only Prompt → günstiges/lokales LLM
Wenn schlecht: Overlay + Screenshot → Vision-Modell
    ↓
LLM liefert ActionPlan JSON
    ↓
ResponseParser validiert Schema
    ↓
SafetyPolicy prüft Risiko
    ↓
ActionRunner führt aus (UIA InvokePattern bevorzugt)
```

## Build & Entwicklung

Erfordert:
- Windows 10/11
- .NET 8 SDK
- Visual Studio 2022 oder VS Code

```bash
dotnet build Clicky.Windows.sln
dotnet run --project src/Clicky.App.Wpf/Clicky.App.Wpf.csproj
```

## Konfiguration

Siehe `AppSettings.cs` für alle Konfigurationsoptionen:
- LLM-Provider (Ollama lokal, OpenRouter/DeepSeek Cloud)
- UI-Explorer Limits
- Overlay-Einstellungen
- Safety Policies

## Sicherheit

- Keine automatischen Käufe, Zahlungen oder Löschaktionen
- Bestätigungspflicht bei riskanten Aktionen
- Edit-Feld-Inhalte standardmäßig nicht an Cloud-LLMs
- UIPI-Einschränkungen werden beachtet

## Lizenz

Siehe Originallizenz von tekram/clicky-windows
