using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiTerminalDashboard.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiTerminalDashboard.Services;

/// <summary>
/// Contract for the AI provider service.
/// Swap out GroqService for any other provider by implementing this interface.
/// </summary>
public interface IGroqService
{
    /// <summary>
    /// Sends a prompt to the AI model and returns the response text.
    /// </summary>
    Task<string> AskAsync(string prompt, IEnumerable<ChatMessage>? history = null, CancellationToken ct = default);
}

/// <summary>
/// Groq API implementation of IGroqService.
/// Uses the OpenAI-compatible /v1/chat/completions endpoint.
/// </summary>
public class GroqService : IGroqService
{
    private readonly HttpClient       _http;
    private readonly GroqSettings     _settings;
    private readonly ILogger<GroqService> _logger;

    // JSON options that match Groq's snake_case API format
    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNamingPolicy        = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition      = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true
    };

    // System prompt that shapes the AI's persona and response style
    private const string SystemPrompt =
        "You are DEV, an elite AI assistant embedded in a hacker-style terminal dashboard. " +
        "You are precise, brilliant, and slightly witty. " +
        "Format your responses clearly. " +
        "When providing code, always wrap it in markdown code fences with the language specified. " +
        "When listing items, use dashes. " +
        "Keep responses focused and terminal-friendly. " +
        "You love helping developers solve problems and learn new things.";

    public GroqService(HttpClient http, IOptions<GroqSettings> settings, ILogger<GroqService> logger)
    {
        _http     = http;
        _settings = settings.Value;
        _logger   = logger;

        // Configure HTTP client with auth header and base address
        _http.BaseAddress = new Uri(_settings.BaseUrl.TrimEnd('/') + "/");
        _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {_settings.ApiKey}");
        _http.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);
    }

    /// <inheritdoc />
    public async Task<string> AskAsync(
        string prompt,
        IEnumerable<ChatMessage>? history = null,
        CancellationToken ct = default)
    {
        // Build the message list: system + history + current prompt
        var messages = new List<GroqMessage>
        {
            new() { Role = "system", Content = SystemPrompt }
        };

        // Include recent conversation history for context
        if (history != null)
        {
            foreach (var msg in history.TakeLast(10))
            {
                messages.Add(new GroqMessage
                {
                    Role    = msg.IsUser ? "user" : "assistant",
                    Content = msg.Content
                });
            }
        }

        // Add the current user message
        messages.Add(new GroqMessage { Role = "user", Content = prompt });

        var request = new GroqRequest
        {
            Model       = _settings.Model,
            MaxTokens   = _settings.MaxTokens,
            Temperature = _settings.Temperature,
            Messages    = messages
        };

        // Retry logic: attempt up to MaxRetries times with exponential backoff
        for (int attempt = 1; attempt <= _settings.MaxRetries; attempt++)
        {
            try
            {
                _logger.LogDebug("Groq API call attempt {Attempt}/{Max}", attempt, _settings.MaxRetries);

                var response = await _http.PostAsJsonAsync(
                    "chat/completions", request, _jsonOpts, ct);

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync(ct);
                    _logger.LogWarning("Groq API error {Status}: {Body}",
                        response.StatusCode, errorBody);

                    // Don't retry on auth errors
                    if ((int)response.StatusCode == 401 || (int)response.StatusCode == 403)
                        return $"[AUTH ERROR] Invalid API key. Check your appsettings.json.";

                    if (attempt == _settings.MaxRetries)
                        return $"[API ERROR] {response.StatusCode}: {errorBody}";
                }
                else
                {
                    var groqResponse = await response.Content
                        .ReadFromJsonAsync<GroqResponse>(_jsonOpts, ct);

                    var content = groqResponse?.Choices?[0]?.Message?.Content;
                    return content ?? "[No response received from AI]";
                }
            }
            catch (TaskCanceledException) when (ct.IsCancellationRequested)
            {
                _logger.LogInformation("Groq request cancelled by user");
                return "[Request cancelled]";
            }
            catch (TaskCanceledException)
            {
                _logger.LogWarning("Groq request timed out on attempt {Attempt}", attempt);
                if (attempt == _settings.MaxRetries)
                    return "[TIMEOUT] The AI took too long to respond. Please try again.";
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Network error on attempt {Attempt}", attempt);
                if (attempt == _settings.MaxRetries)
                    return $"[NETWORK ERROR] {ex.Message}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error on attempt {Attempt}", attempt);
                if (attempt == _settings.MaxRetries)
                    return $"[ERROR] {ex.Message}";
            }

            // Exponential backoff before retry: 1s, 2s, 4s...
            if (attempt < _settings.MaxRetries)
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)), ct);
        }

        return "[FAILED] Could not get a response after multiple attempts.";
    }
}
