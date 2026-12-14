namespace Clox.AI.Gemini;

public sealed class GeminiOptions
{
    public const string SectionName = "AI:Gemini";

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-4-hydrogen";
    public string ThinkingLevel { get; set; } = "LOW";
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
}