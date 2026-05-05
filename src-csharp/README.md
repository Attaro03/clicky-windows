# Clicky.Windows - C# Portierung

Eine Windows-native Implementierung von Clicky/HeyClicky als C#/.NET 8 WPF-Anwendung.

## Architektur

Die Anwendung folgt einem **UIA-First Ansatz**: Zuerst wird der Desktopzustand lokal per UI Automation textlich erfasst, erst bei Bedarf kommt ein Vision-Fallback zum Einsatz.

### Module

```
Clicky.Windows.App
 ├─ Shell / Tray / Hotkeys (WPF)
 ├─ Voice Input (NAudio + Whisper)
 ├─ UIExplorer (UI Automation)
 ├─ UI Context Quality Analyzer (Chromium-Erkennung)
 ├─ Visual Overlay + Screenshot (Win32 Click-Through)
 ├─ Prompt Engine (Token-optimiert)
 ├─ LLM / STT Routing (Multi-Backend)
 └─ Action Runner + Safety Policy
```

### Projektstruktur

```
src-csharp/
 ├─ Clicky.App.Wpf/          # Hauptanwendung, Tray, Hotkeys
 ├─ Clicky.Core/             # Models, Configuration, Orchestration
 ├─ Clicky.UIAutomation/     # UI Explorer, Quality Analyzer
 ├─ Clicky.Overlay/          # Transparentes Overlay, Screenshot
 ├─ Clicky.Llm/              # Provider, PromptBuilder, ResponseParser
 ├─ Clicky.Actions/          # ActionRunner, SafetyPolicy, InputSimulator
 ├─ Clicky.Voice/            # VoiceCapture, SpeechToText
 └─ Clicky.Tests/            # Unit Tests
```

## Kernkonzepte

### 1. UI Context Quality Analyzer

Entscheidet automatisch, ob UI Automation brauchbar ist oder sofort auf Vision-Fallback umgeschaltet werden muss:

- **Giant Pane Detection**: Ein riesiges Pane >85% der Fensterfläche → Vision
- **Semantic Density**: <25% Elemente mit Name/AutomationId/HelpText → Vision
- **Chromium/Electron-Erkennung**: Bekannte Prozesse + schlechter UIA-Baum → Vision
- **Zu wenig Elemente**: ≤3 interaktive Elemente → Vision

### 2. Win32 Click-Through Overlay

Das Overlay verwendet zwingend Win32-Flags für echtes Click-Through:

```csharp
WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
```

Damit werden Nutzereingaben nie blockiert und das Overlay erscheint nicht in Alt-Tab.

### 3. Multi-Step Actions mit Recapture

LLM kann Aktionspläne mit bis zu 5 Aktionen erstellen:

```json
{
  "actions": [
    { "action": "click", "id": "e005", "after": "continue" },
    { "action": "type", "id": "e006", "text": "Hallo", "after": "recapture" },
    { "action": "hotkey", "keys": ["ENTER"], "after": "stop" }
  ],
  "confidence": 0.88,
  "reason": "search_and_submit"
}
```

- `after="continue"`: Nächste Aktion im selben UI-Zustand
- `after="recapture"`: UI neu erfassen vor nächster Aktion
- `after="stop"`: Planung beenden

### 4. Kostenbremse & Routing

| Pfad | Provider | Use Case |
|------|----------|----------|
| Text-only (lokal) | Ollama | Privacy-Modus, einfache Aktionen |
| Text-only (Cloud) | DeepSeek | Günstige Cloud-Entscheidungen |
| Vision-Fallback | OpenRouter | Namenlose Icons, komplexe UIs |

### 5. Safety Policy

Blockiert riskante Aktionen:

- UAC/Admin-Dialoge → **Deny**
- Senden/Löschen/Zahlen → **RequireConfirmation**
- Niedrige Confidence (<0.5) → **RequireConfirmation**
- Passwörter/Kreditkarten → **RequireConfirmation**

## Workflow

```
User (Hotkey/Voice)
        ↓
Voice Capture (optional)
        ↓
UIExplorer: Fokussiertes Fenster erfassen
        ↓
Quality Analyzer: Bewertung
        ↓
┌───────────────────────────────┐
│ Usable?                       │
├───────────────┬───────────────┤
│ YES           │ NO            │
│ Text-Prompt   │ Overlay +     │
│ Ollama/DeepSeek│ Screenshot   │
│               │ OpenRouter    │
└───────────────┴───────────────┘
        ↓
LLM liefert ActionPlan JSON
        ↓
ResponseParser + Validation
        ↓
SafetyPolicy Check
        ↓
ActionRunner: Fokus → UIA Pattern → Input Injection
        ↓
Bei after="recapture": Neustart mit neuem UI-Kontext
```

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
  },
  "voice": {
    "defaultProvider": "whisper-local",
    "pushToTalk": true,
    "silenceThresholdMs": 1500,
    "sampleRate": 16000
  }
}
```

## Technische Leitplanken

1. **Text-Kontext vor Screenshot** – Spart Tokens und Kosten
2. **Screenshot nur bei fehlender Semantik** – Chromium-Fallback
3. **Nicht ganzer Desktop** – Nur fokussiertes Fenster cropen
4. **JSON-only LLM-Ausgabe** – Maschinenlesbar, validierbar
5. **Jede Entscheidung lokal validieren** – Schema-Check vor Ausführung
6. **UIA InvokePattern bevorzugen** – Robuster als Koordinatenklick
7. **Keine riskanten Aktionen ohne Bestätigung** – Safety First
8. **Keine Edit-Feld-Inhalte an Cloud** – Datenschutz
9. **DPI/Multi-Monitor sauber behandeln** – Per-Monitor-DPI-Awareness
10. **Click-through Overlay per Win32** – WS_EX_TRANSPARENT + WS_EX_LAYERED

## Build & Entwicklung

### Voraussetzungen

- .NET 8 SDK
- Windows 10/11 (für WPF/UI Automation)
- Optional: Ollama für lokalen LLM-Betrieb

### Build

```bash
dotnet build src-csharp/Clicky.Windows.sln
```

### Tests

```bash
dotnet test src-csharp/Clicky.Tests/Clicky.Tests.csproj
```

## MVP-Definition

Ein realistischer MVP umfasst:

- ✅ WPF-Tray-App mit globalem Hotkey
- ✅ UIExplorer für fokussierte Fenster (Button, Edit, MenuItem, etc.)
- ✅ UI Context Quality Analyzer mit Chromium-Erkennung
- ✅ Text-only LLM-Entscheidung (Ollama/DeepSeek)
- ✅ ActionRunner mit UIA InvokePattern + Input Injection
- ✅ SafetyPolicy mit Risikoerkennung
- 🔄 Overlay-Fallback für namenlose Icons (Phase 2)
- 🔄 Voice Input mit Whisper (Phase 2)

## Lizenz

Dieses Projekt orientiert sich am Konzept von [tekram/clicky-windows](https://github.com/tekram/clicky-windows), ist aber eine komplette Neuimplementierung in C#/.NET.
