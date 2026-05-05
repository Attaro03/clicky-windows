namespace Clicky.Voice;

/// <summary>
/// Speech-to-Text Provider für Whisper (lokal via whisper.cpp).
/// </summary>
public sealed class WhisperLocalProvider : ISpeechToTextProvider, IDisposable
{
    private readonly string _modelPath;
    private readonly string _whisperCppPath;

    public string Name => "Whisper.Local";

    public WhisperLocalProvider(string modelPath, string whisperCppPath = "whisper-cpp")
    {
        _modelPath = modelPath;
        _whisperCppPath = whisperCppPath;
    }

    public async Task<SpeechToTextResult> TranscribeAsync(AudioCapture audio, CancellationToken cancellationToken = default)
    {
        await Task.Yield();

        // TODO: whisper.cpp CLI oder native Bindings aufrufen
        // 1. PCM-Daten in temporäre WAV-Datei schreiben
        // 2. whisper-cpp main.exe aufrufen
        // 3. Output parsen
        throw new NotImplementedException("Erfordert whisper.cpp auf Windows.");
    }

    public void Dispose() { }
}

/// <summary>
/// Speech-to-Text Provider für OpenAI Whisper API (Cloud).
/// </summary>
public sealed class WhisperCloudProvider : ISpeechToTextProvider, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public string Name => "Whisper.Cloud";

    public WhisperCloudProvider(string apiKey)
    {
        _apiKey = apiKey;
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task<SpeechToTextResult> TranscribeAsync(AudioCapture audio, CancellationToken cancellationToken = default)
    {
        // PCM zu WAV konvertieren
        var wavBytes = ConvertPcmToWav(audio.PcmData, audio.SampleRate, audio.Channels, audio.BitsPerSample);

        using var content = new MultipartFormDataContent();
        using var audioContent = new ByteArrayContent(wavBytes);
        audioContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
        
        content.Add(audioContent, "file", "audio.wav");
        content.Add(new StringContent("whisper-1"), "model");

        var response = await _httpClient.PostAsync("https://api.openai.com/v1/audio/transcriptions", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new SpeechToTextException($"Whisper API error: {response.StatusCode} - {error}");
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var text = doc.RootElement.GetProperty("text").GetString() ?? "";

        return new SpeechToTextResult
        {
            Text = text,
            Confidence = 1.0, // OpenAI liefert keine Confidence
            Language = null
        };
    }

    private static byte[] ConvertPcmToWav(byte[] pcmData, int sampleRate, int channels, int bitsPerSample)
    {
        // TODO: WAV-Header erstellen
        throw new NotImplementedException("WAV-Konversion implementieren.");
    }

    public void Dispose() => _httpClient.Dispose();
}

/// <summary>
/// Exception für Speech-to-Text-Fehler
/// </summary>
public sealed class SpeechToTextException : Exception
{
    public SpeechToTextException(string message) : base(message) { }
    public SpeechToTextException(string message, Exception inner) : base(message, inner) { }
};
