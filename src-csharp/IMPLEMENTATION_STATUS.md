# Clicky.Windows C# Port - Implementierungsstatus

## Übersicht

Dieses Dokument listet den aktuellen Implementierungsstand der Clicky.Windows C#-Portierung auf.

## Abgeschlossene Komponenten (25 Dateien)

### Core-Modelle (`Clicky.Core`)
- ✅ `UiContext.cs` - UI-Kontext-Datenmodelle (WindowRef, UiElementRef, RectDto)
- ✅ `ActionModels.cs` - Aktionsmodelle (UiContextQuality, LlmDecision, LlmAction, ActionResult)
- ✅ `AppSettings.cs` - Konfigurationsmodell mit LLM-, UIExplorer-, Overlay- und Action-Einstellungen
- ✅ `SmartActionWorkflow.cs` - Haupt-Workflow-Orchestrator mit Recapture-Logik
- ✅ `ISmartActionWorkflow.cs` - Workflow-Interface

### UI Automation (`Clicky.UIAutomation`)
- ✅ `IUiExplorer.cs` - Interfaces (IUiExplorer, INativeWindowService, IUiElementNormalizer, IUiContextQualityAnalyzer)
- ✅ `UiExplorerService.cs` - UI-Explorer-Implementierung mit ControlType-Filterung
- ✅ `NativeWindowService.cs` - Win32 Native Window Services (GetForegroundWindow, SetForegroundWindow)
- ✅ `UiElementNormalizer.cs` - Normalisierung von AutomationElement zu DTOs
- ✅ `UiContextQualityAnalyzer.cs` - Qualitätsanalyse mit Chromium/Electron-Erkennung

### LLM Integration (`Clicky.Llm`)
- ✅ `ILLMProvider.cs` - LLM-Provider-Interface mit Capabilities und Request/Response-Modellen
- ✅ `PromptBuilder.cs` - Prompt-Erstellung mit kompakter JSON-Serialisierung
- ✅ `ResponseParser.cs` - JSON-Parsing und Validierung

### Actions (`Clicky.Actions`)
- ✅ `IActionRunner.cs` - Interfaces (IActionRunner, ISafetyPolicy, IInputSimulator)
- ✅ `SafetyPolicy.cs` - Sicherheitsrichtlinien mit Keyword-Erkennung und UAC-Dialog-Erkennung
- ✅ `ActionRunner.cs` - Action-Runner mit UIA-InvokePattern-Bevorzugung und Maus-Zurücksetzen
- ✅ `WindowsInputSimulator.cs` - SendInput-basierte Input-Injection

### Overlay (`Clicky.Overlay`)
- ✅ `IOverlayService.cs` - Interfaces (IOverlayService, IScreenshotService, IMultiMonitorGeometryService)
- ✅ `OverlayService.cs` - Overlay-Service mit Win32 Click-Through (WS_EX_LAYERED + WS_EX_TRANSPARENT)

### Voice (`Clicky.Voice`)
- ✅ `VoiceCaptureService.cs` - Voice-Capture-Interface und AudioCapture-Modell
- ✅ `SpeechToTextProvider.cs` - STT-Provider-Interface und SpeechToTextResult-Modell

### WPF App (`Clicky.App.Wpf`)
- ✅ `App.xaml` / `App.xaml.cs` - Hauptanwendung mit Logging, Tray und Hotkey-Integration
- ✅ `MainWindow.xaml` / `MainWindow.xaml.cs` - Unsichtbares Hauptfenster für Tray-Betrieb
- ✅ `Services/TrayService.cs` - System-Tray-Integration mit Kontextmenü
- ✅ `Services/HotkeyService.cs` - Globale Hotkeys mit RegisterHotKey Win32-API

## Architektur-Features

### Umgesetzte Kernentscheidungen
1. **UIA-First Ansatz**: Textlicher Kontext vor Screenshot
2. **UI Context Quality Analyzer**: Automatische Entscheidung für Vision-Fallback bei:
   - Chromium/Electron-Apps mit schlechtem Accessibility-Baum
   - Riesen Pane-Elementen (>85% Fensterfläche)
   - Geringer semantischer Dichte (<25%)
   - Zu wenigen Elementen (≤3)
3. **Win32 Click-Through Overlay**: WS_EX_LAYERED + WS_EX_TRANSPARENT + WS_EX_TOOLWINDOW + WS_EX_NOACTIVATE
4. **Multi-Step Actions**: Action-Array mit `after="recapture"` für Zustandswechsel
5. **Fokus-Management**: Fenster und Element werden vor jeder Aktion fokussiert
6. **Maus-Zurücksetzen**: Optionales Zurücksetzen der Mausposition (nur wenn Nutzer nicht interveniert)
7. **Safety Policy**: Blockiert riskante Aktionen (Send, Delete, Pay, UAC-Dialoge)
8. **LLM-Routing**: Lokale Provider (Ollama) bevorzugt, Cloud nur als Fallback

### Workflow
```
User Intent (Text oder Voice)
    ↓
UIExplorer erfasst fokussiertes Fenster
    ↓
UiContextQualityAnalyzer bewertet Qualität
    ↓
┌──────────────────────────────────────┐
│ Wenn brauchbar:                      │
│ → Text-only Prompt                   │
│ → Günstiges/lokales LLM              │
└──────────────────────────────────────┘
    ↓
┌──────────────────────────────────────┐
│ Wenn unbrauchbar:                    │
│ → Overlay mit IDs anzeigen           │
│ → Screenshot mit Overlay             │
│ → Vision-fähiges Cloud-LLM           │
└──────────────────────────────────────┘
    ↓
LLM liefert ActionPlan JSON
    ↓
ResponseParser + Schema Validation
    ↓
SafetyPolicy prüft Risiko
    ↓
ActionRunner führt aus:
  - Fenster fokussieren
  - Element fokussieren
  - UIA InvokePattern bevorzugen
  - Sonst Koordinatenklick
  - Optional Maus zurücksetzen
    ↓
Wenn after="recapture":
  → Neuen UI-Kontext erfassen
  → Nächste Planungsrunde
```

## Fehlende Implementierungen

### Phase 1: WPF-App-Grundgerüst (ABGESCHLOSSEN)
- ✅ `Clicky.App.Wpf/App.xaml.cs` - Hauptanwendung mit Logging
- ✅ `Clicky.App.Wpf/MainWindow.xaml` - Unsichtbares Hauptfenster
- ✅ `Clicky.App.Wpf/TrayService.cs` - System-Tray-Integration
- ✅ `Clicky.App.Wpf/HotkeyService.cs` - Globale Hotkeys

### Phase 2: LLM-Provider-Implementierungen
- [ ] `Clicky.Llm/OllamaProvider.cs` - Lokaler Ollama-Provider
- [ ] `Clicky.Llm/OpenRouterProvider.cs` - OpenRouter Cloud-Provider
- [ ] `Clicky.Llm/DeepSeekProvider.cs` - DeepSeek Cloud-Provider

### Phase 3: Voice-Implementierung
- [ ] `Clicky.Voice/VoiceCaptureServiceImpl.cs` - NAudio-basierte Audioaufnahme
- [ ] `Clicky.Voice/WhisperLocalProvider.cs` - Lokaler Whisper.cpp Provider
- [ ] `Clicky.Voice/WhisperCloudProvider.cs` - Cloud Whisper API

### Phase 4: Screenshot & Multi-Monitor
- [ ] `Clicky.Overlay/ScreenshotService.cs` - Screenshot-Erfassung
- [ ] `Clicky.Overlay/MultiMonitorGeometryService.cs` - DPI- und Multi-Monitor-Handling

### Phase 5: Tests
- [ ] `Clicky.Tests/PromptBuilderTests.cs`
- [ ] `Clicky.Tests/ResponseParserTests.cs`
- [ ] `Clicky.Tests/UiContextQualityAnalyzerTests.cs`
- [ ] `Clicky.Tests/SafetyPolicyTests.cs`

## Nächste Schritte

1. **LLM-Provider implementieren**: Ollama, OpenRouter, DeepSeek
2. **Screenshot-Service**: Graphics.CopyFromScreen für Overlay-Screenshots
3. **Voice-Capture**: NAudio für Push-to-Talk Aufnahme
4. **UI Explorer testen**: Mit Notepad, Calculator, Browser validieren
5. **SmartActionWorkflow integrieren**: Vollständige End-to-End-Verbindung

## Build-Anforderungen

- .NET 8 SDK
- Windows 10/11 (für WPF, UI Automation, Win32 APIs)
- Visual Studio 2022 oder VS Code mit C# Dev Kit

## Hinweis zur Ausführung

Dieses Projekt verwendet Windows-spezifische APIs:
- `System.Windows.Automation` (UI Automation)
- `user32.dll` P/Invoke (SendInput, GetForegroundWindow, RegisterHotKey, etc.)
- WPF für Overlay-Fenster
- `System.Windows.Forms` für Tray-Icon

Eine Ausführung ist nur auf Windows-Systemen möglich. Der aktuelle Linux-Container dient nur der Code-Entwicklung.
