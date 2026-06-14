using Spectre.Console;

namespace AiTerminalDashboard.Core;

/// <summary>
/// Centralized theme engine. All colors and styles live here.
/// Never hardcode colors anywhere else - always reference Theme.
/// </summary>
public static class Theme
{
    // ── Primary Palette ──────────────────────────────────────────────────────
    public static Color Primary    => Color.Cyan1;
    public static Color Secondary  => Color.DeepSkyBlue1;
    public static Color Accent     => Color.MediumOrchid1;
    public static Color Muted      => Color.Grey46;

    // ── Semantic Colors ───────────────────────────────────────────────────────
    public static Color Success    => Color.Green;
    public static Color Warning    => Color.Yellow;
    public static Color Error      => Color.Red;
    public static Color Info       => Color.SteelBlue1;

    // ── UI Element Colors ─────────────────────────────────────────────────────
    public static Color HeaderBg       => Color.Grey15;
    public static Color BorderColor    => Color.Cyan1;
    public static Color SidebarBorder  => Color.DeepSkyBlue3;
    public static Color InputPrompt    => Color.Cyan1;
    public static Color UserMessage    => Color.White;
    public static Color AiMessage      => Color.Cyan1;
    public static Color Timestamp      => Color.Grey46;
    public static Color CommandColor   => Color.MediumOrchid1;
    public static Color CodeBackground => Color.Grey15;

    // ── Markup Helpers ────────────────────────────────────────────────────────
    // These return Spectre markup strings for convenient use in Markup() calls.

    public static string PrimaryMarkup(string text)   => $"[cyan1]{Markup.Escape(text)}[/]";
    public static string SecondaryMarkup(string text) => $"[deepskyblue1]{Markup.Escape(text)}[/]";
    public static string AccentMarkup(string text)    => $"[mediumpurple1]{Markup.Escape(text)}[/]";
    public static string SuccessMarkup(string text)   => $"[green]{Markup.Escape(text)}[/]";
    public static string WarningMarkup(string text)   => $"[yellow]{Markup.Escape(text)}[/]";
    public static string ErrorMarkup(string text)     => $"[red]{Markup.Escape(text)}[/]";
    public static string MutedMarkup(string text)     => $"[grey46]{Markup.Escape(text)}[/]";
    public static string BoldPrimaryMarkup(string text) => $"[bold cyan1]{Markup.Escape(text)}[/]";

    // ── Border Styles ─────────────────────────────────────────────────────────
    public static BoxBorder PanelBorder  => BoxBorder.Rounded;
    public static BoxBorder HeaderBorder => BoxBorder.Double;
    public static BoxBorder CodeBorder   => BoxBorder.Square;

    // ── Spinner Styles ────────────────────────────────────────────────────────
    public static Spinner LoadingSpinner => Spinner.Known.Dots2;
    public static Spinner ThinkingSpinner => Spinner.Known.Arc;
}
