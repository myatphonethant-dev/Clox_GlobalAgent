using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Clox.Core.AI;
using Microsoft.Extensions.Options;

namespace Clox.AI.Gemini;

public sealed class GeminiAiProvider(
    HttpClient httpClient,
    IOptions<GeminiOptions> options) : IAiProvider
{
    private readonly GeminiOptions _options = options.Value;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string ProviderName => "Gemini";

    public async Task<ChatResponse> GenerateAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateApiKey();

        var url = $"{_options.BaseUrl}/models/{_options.Model}:generateContent?key={_options.ApiKey}";
        var payload = BuildPayload(request);

        using var response = await httpClient.PostAsJsonAsync(url, payload, JsonOptions, cancellationToken);
        await EnsureSuccessOrThrowAsync(response, cancellationToken);

        var result = await response.Content.ReadFromJsonAsync<GeminiGenerateResponse>(JsonOptions, cancellationToken);
        var text = ExtractText(result);

        return new ChatResponse(text, ProviderName, _options.Model);
    }

    public async IAsyncEnumerable<string> StreamAsync(
        ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ValidateApiKey();

        var url = $"{_options.BaseUrl}/models/{_options.Model}:streamGenerateContent?alt=sse&key={_options.ApiKey}";
        var payload = BuildPayload(request);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(payload, JsonOptions),
                Encoding.UTF8,
                "application/json")
        };

        using var response = await httpClient.SendAsync(
            httpRequest,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        await EnsureSuccessOrThrowAsync(response, cancellationToken);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.Ordinal))
                continue;

            var json = line["data:".Length..].Trim();
            if (json == "[DONE]")
                yield break;

            var chunk = JsonSerializer.Deserialize<GeminiGenerateResponse>(json, JsonOptions);
            var text = ExtractText(chunk);

            if (!string.IsNullOrEmpty(text))
                yield return text;
        }
    }

    private void ValidateApiKey()
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException(
                "Gemini API key is missing. Configure it via 'dotnet user-secrets set \"AI:Gemini:ApiKey\" \"YOUR_KEY\"'.");
    }

    private object BuildPayload(ChatRequest request)
    {
        var contents = request.Messages.Select(m => new
        {
            role = m.Role == ChatRole.Assistant ? "model" : "user",
            parts = new[] { new { text = m.Content } }
        });

        object? systemInstruction = string.IsNullOrWhiteSpace(request.SystemInstruction)
            ? null
            : new { parts = new[] { new { text = request.SystemInstruction } } };

        var thinkingLevel = string.IsNullOrWhiteSpace(request.ThinkingLevel)
            ? _options.ThinkingLevel
            : request.ThinkingLevel;

        return new
        {
            systemInstruction,
            contents,
            generationConfig = new
            {
                maxOutputTokens = request.MaxOutputTokens,
                thinkingConfig = new
                {
                    thinkingLevel = thinkingLevel.ToUpperInvariant()
                }
            }
        };
    }

    private static string ExtractText(GeminiGenerateResponse? response) =>
        response?.Candidates?.FirstOrDefault()?.Content?.Parts?
            .Where(p => !p.Thought.GetValueOrDefault())
            .Select(p => p.Text)
            .FirstOrDefault(t => !string.IsNullOrEmpty(t)) ?? string.Empty;

    private static async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var errorBody = await response.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException(
            $"Gemini API error ({(int)response.StatusCode} {response.ReasonPhrase}): {errorBody}");
    }

    private sealed record GeminiGenerateResponse(List<GeminiCandidate>? Candidates);
    private sealed record GeminiCandidate(GeminiContent? Content);
    private sealed record GeminiContent(List<GeminiPart>? Parts);
    private sealed record GeminiPart(string? Text, bool? Thought = null);
}