using Spectre.Console;
using AiTerminalDashboard.Commands;
using AiTerminalDashboard.Core;
using AiTerminalDashboard.Models;
using AiTerminalDashboard.Services;
using AiTerminalDashboard.Utilities;
using Microsoft.Extensions.Options;

namespace AiTerminalDashboard.UI;

/// <summary>
/// The main Dashboard class. Orchestrates:
///   - Startup sequence
///   - Header / sidebar / input rendering
///   - Input handling loop (commands vs AI questions)
///   - AI call + typing animation
///
/// This is the heart of the application.
/// </summary>
public class Dashboard
{
    private readonly StartupScreen     _startup;
    private readonly HeaderRenderer    _header;
    private readonly SidebarRenderer   _sidebar;
    private readonly InputRenderer     _input;
    private readonly TypingAnimator    _animator;
    private readonly IGroqService      _groq;
    private readonly SessionService    _session;
    private readonly CommandRegistry   _commands;
    private readonly DashboardSettings _settings;
    private readonly GroqSettings      _groqSettings;

    public Dashboard(
        StartupScreen                startup,
        HeaderRenderer               header,
        SidebarRenderer              sidebar,
        InputRenderer                input,
        TypingAnimator               animator,
        IGroqService                 groq,
        SessionService               session,
        CommandRegistry              commands,
        IOptions<DashboardSettings>  settings,
        IOptions<GroqSettings>       groqSettings)
    {
        _startup      = startup;
        _header       = header;
        _sidebar      = sidebar;
        _input        = input;
        _animator     = animator;
        _groq         = groq;
        _session      = session;
        _commands     = commands;
        _settings     = settings.Value;
        _groqSettings = groqSettings.Value;
    }

    /// <summary>
    /// Entry point: play startup, then enter the main interaction loop.
    /// </summary>
    public async Task RunAsync(CancellationToken ct = default)
    {
        // ── Startup sequence ──────────────────────────────────────────────────
        await _startup.PlayAsync(ct);

        // ── Initial screen render ─────────────────────────────────────────────
        RenderFullScreen();

        // ── Welcome message ───────────────────────────────────────────────────
        await ShowWelcomeAsync(ct);

        // ── Main input/response loop ──────────────────────────────────────────
        while (!ct.IsCancellationRequested)
        {
            RenderSidebarInline();
            InputRenderer.RenderHint();

            var userInput = _input.ReadInput();

            if (userInput == null) continue;

            // ── Command path ──────────────────────────────────────────────────
            if (CommandRegistry.IsCommand(userInput))
            {
                var result = await _commands.HandleAsync(userInput, ct);

                // /exit returns ShouldContinue = false
                if (!result.ShouldContinue) break;
                continue;
            }

            // ── AI question path ──────────────────────────────────────────────
            InputRenderer.RenderUserMessage(userInput);
            _session.AddMessage("user", userInput);

            // Show spinner while waiting for API response
            var response = await InputRenderer.ShowThinkingAsync(
                () => _groq.AskAsync(userInput, _session.GetContextMessages(), ct));

            // Record the AI response in session history
            _session.AddMessage("assistant", response);

            // Render response with typing animation
            await _animator.RenderAiResponseAsync(response, ct);

            // Render a subtle divider between exchanges
            RenderExchangeDivider();
        }

        // ── Shutdown ──────────────────────────────────────────────────────────
        RenderShutdown();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // PRIVATE RENDERING HELPERS
    // ─────────────────────────────────────────────────────────────────────────

    private void RenderFullScreen()
    {
        AnsiConsole.Clear();
        _header.Render();
        AnsiConsole.WriteLine();
    }

    private void RenderSidebarInline()
    {
        // Only show sidebar if there's content (after first message)
        if (_session.Stats.MessageCount == 0) return;

        AnsiConsole.WriteLine();
        _sidebar.Render();
        AnsiConsole.WriteLine();
    }

    private async Task ShowWelcomeAsync(CancellationToken ct)
    {
        AnsiConsole.WriteLine();

        var panel = new Panel(
            new Markup(
                $"[bold cyan1]DEV Terminal is online.[/]\n\n" +
                $"[white]Ask me anything — code, architecture, debugging, concepts.[/]\n" +
                $"[grey46]Type [/][mediumpurple1]/help[/][grey46] to see all commands.\n" +
                $"Model: [/][cyan1]{Markup.Escape(_groqSettings.Model)}[/]  " +
                $"[grey46]Session: [/][mediumpurple1]{_session.Stats.SessionId}[/]"))
        {
            Header      = new PanelHeader(" ⚡ Welcome ", Justify.Left),
            Border      = BoxBorder.Rounded,
            BorderStyle = new Style(Theme.BorderColor),
            Padding     = new Padding(2, 1)
        };

        AnsiConsole.Write(panel);
        await Task.Delay(100, ct);
    }

    private static void RenderExchangeDivider()
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Rule() { Style = new Style(Color.Grey15) });
    }

    private static void RenderShutdown()
    {
        AnsiConsole.WriteLine();

        var rule = new Rule("[grey46]Session Terminated[/]")
        {
            Style = new Style(Theme.Muted)
        };
        AnsiConsole.Write(rule);
        AnsiConsole.WriteLine();
    }
}
