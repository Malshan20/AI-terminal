using Spectre.Console;
using AiTerminalDashboard.Core;
using AiTerminalDashboard.Services;
using AiTerminalDashboard.Models;
using Microsoft.Extensions.Options;
using Spectre.Console.Rendering;
namespace AiTerminalDashboard.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// INTERFACES & BASE
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Contract for all slash-commands. Add new commands by implementing this.
/// </summary>
public interface ICommand
{
    /// <summary>The trigger word, e.g. "help" for /help</summary>
    string Name        { get; }

    /// <summary>Short description shown in /help</summary>
    string Description { get; }

    /// <summary>Execute the command. Return true to continue, false to exit.</summary>
    Task<bool> ExecuteAsync(string[] args, CancellationToken ct = default);
}

/// <summary>
/// Result of command registry lookup.
/// </summary>
public record CommandResult(bool Found, bool ShouldContinue = true);

// ─────────────────────────────────────────────────────────────────────────────
// COMMAND REGISTRY
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Registers and dispatches all slash-commands.
/// To add a new command: implement ICommand and register it here.
/// </summary>
public class CommandRegistry
{
    private readonly Dictionary<string, ICommand> _commands = new(StringComparer.OrdinalIgnoreCase);

    public CommandRegistry(IEnumerable<ICommand> commands)
    {
        foreach (var cmd in commands)
            _commands[cmd.Name] = cmd;
    }

    /// <summary>Returns true if the input looks like a command (/something).</summary>
    public static bool IsCommand(string input) =>
        input.TrimStart().StartsWith('/');

    /// <summary>Parses and executes a command string. Returns false if app should exit.</summary>
    public async Task<CommandResult> HandleAsync(string input, CancellationToken ct = default)
    {
        // Strip leading slash and split into name + args
        var parts = input.TrimStart('/').Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return new CommandResult(false);

        var name = parts[0].ToLower();
        var args = parts.Skip(1).ToArray();

        if (!_commands.TryGetValue(name, out var command))
        {
            AnsiConsole.MarkupLine($"\n  [red]Unknown command:[/] [white]/{name}[/]  " +
                                   $"[grey46]Type /help for available commands.[/]\n");
            return new CommandResult(false);
        }

        var shouldContinue = await command.ExecuteAsync(args, ct);
        return new CommandResult(true, shouldContinue);
    }

    public IEnumerable<ICommand> GetAll() => _commands.Values;
}

// ─────────────────────────────────────────────────────────────────────────────
// COMMAND IMPLEMENTATIONS
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>/help — Lists all available commands with descriptions.</summary>
public class HelpCommand : ICommand
{
    private readonly CommandRegistry _registry;

    public string Name        => "help";
    public string Description => "Show this help message";

    public HelpCommand(CommandRegistry registry) => _registry = registry;

    public Task<bool> ExecuteAsync(string[] args, CancellationToken ct = default)
    {
        AnsiConsole.WriteLine();

        var table = new Table()
            .AddColumn(new TableColumn("[bold cyan1]Command[/]").Width(14))
            .AddColumn(new TableColumn("[bold cyan1]Description[/]"))
            .Border(TableBorder.Rounded)
            .BorderColor(Theme.BorderColor)
            .Title("[bold cyan1] ⚡ Available Commands [/]");

        foreach (var cmd in _registry.GetAll().OrderBy(c => c.Name))
            table.AddRow(
                $"[mediumpurple1]/{cmd.Name}[/]",
                $"[white]{Markup.Escape(cmd.Description)}[/]");

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
        return Task.FromResult(true);
    }
}

/// <summary>/clear — Clears the terminal screen.</summary>
public class ClearCommand : ICommand
{
    public string Name        => "clear";
    public string Description => "Clear the terminal screen";

    public Task<bool> ExecuteAsync(string[] args, CancellationToken ct = default)
    {
        AnsiConsole.Clear();
        return Task.FromResult(true);
    }
}

/// <summary>/history — Shows the conversation history for this session.</summary>
public class HistoryCommand : ICommand
{
    private readonly SessionService _session;

    public string Name        => "history";
    public string Description => "Show conversation history";

    public HistoryCommand(SessionService session) => _session = session;

    public Task<bool> ExecuteAsync(string[] args, CancellationToken ct = default)
    {
        AnsiConsole.WriteLine();

        if (!_session.Messages.Any())
        {
            AnsiConsole.MarkupLine("  [grey46]No messages yet. Start by asking something![/]\n");
            return Task.FromResult(true);
        }

        var panel = new Panel(BuildHistoryContent())
        {
            Header      = new PanelHeader(" 📜 Session History ", Justify.Left),
            Border      = BoxBorder.Rounded,
            BorderStyle = new Style(Theme.SidebarBorder),
            Padding     = new Padding(1, 0)
        };

        AnsiConsole.Write(panel);
        AnsiConsole.WriteLine();
        return Task.FromResult(true);
    }

    private IRenderable BuildHistoryContent()
    {
        var grid = new Grid().AddColumn().AddColumn();

        foreach (var msg in _session.Messages)
        {
            var role    = msg.IsUser ? "[cyan1]YOU[/] " : "[mediumpurple1]DEV[/] ";
            var time    = $"[grey46]{msg.Timestamp:HH:mm:ss}[/]";
            var content = msg.Content.Length > 60
                ? Markup.Escape(msg.Content[..57]) + "..."
                : Markup.Escape(msg.Content);
            var color   = msg.IsUser ? "white" : "grey85";

            grid.AddRow(
                new Markup($"{role} {time}"),
                new Markup($"[{color}]{content}[/]"));
        }

        return grid;
    }
}

/// <summary>/about — Shows info about the application.</summary>
public class AboutCommand : ICommand
{
    private readonly DashboardSettings _settings;
    private readonly GroqSettings      _groq;
    private readonly SessionService    _session;

    public string Name        => "about";
    public string Description => "About AI Terminal Dashboard";

    public AboutCommand(
        IOptions<DashboardSettings> settings,
        IOptions<GroqSettings> groq,
        SessionService session)
    {
        _settings = settings.Value;
        _groq     = groq.Value;
        _session  = session;
    }

    public Task<bool> ExecuteAsync(string[] args, CancellationToken ct = default)
    {
        AnsiConsole.WriteLine();

        var grid = new Grid()
            .AddColumn(new GridColumn().Width(20))
            .AddColumn();

        void Row(string key, string val) =>
            grid.AddRow($"[grey46]{key}[/]", $"[cyan1]{Markup.Escape(val)}[/]");

        Row("Application",  _settings.AppName);
        Row("Version",      _settings.Version);
        Row("AI Provider",  "Groq API");
        Row("Model",        _groq.Model);
        Row("Session ID",   _session.Stats.SessionId);
        Row("Session Time", _session.Stats.ElapsedFormatted);
        Row("Messages",     _session.Stats.MessageCount.ToString());
        Row("Framework",    ".NET 9");
        Row("UI Library",   "Spectre.Console");

        var panel = new Panel(grid)
        {
            Header      = new PanelHeader(" 🤖 About DEV Terminal ", Justify.Left),
            Border      = BoxBorder.Rounded,
            BorderStyle = new Style(Theme.Primary),
            Padding     = new Padding(2, 1)
        };

        AnsiConsole.Write(panel);
        AnsiConsole.WriteLine();
        return Task.FromResult(true);
    }
}

/// <summary>/model — Shows or changes the current AI model.</summary>
public class ModelCommand : ICommand
{
    private readonly GroqSettings _groq;

    public string Name        => "model";
    public string Description => "Show current AI model info";

    public ModelCommand(IOptions<GroqSettings> groq) => _groq = groq.Value;

    public Task<bool> ExecuteAsync(string[] args, CancellationToken ct = default)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"  [grey46]Current model:[/] [bold cyan1]{Markup.Escape(_groq.Model)}[/]");
        AnsiConsole.MarkupLine($"  [grey46]Max tokens:  [/] [cyan1]{_groq.MaxTokens}[/]");
        AnsiConsole.MarkupLine($"  [grey46]Temperature: [/] [cyan1]{_groq.Temperature}[/]");
        AnsiConsole.MarkupLine($"\n  [grey46]To change the model, update [/][white]appsettings.json[/] [grey46]and restart.[/]\n");
        return Task.FromResult(true);
    }
}

/// <summary>/exit — Gracefully exits the application.</summary>
public class ExitCommand : ICommand
{
    public string Name        => "exit";
    public string Description => "Exit AI Terminal Dashboard";

    public Task<bool> ExecuteAsync(string[] args, CancellationToken ct = default)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("  [grey46]Shutting down DEV Terminal...[/]");
        AnsiConsole.MarkupLine("  [cyan1]Session ended. Goodbye.[/]\n");
        return Task.FromResult(false); // false = signal the main loop to exit
    }
}
