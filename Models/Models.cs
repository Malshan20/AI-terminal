namespace AiTerminalDashboard.Models;

/// <summary>
/// Strongly-typed configuration for Groq API settings.
/// Bound from appsettings.json -> "Groq" section.
/// </summary>
public class GroqSettings
{
    public string ApiKey         { get; set; } = string.Empty;
    public string BaseUrl        { get; set; } = "https://api.groq.com/openai/v1";
    public string Model          { get; set; } = "llama-3.3-70b-versatile";
    public int    MaxTokens      { get; set; } = 2048;
    public double Temperature    { get; set; } = 0.7;
    public int    TimeoutSeconds { get; set; } = 30;
    public int    MaxRetries     { get; set; } = 3;
}

/// <summary>
/// Strongly-typed configuration for Dashboard UI settings.
/// Bound from appsettings.json -> "Dashboard" section.
/// </summary>
public class DashboardSettings
{
    public string AppName               { get; set; } = "AI TERMINAL DASHBOARD";
    public string Version               { get; set; } = "1.0.0";
    public int    TypingSpeedMs         { get; set; } = 8;
    public bool   ShowStartupAnimation  { get; set; } = true;
    public int    SidebarWidth          { get; set; } = 28;
    public int    MaxHistoryItems       { get; set; } = 10;
}

/// <summary>
/// Represents a single message in the conversation.
/// </summary>
public class ChatMessage
{
    public string   Role      { get; set; } = string.Empty; // "user" or "assistant"
    public string   Content   { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;

    public bool IsUser      => Role == "user";
    public bool IsAssistant => Role == "assistant";
}

/// <summary>
/// Session statistics tracked throughout the lifetime of the dashboard.
/// </summary>
public class SessionStats
{
    public string   SessionId    { get; init; } = GenerateSessionId();
    public DateTime StartTime    { get; init; } = DateTime.Now;
    public int      MessageCount { get; set;  } = 0;
    public int      TokensUsed   { get; set;  } = 0;

    public TimeSpan Elapsed => DateTime.Now - StartTime;

    public string ElapsedFormatted =>
        Elapsed.TotalHours >= 1
            ? $"{(int)Elapsed.TotalHours}h {Elapsed.Minutes}m"
            : $"{Elapsed.Minutes}m {Elapsed.Seconds}s";

    private static string GenerateSessionId()
    {
        // Generate a short, memorable hex session ID
        return Random.Shared.Next(0x100000, 0xFFFFFF).ToString("X6");
    }
}

/// <summary>
/// Wrapper for Groq API request payload (OpenAI-compatible format).
/// </summary>
public class GroqRequest
{
    public string Model       { get; set; } = string.Empty;
    public int    MaxTokens   { get; set; } = 2048;
    public double Temperature { get; set; } = 0.7;
    public List<GroqMessage> Messages { get; set; } = [];
}

public class GroqMessage
{
    public string Role    { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// Wrapper for Groq API response payload.
/// </summary>
public class GroqResponse
{
    public string?            Id      { get; set; }
    public string?            Model   { get; set; }
    public GroqChoice[]?      Choices { get; set; }
    public GroqUsage?         Usage   { get; set; }
}

public class GroqChoice
{
    public GroqResponseMessage? Message { get; set; }
    public string?              FinishReason { get; set; }
}

public class GroqResponseMessage
{
    public string? Role    { get; set; }
    public string? Content { get; set; }
}

public class GroqUsage
{
    public int PromptTokens     { get; set; }
    public int CompletionTokens { get; set; }
    public int TotalTokens      { get; set; }
}
