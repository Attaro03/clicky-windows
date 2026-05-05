namespace Clicky.Llm;

/// <summary>
/// Exception für LLM-Provider-Fehler
/// </summary>
public sealed class LlmException : Exception
{
    public LlmException(string message) : base(message) { }
    public LlmException(string message, Exception inner) : base(message, inner) { }
};
