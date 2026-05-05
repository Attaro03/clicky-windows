# Implementierungsstatus - Clicky.Windows C# Portierung

## Abgeschlossene Komponenten (Phase 1-2)

### ✅ Clicky.Core (Basis-Modelle)
- `RectDto` - Rechteck-Struktur mit Flächenberechnung
- `WindowRef` - Fenster-Referenz mit Handle, Titel, Prozess-Info
- `UiElementRef` - UI-Element mit allen Properties für LLM
- `UiContext` - Erfasster UI-Kontext mit Element-Liste
- `UiContextQuality` - Qualitätsbewertung für Routing-Entscheidung
- `UiCaptureOptions` - Konfiguration für UI-Explorer
- `ActionStep` - Einzelne Aktion im Aktionsplan
- `ActionPlan` - Multi-Step Aktionsplan vom LLM
- `SafetyDecision` - Ergebnis der Sicherheitsprüfung
- `AppSettings` - Haupteinstellungen der Anwendung
- `LlmSettings` - LLM-Provider-Konfiguration

### ✅ Clicky.UIAutomation
- `INativeWindowService` / `NativeWindowService` - Win32-API für Fenster-Operationen
  - GetForegroundWindow
  - SetForegroundWindow
  - GetWindowTitle, GetWindowProcessName, GetWindowProcessId
  - GetWindowBounds mit RECT-Struktur
- `IUiExplorer` - Interface für UI-Erfassung
- `IUiContextQualityAnalyzer` / `UiContextQualityAnalyzer` - Quality Analyzer
  - Chromium/Electron-Erkennung (Chrome, Edge, VS Code, Discord, Slack, Teams, Notion)
  - Semantische Dichte-Berechnung
  - Giant-Pane-Erkennung (>85% Fensterfläche)
  - Automatische Vision-Fallback-Entscheidung

### ✅ Clicky.Llm
- `PromptBuilder` - Kompakte Prompt-Erstellung
  - Text-only Prompts mit stark gekürztem JSON (w, e, id, t, n, a, r, h)
  - Vision-Prompts für Overlay-Fallback
  - Maximal 60 Elemente pro Prompt
- `ResponseParser` - JSON-Parsing und Validierung
  - Markdown-Codeblock-Bereinigung
  - Schema-Validierung (max 5 Aktionen, gültige Action-Typen)
  - Repair-Prompt bei ungültigem JSON

### ✅ Clicky.Actions
- `ISafetyPolicy` / `SafetyPolicy` - Sicherheitsrichtlinien
  - Deny-Keywords (Passwort, Token, Kreditkarte, IBAN)
  - Risky-Keywords (Kauf, Zahlung, Löschen, Senden, Bestätigen)
  - Risiko-Prozesse (Outlook, Thunderbird, Banking, PayPal, Amazon)
  - Konfidenz-basierte Prüfung (<0.5 → Confirmation)

### 📁 Projektstruktur
- Solution-File mit 7 Projekten
- Alle `.csproj` Files mit .NET 8.0-windows Target
- README.md mit Architekturübersicht

## Fehlende Komponenten (nächste Schritte)

### 🔲 Clicky.UIAutomation (Fortsetzung)
- [ ] `UiExplorerService` - Hauptimplementierung mit UI Automation API
  - AutomationElement.FromHandle
  - FindAll mit ControlType-Filter
  - Property-Extraktion (Name, AutomationId, BoundingRectangle, HelpText)
  - Element-Normalisierung und Deduplizierung
  - Ranking und Limitierung

### 🔲 Clicky.Overlay
- [ ] `IOverlayService` / `OverlayService` - Transparentes Overlay
  - WPF-Fenster mit Win32-Flags (WS_EX_LAYERED, WS_EX_TRANSPARENT, WS_EX_NOACTIVATE)
  - Label-Positionierung (Zentriert, Kollisionsvermeidung)
  - Screenshot-Erstellung mit Labels
- [ ] `MultiMonitorGeometryService` - Multi-Monitor-Support
- [ ] `ScreenshotService` - Bildschirmfoto-Erfassung

### 🔲 Clicky.Llm (Provider)
- [ ] `ILLMProvider` - Interface
- [ ] `OllamaProvider` - Lokaler Provider (http://localhost:11434)
- [ ] `OpenRouterProvider` - Cloud-Provider mit Vision-Support
- [ ] `DeepSeekProvider` - Günstiger Cloud-Text-Provider
- [ ] `LlmRouter` - Routing-Logik basierend auf ContextQuality

### 🔲 Clicky.Actions (Fortsetzung)
- [ ] `IActionRunner` / `ActionRunner` - Aktionsausführung
  - Fokus-Management (Fenster + Element)
  - UIA InvokePattern/TogglePattern
  - Input-Injection als Fallback (SendInput)
  - Mausposition-Zurücksetzen optional
- [ ] `IInputSimulator` / `InputSimulator` - Tastatur/Maus-Steuerung

### 🔲 Clicky.Voice
- [ ] `IVoiceCaptureService` - Audioaufnahme mit NAudio
- [ ] `ISpeechToTextProvider` - STT-Interface
- [ ] `WhisperLocalProvider` - Lokales Whisper
- [ ] `WhisperCloudProvider` - Cloud-Whisper

### 🔲 Clicky.App.Wpf
- [ ] `App.xaml` / `App.xaml.cs` - WPF-Anwendung
- [ ] `MainWindow.xaml` - Hauptfenster (ggf. versteckt)
- [ ] `OverlayWindow.xaml` - Transparentes Overlay-Fenster
- [ ] `TrayService` - System-Tray mit NotifyIcon
- [ ] `HotkeyService` - Globale Hotkeys
- [ ] `SmartActionWorkflow` - Orchestrierung des Haupt-Workflows
- [ ] Dependency Injection Setup
- [ ] appsettings.json

## Nächste Priorität

1. **UiExplorerService** - Kernstück der UI-Erfassung
2. **OverlayService** mit Win32-Click-Through
3. **LLM Provider** (Ollama zuerst für lokale Tests)
4. **ActionRunner** mit UIA-InvokePattern
5. **WPF App** mit Tray und Hotkey

## Build-Hinweis

Dieses Projekt erfordert **.NET 8 SDK** und **Windows 10/11** zum Kompilieren und Ausführen, da:
- WPF nur auf Windows verfügbar ist
- UI Automation Windows-spezifisch ist
- Win32-APIs verwendet werden
