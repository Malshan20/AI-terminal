using AiTerminalDashboard.Models;

namespace AiTerminalDashboard.Services;

/// <summary>
/// Manages conversation history and session statistics.
/// Injected as a singleton so state persists across the entire session.
/// </summary>
public class SessionService
{
    private readonly List<ChatMessage> _messages = [];
    public  readonly SessionStats      Stats     = new();

    /// <summary>All messages in the current session (read-only).</summary>
    public IReadOnlyList<ChatMessage> Messages => _messages.AsReadOnly();

    /// <summary>Adds a message and updates session stats.</summary>
    public void AddMessage(string role, string content)
    {
        _messages.Add(new ChatMessage
        {
            Role      = role,
            Content   = content,
            Timestamp = DateTime.Now
        });

        Stats.MessageCount++;

        // Rough token estimate: ~4 chars per token
        Stats.TokensUsed += content.Length / 4;
    }

    /// <summary>Returns the last N user messages for the sidebar history display.</summary>
    public IEnumerable<string> GetRecentUserMessages(int count = 10) =>
        _messages
            .Where(m => m.IsUser)
            .TakeLast(count)
            .Select(m => m.Content.Length > 26
                ? m.Content[..23] + "..."
                : m.Content);

    /// <summary>Clears the conversation history (keeps stats).</summary>
    public void ClearHistory() => _messages.Clear();

    /// <summary>Returns messages formatted for the AI context window.</summary>
    public IReadOnlyList<ChatMessage> GetContextMessages() => _messages.AsReadOnly();
}
