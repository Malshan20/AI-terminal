using Spectre.Console;
using AiTerminalDashboard.Core;

namespace AiTerminalDashboard.UI;

/// <summary>
/// Renders the command input prompt and reads user input.
/// Provides a clean, styled ">" prompt similar to real terminals.
/// </summary>
public class InputRenderer
{
    /// <summary>
    /// Displays the styled input prompt and returns what the user typed.
    /// Returns null if input was empty or cancelled.
    /// </summary>
    public string? ReadInput()
    {
        AnsiConsole.WriteLine();

        // Render the prompt prefix on its own line for clarity
        AnsiConsole.Write(new Text("  "));
        AnsiConsole.Write(new Markup("[bold cyan1]❯[/] "));

        // ReadLine blocks until user presses Enter
        Console.ForegroundColor = ConsoleColor.White;
        var input = Console.ReadLine();
        Console.ResetColor();

        return string.IsNullOrWhiteSpace(input) ? null : input.Trim();
    }

    /// <summary>
    /// Renders a hint line below the prompt showing available commands.
    /// </summary>
    public static void RenderHint()
    {
        AnsiConsole.MarkupLine(
            "  [grey30]Type a question or [/][mediumpurple1]/help[/][grey30] for commands[/]");
    }

    /// <summary>
    /// Renders the user's message in a styled "YOU" bubble.
    /// </summary>
    public static void RenderUserMessage(string message)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Text("  "));
        AnsiConsole.Write(new Markup("[bold white]YOU[/] "));
        AnsiConsole.Write(new Markup("[grey46]›[/] "));
        AnsiConsole.Write(new Text(message, new Style(Color.White)));
        AnsiConsole.WriteLine();
    }

    /// <summary>
    /// Shows a "DEV is thinking..." spinner while the AI processes.
    /// Returns the AI response when done.
    /// </summary>
    public static async Task<string> ShowThinkingAsync(Func<Task<string>> task)
    {
        string result = string.Empty;

        await AnsiConsole
            .Status()
            .SpinnerStyle(new Style(Theme.Primary))
            .Spinner(Theme.ThinkingSpinner)
            .StartAsync(
                "[grey46]DEV is thinking...[/]",
                async ctx =>
                {
                    result = await task();
                });

        return result;
    }
}
