namespace AndroMind.Models;

/// <summary>
/// Represents a chat message in the UI.
/// </summary>
public class ChatMessage
{
    public string Content { get; set; } = string.Empty;
    public bool IsFromUser { get; set; }
    public ChatMessageType Type { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

/// <summary>
/// Types of chat messages.
/// </summary>
public enum ChatMessageType
{
    Text,
    System,
    Error,
    Warning,
    Success
}