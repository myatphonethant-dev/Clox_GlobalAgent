using System.Text;
using Clox.Core.AI;
using Microsoft.AspNetCore.Mvc;

namespace Clox.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ChatController(IAiProvider aiProvider) : ControllerBase
{
    public sealed record ChatPromptDto(string Prompt, string? SystemInstruction = null);

    [HttpPost]
    public async Task<ActionResult<ChatResponse>> SendAsync(
        [FromBody] ChatPromptDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Prompt))
            return BadRequest("Prompt is required.");

        var request = new ChatRequest(
            Messages: [new ChatMessage(ChatRole.User, dto.Prompt)],
            SystemInstruction: dto.SystemInstruction);

        var response = await aiProvider.GenerateAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("stream")]
    public async Task StreamAsync(
        [FromBody] ChatPromptDto dto,
        CancellationToken cancellationToken)
    {
        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";

        var request = new ChatRequest(
            Messages: [new ChatMessage(ChatRole.User, dto.Prompt)],
            SystemInstruction: dto.SystemInstruction);

        await foreach (var chunk in aiProvider.StreamAsync(request, cancellationToken))
        {
            var sseData = $"data: {chunk.Replace("\n", "\\n")}\n\n";
            await Response.Body.WriteAsync(Encoding.UTF8.GetBytes(sseData), cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }

        await Response.Body.WriteAsync(Encoding.UTF8.GetBytes("data: [DONE]\n\n"), cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}