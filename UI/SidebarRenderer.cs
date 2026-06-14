using Spectre.Console;
using AiTerminalDashboard.Core;
using AiTerminalDashboard.Services;
using AiTerminalDashboard.Models;
using Microsoft.Extensions.Options;
using Spectre.Console.Rendering;
namespace AiTerminalDashboard.UI;

/// <summary>
/// Renders the left sidebar with:
/// - Recent message history
/// - Session statistics (message count, tokens, elapsed time)
/// </summary>
public class SidebarRenderer
{
    private readonly SessionService    _session;
    private readonly DashboardSettings _settings;

    public SidebarRenderer(SessionService session, IOptions<DashboardSettings> settings)
    {
        _session  = session;
        _settings = settings.Value;
    }

    /// <summary>
    /// Renders the sidebar panel inline. Called before each input prompt.
    /// </summary>
    public void Render()
    {
        var content = BuildContent();

        var panel = new Panel(content)
        {
            Header      = new PanelHeader(" 📂 SESSION ", Justify.Left),
            Border      = BoxBorder.Rounded,
            BorderStyle = new Style(Theme.SidebarBorder),
            Padding     = new Padding(1, 0),
            Expand      = false,
            Width       = _settings.SidebarWidth
        };

        AnsiConsole.Write(panel);
    }

    private IRenderable BuildContent()
    {
        var rows   = new List<IRenderable>();
        var recent = _session.GetRecentUserMessages(_settings.MaxHistoryItems).ToList();

        // ── Chat history items ─────────────────────────────────────────────────
        if (!recent.Any())
        {
            rows.Add(new Markup("[grey46]  No messages yet[/]"));
        }
        else
        {
            rows.Add(new Markup("[bold grey46]RECENT[/]"));
            rows.Add(new Text(""));

            for (int i = 0; i < recent.Count; i++)
            {
                var preview = recent[i].Length > 20 ? recent[i][..17] + "..." : recent[i];
                rows.Add(new Markup(
                    $"[grey46]{i + 1,2}.[/] [white]{Markup.Escape(preview)}[/]"));
            }
        }

        // ── Divider ────────────────────────────────────────────────────────────
        rows.Add(new Text(""));
        rows.Add(new Rule() { Style = new Style(Theme.Muted) });
        rows.Add(new Text(""));

        // ── Session stats ──────────────────────────────────────────────────────
        rows.Add(new Markup("[bold grey46]STATS[/]"));
        rows.Add(new Text(""));

        void StatRow(string label, string value) =>
            rows.Add(new Markup($"[grey46]{label}[/] [cyan1]{Markup.Escape(value)}[/]"));

        StatRow("Messages:", _session.Stats.MessageCount.ToString());
        StatRow("Tokens:  ", $"~{_session.Stats.TokensUsed:N0}");
        StatRow("Time:    ", _session.Stats.ElapsedFormatted);

        return new Rows(rows);
    }
}
