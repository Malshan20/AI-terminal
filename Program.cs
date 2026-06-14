using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using AiTerminalDashboard.Commands;
using AiTerminalDashboard.Models;
using AiTerminalDashboard.Services;
using AiTerminalDashboard.UI;
using AiTerminalDashboard.Utilities;
using Spectre.Console;

// ─────────────────────────────────────────────────────────────────────────────
// CONFIGURATION
// Load appsettings.json from the application directory.
// ─────────────────────────────────────────────────────────────────────────────
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .Build();

// ─────────────────────────────────────────────────────────────────────────────
// SERVICE REGISTRATION
// Wire up all dependencies. The DI container handles lifetime management.
// ─────────────────────────────────────────────────────────────────────────────
var services = new ServiceCollection();

// ── Configuration ─────────────────────────────────────────────────────────────
services.Configure<GroqSettings>(config.GetSection("Groq"));
services.Configure<DashboardSettings>(config.GetSection("Dashboard"));

// ── Logging (suppressed from console; goes to debug output only) ──────────────
services.AddLogging(lb => lb
    .SetMinimumLevel(LogLevel.Warning)
    .AddFilter("Microsoft", LogLevel.Warning)
    .AddFilter("System",    LogLevel.Warning));

// ── HTTP Client for Groq API ──────────────────────────────────────────────────
services.AddHttpClient<IGroqService, GroqService>();

// ── Core Services (Singleton = one instance for the entire app lifetime) ───────
services.AddSingleton<SessionService>();

// ── UI Components ─────────────────────────────────────────────────────────────
services.AddTransient<StartupScreen>();
services.AddTransient<HeaderRenderer>();
services.AddTransient<SidebarRenderer>();
services.AddTransient<InputRenderer>();
services.AddTransient<TypingAnimator>();
services.AddTransient<Dashboard>();

// ── Commands (register each command, then the registry that wraps them) ────────
services.AddTransient<HelpCommand>();
services.AddTransient<ClearCommand>();
services.AddTransient<HistoryCommand>();
services.AddTransient<AboutCommand>();
services.AddTransient<ModelCommand>();
services.AddTransient<ExitCommand>();

// Build the command list and register the registry
// Note: HelpCommand depends on CommandRegistry (circular dep avoided by factory)
services.AddSingleton<CommandRegistry>(sp =>
{
    // Resolve all ICommand implementations
    var commands = new List<ICommand>
    {
        sp.GetRequiredService<ClearCommand>(),
        sp.GetRequiredService<HistoryCommand>(),
        sp.GetRequiredService<AboutCommand>(),
        sp.GetRequiredService<ModelCommand>(),
        sp.GetRequiredService<ExitCommand>(),
    };

    // Create registry first without HelpCommand
    var registry = new CommandRegistry(commands);

    // HelpCommand needs the registry reference - add it after
    commands.Insert(0, new HelpCommand(registry));

    return new CommandRegistry(commands);
});

// ─────────────────────────────────────────────────────────────────────────────
// BUILD & RUN
// ─────────────────────────────────────────────────────────────────────────────
var provider = services.BuildServiceProvider();

// Set up cancellation: Ctrl+C sends cancellation signal gracefully
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true; // Prevent abrupt process kill
    cts.Cancel();
};

// Validate API key before starting (fail fast with a clear message)
var groqConfig = config.GetSection("Groq").Get<GroqSettings>();
if (groqConfig?.ApiKey == "YOUR_GROQ_API_KEY_HERE" || string.IsNullOrWhiteSpace(groqConfig?.ApiKey))
{
    AnsiConsole.MarkupLine("\n[bold red]  ✗ API KEY NOT SET[/]");
    AnsiConsole.MarkupLine("[white]  Open [/][cyan1]appsettings.json[/][white] and replace [/]");
    AnsiConsole.MarkupLine("  [yellow]\"ApiKey\": \"YOUR_GROQ_API_KEY_HERE\"[/]");
    AnsiConsole.MarkupLine("[white]  with your actual Groq API key from [/][cyan1]https://console.groq.com[/]\n");
    Environment.Exit(1);
}

// Start the dashboard
try
{
    var dashboard = provider.GetRequiredService<Dashboard>();
    await dashboard.RunAsync(cts.Token);
}
catch (OperationCanceledException)
{
    // Clean Ctrl+C exit - not an error
    AnsiConsole.MarkupLine("\n[grey46]  Interrupted. Goodbye.[/]\n");
}
catch (Exception ex)
{
    AnsiConsole.MarkupLine($"\n[bold red]  ✗ Fatal error:[/] [white]{Markup.Escape(ex.Message)}[/]\n");
    Environment.Exit(1);
}
