# Clicky.Windows C# - Quickstart

## Projektstruktur

```
src-csharp/
├── Clicky.Windows.sln          # Solution-Datei
├── README.md                   # Architekturdokumentation
├── IMPLEMENTATION_STATUS.md    # Detaillierter Fortschritt
├── QUICKSTART.md               # Diese Datei
└── src/
    ├── Clicky.Core/            # Domain-Modelle, Konfiguration
    ├── Clicky.UIAutomation/    # UI-Automation, Window-Handling
    ├── Clicky.Llm/             # LLM-Provider (Ollama, OpenRouter, DeepSeek)
    ├── Clicky.Actions/         # ActionRunner, SafetyPolicy, Input-Simulation
    ├── Clicky.Overlay/         # Transparentes Overlay, Screenshot-Service
    ├── Clicky.Voice/           # Voice-Capture, Speech-to-Text
    ├── Clicky.App.Wpf/         # WPF-Hauptanwendung, Tray, Hotkeys
    └── Clicky.Tests/           # Unit-Tests
```

## Architektur-Prinzipien

### 1. UIA-First Ansatz
- **Primär**: UI Automation für textlichen Kontext (günstig, schnell, privat)
- **Fallback**: Vision mit Screenshot nur bei schlechter UI-Qualität

### 2. UI Context Quality Analyzer
Entscheidet automatisch:
- `semanticDensity >= 0.25` → Text-only LLM (lokal bevorzugt)
- `semanticDensity < 0.25` ODER Chromium/Electron → Vision-Fallback

### 3. Kostenbremse durch Routing
```
Privacy-Modus aktiv?
  ├─ Ja → Ollama (lokal), kein Cloud-Vision
  └─ Nein → Weiter
  
Vision benötigt?
  ├─ Ja → OpenRouter (GPT-4o-mini etc.)
  └─ Nein → Weiter

Text-only:
  ├─ PreferLocal → Ollama zuerst
  └─ Sonst → DeepSeek (günstig)
```

### 4. Multi-Step Actions mit Recapture
```json
{
  "actions": [
    {"action": "click", "id": "e005"},
    {"action": "type", "id": "e006", "text": "Hallo", "after": "continue"},
    {"action": "hotkey", "keys": ["ENTER"], "after": "recapture"}
  ]
}
```
- `after="recapture"` → Neuer UI-Kontext nach Aktion

### 5. Sicherheit
- Keine automatischen Käufe, Löschungen, E-Mails
- UAC-Dialoge blockieren
- Elevated Targets nur wenn App auch elevated
- Confidence-Gate unter 0.7 → Nutzerbestätigung

## Workflow

```
User drückt Hotkey (Strg+Alt+C) oder spricht
        ↓
Falls Voice: Audio aufnehmen → STT → Text
        ↓
Foreground Window erfassen (GetForegroundWindow)
        ↓
UIExplorer liest UIA-Baum (AutomationElement.FromHandle)
        ↓
UiContextQualityAnalyzer bewertet
        ↓
┌─────────────────────┬──────────────────────┐
│ Kontext gut         │ Kontext schlecht     │
│ (semantic ≥ 0.25)   │ (semantic < 0.25)    │
└─────────┬───────────┴──────────┬───────────┘
          ↓                      ↓
   Text-only Prompt        Overlay-IDs zeigen
   Lokales LLM (Ollama)    Screenshot mit Overlay
                           Vision-LLM (OpenRouter)
                          ↓
          └──────────────────┬──────────────────┘
                             ↓
                    LLM liefert ActionPlan JSON
                             ↓
                    ResponseParser validiert
                             ↓
                    SafetyPolicy prüft Risiko
                             ↓
                    ActionRunner führt aus:
                    1. Fenster fokussieren
                    2. Element fokussieren
                    3. UIA-InvokePattern bevorzugen
                    4. Sonst SendInput-Klick
                    5. Optional Maus zurücksetzen
                             ↓
                    Falls after="recapture":
                    Neuen Kontext erfassen & weiter
```

## Module im Detail

### Clicky.Core
- `UiContext`: Fenster + UI-Elemente als kompaktes JSON
- `ActionPlan`: Array von Aktionen mit `after`-Logik
- `AppSettings`: Konfiguration aus appsettings.json
- `SmartActionWorkflow`: Orchestrator

### Clicky.UIAutomation
- `UiExplorerService`: Erfasst interaktive Elemente
- `NativeWindowService`: Win32 Fenster-APIs
- `UiContextQualityAnalyzer`: Entscheidet Text vs. Vision
- **Erkennt Chromium/Electron**: Chrome, Edge, VS Code, Discord, Slack, Teams

### Clicky.Llm
- `OllamaProvider`: Lokal, privacy, llama3.1
- `OpenRouterProvider`: Cloud, Vision-fähig, viele Modelle
- `DeepSeekProvider`: Günstiger Text-Provider
- `LlmRouter`: Intelligentes Routing

### Clicky.Actions
- `ActionRunner`: UIA-InvokePattern + SendInput
- `WindowsInputSimulator`: Maus/Tastatur per SendInput
- `SafetyPolicy`: Blockiert riskante Aktionen

### Clicky.Overlay
- `OverlayService`: Transparentes WPF-Fenster
- **Win32 Flags**: WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE
- **Click-through**: Blockiert keine Nutzereingaben
- `ScreenshotService`: Fenster/Monitor-Capture

### Clicky.Voice
- `VoiceCaptureService`: Push-to-Talk, Stille-Erkennung
- `WhisperLocalProvider`: whisper.cpp lokal
- `WhisperCloudProvider`: OpenAI Whisper API

### Clicky.App.Wpf
- Tray-Icon mit Kontextmenü
- Globaler Hotkey (Strg+Alt+C konfigurierbar)
- Unsichtbares Hauptfenster

## Konfiguration (appsettings.json)

```json
{
  "llm": {
    "defaultTextProvider": "ollama",
    "fallbackTextProvider": "deepseek",
    "visionProvider": "openrouter",
    "preferLocal": true,
    "allowCloudVision": false,
    "ollama": {
      "baseUrl": "http://localhost:11434",
      "model": "llama3.1"
    },
    "openrouter": {
      "model": "openai/gpt-4o-mini",
      "apiKeyEnv": "OPENROUTER_API_KEY"
    },
    "deepseek": {
      "model": "deepseek-chat",
      "apiKeyEnv": "DEEPSEEK_API_KEY"
    }
  },
  "uiExplorer": {
    "maxElements": 60,
    "includeEditValues": false,
    "captureTimeoutMs": 1200
  },
  "overlay": {
    "labelSize": 22,
    "screenshotMode": "FocusedWindow",
    "hideAfterCapture": true
  },
  "actions": {
    "preferUiaInvoke": true,
    "requireConfirmationBelowConfidence": 0.7,
    "denyElevatedTargetsWhenNotElevated": true,
    "restoreMousePosition": true,
    "restoreMouseDelayMs": 80
  }
}
```

## Build auf Windows

```bash
cd src-csharp
dotnet restore
dotnet build
dotnet run --project Clicky.App.Wpf
```

### NuGet-Pakete (hinzufügen in .csproj)

```xml
<!-- Clicky.Voice.csproj -->
<PackageReference Include="NAudio" Version="2.2.1" />

<!-- Clicky.Overlay.csproj -->
<PackageReference Include="System.Drawing.Common" Version="8.0.0" />

<!-- Clicky.App.Wpf.csproj -->
<PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Logging" Version="8.0.0" />
```

## Test-Szenarien

### 1. Notepad (einfach, native Win32)
- Erwartung: UIA findet Menüpunkte, Edit-Feld
- Pfad: Text-only, lokal

### 2. Chrome (Chromium, schlechte UIA)
- Erwartung: QualityAnalyzer erkennt niedrige semanticDensity
- Pfad: Vision-Fallback mit Overlay

### 3. VS Code (Electron)
- Erwartung: ProcessName "code" → schneller Vision-Fallback
- Pfad: Vision mit Overlay-IDs

### 4. Zoom Meeting (native App mit Icons)
- Erwartung: Mute-Button mit Name erkannt
- Pfad: Text-only, Klick auf e001

## Häufige Probleme

### UIA findet keine Elemente
- Ursache: Custom-rendered UI, Canvas, Game
- Lösung: Vision-Fallback wird automatisch gewählt

### Klick trifft falsche Stelle
- Ursache: DPI-Skalierung nicht berücksichtigt
- Lösung: Per-Monitor-DPI-Awareness implementieren

### Input Injection blockiert
- Ursache: Ziel-App elevated (Admin), Clicky nicht
- Lösung: Clicky als Admin starten oder Aktion ablehnen

### Ollama antwortet nicht
- Ursache: Ollama läuft nicht
- Lösung: `ollama serve` starten, Modell pullen (`ollama pull llama3.1`)

## Nächste Schritte

1. **Windows-System**: Win32-APIs implementieren
2. **NAudio**: Voice-Capture funktionsfähig machen
3. **Screenshots**: GDI+ oder Windows.Graphics.Capture
4. **Testing**: End-to-End mit echten Apps
5. **Logging**: Debug-Modus mit Replay
