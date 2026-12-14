namespace Clox.Core.AI;

public interface IAiProvider
{
    string ProviderName { get; }

    Task<ChatResponse> GenerateAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<string> StreamAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);
}