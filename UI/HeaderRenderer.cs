using Spectre.Console;
using AiTerminalDashboard.Core;
using AiTerminalDashboard.Models;
using AiTerminalDashboard.Services;
using Microsoft.Extensions.Options;

namespace AiTerminalDashboard.UI;

/// <summary>
/// Renders the top header bar of the dashboard.
/// Shows: app name, model, session ID, current time, and date.
/// </summary>
public class HeaderRenderer
{
    private readonly DashboardSettings _settings;
    private readonly GroqSettings      _groq;
    private readonly SessionService    _session;

    public HeaderRenderer(
        IOptions<DashboardSettings> settings,
        IOptions<GroqSettings>      groq,
        SessionService              session)
    {
        _settings = settings.Value;
        _groq     = groq.Value;
        _session  = session;
    }

    /// <summary>
    /// Renders the full header to the console.
    /// Called once at startup; the time display is part of the live loop.
    /// </summary>
    public void Render()
    {
        var now = DateTime.Now;

        // ── Left side: App name + version ─────────────────────────────────────
        var leftContent = new Markup(
            $"[bold cyan1]⚡ {Markup.Escape(_settings.AppName)}[/] " +
            $"[grey46]v{Markup.Escape(_settings.Version)}[/]");

        // ── Right side: Meta info ──────────────────────────────────────────────
        var rightContent = new Markup(
            $"[grey46]Model:[/] [cyan1]{Markup.Escape(_groq.Model)}[/]  " +
            $"[grey46]Session:[/] [mediumpurple1]{_session.Stats.SessionId}[/]  " +
            $"[grey46]{now:HH:mm}[/]  " +
            $"[grey46]{now:ddd dd MMM}[/]");

        // Use a Columns layout to spread left and right content
        var columns = new Columns(leftContent, new Markup("  "), rightContent);

        // Wrap it all in a panel with double border for the "frame" effect
        var panel = new Panel(columns)
        {
            Border      = BoxBorder.Double,
            BorderStyle = new Style(Theme.BorderColor),
            Padding     = new Padding(1, 0)
        };

        AnsiConsole.Write(panel);
    }

    /// <summary>
    /// Returns a compact one-line header string (used during conversation loop).
    /// </summary>
    public static string GetStatusLine(string sessionId, string model)
    {
        var now = DateTime.Now;
        return $"[grey46]session:[/] [mediumpurple1]{sessionId}[/]  " +
               $"[grey46]model:[/] [cyan1]{Markup.Escape(model)}[/]  " +
               $"[grey46]{now:HH:mm:ss}[/]";
    }
}
