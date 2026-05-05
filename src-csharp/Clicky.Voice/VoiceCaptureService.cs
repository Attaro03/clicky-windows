namespace Clicky.Voice;

/// <summary>
/// Service für Audioaufnahme über Mikrofon.
/// Unterstützt Push-to-Talk und Stille-Erkennung.
/// </summary>
public sealed class VoiceCaptureService : IVoiceCaptureService, IDisposable
{
    private readonly object _lock = new();
    private bool _isRecording;

    public async Task<AudioCapture> CaptureUntilSilenceAsync(
        VoiceCaptureOptions options,
        CancellationToken cancellationToken = default)
    {
        await Task.Yield();

        // TODO: NAudio-Implementierung für Windows
        // 1. Default-Mikrofon ermitteln
        // 2. WASAPI oder DirectSound Recording starten
        // 3. 16 kHz mono PCM aufnehmen
        // 4. Stille-Erkennung (VAD) oder manuelles Stoppen
        // 5. WAV/PCM zurückgeben

        throw new NotImplementedException("Voice-Capture erfordert NAudio auf Windows.");
    }

    public async Task<AudioCapture> CaptureFixedDurationAsync(
        TimeSpan duration,
        CancellationToken cancellationToken = default)
    {
        await Task.Yield();

        // TODO: Aufnahme fester Dauer
        throw new NotImplementedException("Erfordert NAudio-Implementierung auf Windows.");
    }

    public void StopRecording()
    {
        lock (_lock)
        {
            _isRecording = false;
        }
    }

    public void Dispose()
    {
        StopRecording();
    }
}

/// <summary>
/// Optionen für die Sprachaufnahme
/// </summary>
public sealed record VoiceCaptureOptions
{
    public TimeSpan MaxDuration { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan SilenceTimeout { get; init; } = TimeSpan.FromMilliseconds(1500);
    public int SampleRate { get; init; } = 16000;
    public int Channels { get; init; } = 1;
    public float SilenceThreshold { get; init; } = 0.03f;
};

/// <summary>
/// Aufgenommenes Audio
/// </summary>
public sealed record AudioCapture
{
    public required byte[] PcmData { get; init; }
    public required int SampleRate { get; init; }
    public required int Channels { get; init; }
    public required int BitsPerSample { get; init; }
    public required TimeSpan Duration { get; init; }
};
