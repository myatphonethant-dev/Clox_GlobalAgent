namespace Clox.Core.AI;

public enum ChatRole
{
    User,
    Assistant
}

public sealed record ChatMessage(ChatRole Role, string Content);