using Spectre.Console;
using AiTerminalDashboard.Core;
using Microsoft.Extensions.Options;
using AiTerminalDashboard.Models;

namespace AiTerminalDashboard.Utilities;

/// <summary>
/// Renders text with a typewriter-style character-by-character animation.
/// Makes AI responses feel alive and immersive rather than instant dumps.
/// </summary>
public class TypingAnimator
{
    private readonly int _delayMs;

    public TypingAnimator(IOptions<DashboardSettings> settings)
    {
        _delayMs = settings.Value.TypingSpeedMs;
    }

    /// <summary>
    /// Types out plain text character by character at the configured speed.
    /// </summary>
    public async Task TypeTextAsync(string text, Color? color = null, CancellationToken ct = default)
    {
        var styleColor = color ?? Theme.AiMessage;

        foreach (char c in text)
        {
            if (ct.IsCancellationRequested) break;

            AnsiConsole.Write(new Text(c.ToString(), new Style(styleColor)));

            // Vary the delay slightly for a more organic feel
            int delay = c == '.' || c == '!' || c == '?' || c == ','
                ? _delayMs * 4   // Pause longer at punctuation
                : _delayMs;

            await Task.Delay(delay, ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Types out a full line and moves to a new line afterward.
    /// </summary>
    public async Task TypeLineAsync(string text, Color? color = null, CancellationToken ct = default)
    {
        await TypeTextAsync(text, color, ct);
        AnsiConsole.WriteLine();
    }

    /// <summary>
    /// Types instantly (no animation) - used for commands and non-AI output.
    /// </summary>
    public static void TypeInstant(string text, Color? color = null)
    {
        var styleColor = color ?? Theme.AiMessage;
        AnsiConsole.Write(new Text(text, new Style(styleColor)));
    }

    /// <summary>
    /// Renders an AI response with smart detection of code blocks, lists, etc.
    /// Different sections are rendered with appropriate formatting and speed.
    /// </summary>
    public async Task RenderAiResponseAsync(string response, CancellationToken ct = default)
    {
        AnsiConsole.WriteLine();

        // Print the AI label
        AnsiConsole.Write(new Text("  DEV", new Style(Theme.Primary, decoration: Decoration.Bold)));
        AnsiConsole.Write(new Text(" › ", new Style(Theme.Muted)));
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();

        // Parse and render response segments
        var segments = ResponseParser.Parse(response);

        foreach (var segment in segments)
        {
            if (ct.IsCancellationRequested) break;
            await RenderSegmentAsync(segment, ct);
        }

        AnsiConsole.WriteLine();
    }

    private async Task RenderSegmentAsync(ResponseSegment segment, CancellationToken ct)
    {
        switch (segment.Type)
        {
            case SegmentType.Text:
                await TypeTextWithPrefixAsync("  ", segment.Content, Theme.AiMessage, ct);
                break;

            case SegmentType.Code:
                RenderCodeBlock(segment.Content, segment.Language ?? "");
                await Task.Delay(50, ct); // Brief pause after code
                break;

            case SegmentType.ListItem:
                AnsiConsole.Write(new Text("  ", new Style(Theme.Muted)));
                AnsiConsole.Write(new Text("❯ ", new Style(Theme.Primary)));
                await TypeTextAsync(segment.Content.TrimStart('-', ' '), Theme.AiMessage, ct);
                AnsiConsole.WriteLine();
                await Task.Delay(30, ct);
                break;

            case SegmentType.Heading:
                AnsiConsole.WriteLine();
                AnsiConsole.Write(new Text("  "));
                AnsiConsole.Write(new Markup($"[bold cyan1]{Markup.Escape(segment.Content.TrimStart('#', ' '))}[/]"));
                AnsiConsole.WriteLine();
                await Task.Delay(100, ct);
                break;
        }
    }

    private async Task TypeTextWithPrefixAsync(string prefix, string text, Color color, CancellationToken ct)
    {
        // Word-wrap at ~80 chars for readability, indenting continuation lines
        var words = text.Split(' ');
        var line  = prefix;
        AnsiConsole.Write(new Text(prefix));

        foreach (var word in words)
        {
            if (ct.IsCancellationRequested) break;

            if (line.Length + word.Length > 80 && line.Trim().Length > 0)
            {
                AnsiConsole.WriteLine();
                line = prefix;
                AnsiConsole.Write(new Text(prefix));
            }

            await TypeTextAsync(word + " ", color, ct);
            line += word + " ";
        }
        AnsiConsole.WriteLine();
    }

    private static void RenderCodeBlock(string code, string language)
    {
        // Build a visually distinct code panel
        var lang    = string.IsNullOrEmpty(language) ? "code" : language.ToLower();
        var header  = $" {lang} ";

        AnsiConsole.WriteLine();

        // Top border with language label
        var panel = new Panel(new Markup($"[grey85]{Markup.Escape(code.Trim())}[/]"))
        {
            Header      = new PanelHeader(header, Justify.Left),
            Border      = BoxBorder.Rounded,
            BorderStyle = new Style(Theme.Secondary),
            Padding     = new Padding(1, 0)
        };

        AnsiConsole.Write(panel);
        AnsiConsole.WriteLine();
    }
}

/// <summary>
/// Represents a parsed segment of an AI response.
/// </summary>
public class ResponseSegment
{
    public SegmentType Type     { get; set; }
    public string      Content  { get; set; } = string.Empty;
    public string?     Language { get; set; }
}

public enum SegmentType
{
    Text,
    Code,
    ListItem,
    Heading
}

/// <summary>
/// Parses raw AI response text into typed segments for rich rendering.
/// Handles markdown-style code blocks, lists, and headings.
/// </summary>
public static class ResponseParser
{
    public static List<ResponseSegment> Parse(string response)
    {
        var segments = new List<ResponseSegment>();
        var lines    = response.Split('\n');
        var i        = 0;

        while (i < lines.Length)
        {
            var line = lines[i];

            // Detect fenced code block: ```language
            if (line.TrimStart().StartsWith("```"))
            {
                var lang = line.TrimStart().TrimStart('`').Trim();
                var code = new System.Text.StringBuilder();
                i++;

                while (i < lines.Length && !lines[i].TrimStart().StartsWith("```"))
                {
                    code.AppendLine(lines[i]);
                    i++;
                }

                segments.Add(new ResponseSegment
                {
                    Type     = SegmentType.Code,
                    Content  = code.ToString(),
                    Language = string.IsNullOrEmpty(lang) ? "code" : lang
                });
            }
            // Detect markdown heading: ## Title
            else if (line.StartsWith('#'))
            {
                segments.Add(new ResponseSegment
                {
                    Type    = SegmentType.Heading,
                    Content = line
                });
            }
            // Detect list item: - item or * item
            else if (line.TrimStart().StartsWith("- ") || line.TrimStart().StartsWith("* "))
            {
                segments.Add(new ResponseSegment
                {
                    Type    = SegmentType.ListItem,
                    Content = line
                });
            }
            // Regular text
            else if (!string.IsNullOrWhiteSpace(line))
            {
                segments.Add(new ResponseSegment
                {
                    Type    = SegmentType.Text,
                    Content = line + " "
                });
            }

            i++;
        }

        return segments;
    }
}
