namespace Clox.Core.AI;

public sealed record ChatRequest(
    IReadOnlyList<ChatMessage> Messages,
    string? SystemInstruction = null,
    string ThinkingLevel = "LOW",
    int MaxOutputTokens = 4096);

public sealed record ChatResponse(
    string Content,
    string ProviderName,
    string Model);