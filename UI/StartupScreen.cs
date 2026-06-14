using Spectre.Console;
using AiTerminalDashboard.Core;
using AiTerminalDashboard.Models;
using Microsoft.Extensions.Options;

namespace AiTerminalDashboard.UI;

/// <summary>
/// Renders the startup screen: ASCII logo + animated initialization sequence.
/// This is the first thing users see - make it impressive!
/// </summary>
public class StartupScreen
{
    private readonly DashboardSettings _settings;

    // The DEV ASCII art logo
    private const string Logo = @"
██████╗ ███████╗██╗   ██╗
██╔══██╗██╔════╝██║   ██║
██║  ██║█████╗  ██║   ██║
██║  ██║██╔══╝  ╚██╗ ██╔╝
██████╔╝███████╗ ╚████╔╝ 
╚═════╝ ╚══════╝  ╚═══╝  ";

    public StartupScreen(IOptions<DashboardSettings> settings)
    {
        _settings = settings.Value;
    }

    /// <summary>
    /// Plays the full startup sequence. This runs once at application launch.
    /// </summary>
    public async Task PlayAsync(CancellationToken ct = default)
    {
        if (!_settings.ShowStartupAnimation)
        {
            RenderQuietStart();
            return;
        }

        AnsiConsole.Clear();
        await Task.Delay(200, ct);

        // ── Phase 1: Render the ASCII logo ────────────────────────────────────
        await RenderLogoAsync(ct);
        await Task.Delay(400, ct);

        // ── Phase 2: Subtitle and tagline ─────────────────────────────────────
        AnsiConsole.WriteLine();
        CenterMarkup($"[bold cyan1]{Markup.Escape(_settings.AppName)}[/]");
        await Task.Delay(200, ct);
        CenterMarkup("[grey46]powered by Groq · built with Spectre.Console[/]");
        AnsiConsole.WriteLine();
        await Task.Delay(300, ct);

        // ── Phase 3: System initialization messages ───────────────────────────
        await RunInitSequenceAsync(ct);

        await Task.Delay(500, ct);
        AnsiConsole.Clear();
    }

    private async Task RenderLogoAsync(CancellationToken ct)
    {
        var lines = Logo.Split('\n');

        foreach (var line in lines)
        {
            if (ct.IsCancellationRequested) break;
            if (string.IsNullOrEmpty(line)) { AnsiConsole.WriteLine(); continue; }

            // Center each line manually by measuring terminal width
            var padding = Math.Max(0, (Console.WindowWidth - line.Length) / 2);
            AnsiConsole.Write(new Text(new string(' ', padding)));
            AnsiConsole.Write(new Markup($"[bold cyan1]{Markup.Escape(line)}[/]"));
            AnsiConsole.WriteLine();
            await Task.Delay(40, ct);
        }
    }

    private async Task RunInitSequenceAsync(CancellationToken ct)
    {
        // Initialization steps with spinner, then checkmark
        var steps = new[]
        {
            ("Initializing runtime environment",  80),
            ("Loading configuration modules",     60),
            ("Connecting to Groq AI endpoint",   120),
            ("Calibrating neural interface",      80),
            ("Preparing terminal renderer",       60),
            ("Mounting command subsystems",       70),
            ("All systems nominal",               40),
        };

        foreach (var (message, delay) in steps)
        {
            if (ct.IsCancellationRequested) break;

            // Render a spinning progress line
            await AnsiConsole
                .Status()
                .SpinnerStyle(new Style(Theme.Primary))
                .Spinner(Theme.LoadingSpinner)
                .StartAsync(
                    $"[grey46]{message}...[/]",
                    async ctx =>
                    {
                        await Task.Delay(delay, ct);
                    });

            // Print the "done" checkmark after spinner completes
            AnsiConsole.MarkupLine($"  [green]✓[/] [grey85]{Markup.Escape(message)}[/]");
        }

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("  [bold green]▶ READY[/]");
        AnsiConsole.WriteLine();
        await Task.Delay(600, ct);
    }

    private static void RenderQuietStart()
    {
        AnsiConsole.Clear();
        AnsiConsole.MarkupLine("[bold cyan1]AI Terminal Dashboard[/] [grey46]starting...[/]");
    }

    private static void CenterMarkup(string markup)
    {
        // Simple centering: print spaces to offset from left
        AnsiConsole.Write(new Text("  "));
        AnsiConsole.MarkupLine(markup);
    }
}
