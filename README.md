# ⚡ AI Terminal Dashboard

A futuristic, hacker-style AI terminal assistant powered by **Groq API** and **Spectre.Console**.
Built with **.NET 9** — feels like Warp Terminal meets a Jarvis console.

```
██████╗ ███████╗██╗   ██╗
██╔══██╗██╔════╝██║   ██║
██║  ██║█████╗  ██║   ██║
██║  ██║██╔══╝  ╚██╗ ██╔╝
██████╔╝███████╗ ╚████╔╝
╚═════╝ ╚══════╝  ╚═══╝
```

---

## 📁 Project Structure

```
AiTerminalDashboard/
├── Program.cs                    ← DI setup & entry point
├── AiTerminalDashboard.csproj    ← Project file + NuGet deps
├── appsettings.json              ← API key & config
│
├── Core/
│   └── Theme.cs                  ← Centralized color/style engine
│
├── Models/
│   └── Models.cs                 ← All data models & config classes
│
├── Services/
│   ├── GroqService.cs            ← Groq API client (IGroqService)
│   └── SessionService.cs         ← Conversation history & session stats
│
├── UI/
│   ├── Dashboard.cs              ← Main orchestrator / main loop
│   ├── StartupScreen.cs          ← Animated startup sequence
│   ├── HeaderRenderer.cs         ← Top header bar
│   ├── SidebarRenderer.cs        ← Left sidebar (history + stats)
│   └── InputRenderer.cs          ← Input prompt + thinking spinner
│
├── Commands/
│   └── Commands.cs               ← ICommand, CommandRegistry + all commands
│
└── Utilities/
    └── TypingAnimator.cs         ← Typewriter animation + response parser
```

---

## 🚀 Quick Start

### Step 1 — Prerequisites

Install **.NET 9 SDK**:
- **Windows/Mac/Linux**: https://dotnet.microsoft.com/download/dotnet/9.0

Verify installation:
```bash
dotnet --version
# Should print: 9.0.x
```

### Step 2 — Get a Groq API Key (Free)

1. Visit https://console.groq.com
2. Sign up / log in
3. Go to **API Keys** → **Create API Key**
4. Copy the key (starts with `gsk_...`)

### Step 3 — Configure the App

Open `appsettings.json` and replace the placeholder:

```json
{
  "Groq": {
    "ApiKey": "gsk_YOUR_ACTUAL_KEY_HERE",
    ...
  }
}
```

### Step 4 — Build & Run

```bash
# Navigate to project folder
cd AiTerminalDashboard

# Restore NuGet packages
dotnet restore

# Run the app
dotnet run
```

Or build a standalone executable:
```bash
# Build release binary
dotnet build -c Release

# Run the compiled binary
dotnet run -c Release
```

---

## 💻 Usage

Once running, you interact via the `❯` prompt:

### Ask the AI anything:
```
❯ Explain how async/await works in C#
❯ Write a Python function to sort a dictionary by value
❯ What's the difference between Docker and Kubernetes?
❯ Debug this error: NullReferenceException in List.Add
```

### Slash Commands:
| Command    | Description                          |
|------------|--------------------------------------|
| `/help`    | Show all available commands          |
| `/clear`   | Clear the terminal screen            |
| `/history` | Show full conversation history       |
| `/about`   | App info, model, session details     |
| `/model`   | Show current AI model configuration  |
| `/exit`    | Exit the application                 |

**Ctrl+C** also exits cleanly.

---

## ⚙️ Configuration Reference

All settings live in `appsettings.json`:

```json
{
  "Groq": {
    "ApiKey": "gsk_...",                        ← Required: your Groq API key
    "BaseUrl": "https://api.groq.com/openai/v1", ← Groq endpoint (don't change)
    "Model": "llama-3.3-70b-versatile",          ← AI model to use
    "MaxTokens": 2048,                           ← Max response length
    "Temperature": 0.7,                          ← Creativity (0.0–1.0)
    "TimeoutSeconds": 30,                        ← API timeout
    "MaxRetries": 3                              ← Retry attempts on failure
  },
  "Dashboard": {
    "AppName": "AI TERMINAL DASHBOARD",
    "Version": "1.0.0",
    "TypingSpeedMs": 8,                          ← Typing animation speed (ms/char)
    "ShowStartupAnimation": true,                ← Toggle startup sequence
    "SidebarWidth": 28,                          ← Sidebar panel width
    "MaxHistoryItems": 10                        ← Max items shown in sidebar
  }
}
```

### Available Groq Models:
| Model                        | Speed    | Quality  |
|------------------------------|----------|----------|
| `llama-3.3-70b-versatile`    | Fast     | ★★★★★  |
| `llama-3.1-8b-instant`       | Fastest  | ★★★☆☆  |
| `mixtral-8x7b-32768`         | Fast     | ★★★★☆  |
| `gemma2-9b-it`               | Fast     | ★★★☆☆  |

---

## 📦 NuGet Packages

| Package                                      | Purpose                   |
|----------------------------------------------|---------------------------|
| `Spectre.Console` 0.49.1                     | Terminal UI framework     |
| `Microsoft.Extensions.DependencyInjection`   | DI container              |
| `Microsoft.Extensions.Configuration`         | Config system             |
| `Microsoft.Extensions.Configuration.Json`    | JSON config provider      |
| `Microsoft.Extensions.Configuration.Binder`  | Strongly-typed config     |
| `Microsoft.Extensions.Logging`               | Logging abstractions      |
| `Microsoft.Extensions.Logging.Console`       | Console log provider      |
| `Microsoft.Extensions.Options`               | IOptions<T> pattern       |
| `Microsoft.Extensions.Http`                  | HttpClient factory        |

All packages target **.NET 9**.

---

## 🎨 Extending the App

### Add a New Command

1. Open `Commands/Commands.cs`
2. Add a new class implementing `ICommand`:

```csharp
public class MyCommand : ICommand
{
    public string Name        => "mycommand";
    public string Description => "Does something cool";

    public Task<bool> ExecuteAsync(string[] args, CancellationToken ct = default)
    {
        AnsiConsole.MarkupLine("[cyan1]Hello from MyCommand![/]");
        return Task.FromResult(true); // true = keep running
    }
}
```

3. Register it in `Program.cs`:

```csharp
services.AddTransient<MyCommand>();
// Then add to the commands list in the CommandRegistry factory
```

### Change the Theme

All colors are in `Core/Theme.cs`. Change any static property:

```csharp
public static Color Primary => Color.HotPink; // 🌸
```

### Swap AI Providers

Implement `IGroqService` with any other API and register it:
```csharp
services.AddHttpClient<IGroqService, MyOpenAIService>();
```

---

## 🔧 Troubleshooting

**"API KEY NOT SET" error on startup**
→ Open `appsettings.json`, replace `YOUR_GROQ_API_KEY_HERE` with your real key.

**"AUTH ERROR" during a question**
→ Your API key is invalid or expired. Generate a new one at console.groq.com.

**"TIMEOUT" responses**
→ Increase `TimeoutSeconds` in appsettings.json, or try a faster model like `llama-3.1-8b-instant`.

**Garbled characters in the terminal**
→ Your terminal doesn't support Unicode. Try Windows Terminal, iTerm2, or any modern terminal emulator.

**Typing animation too slow/fast**
→ Adjust `TypingSpeedMs` in appsettings.json. Lower = faster. Try `3` for snappy, `20` for dramatic.

---

## 🏗️ Architecture Decisions

- **No database** — session state is in-memory only (by design)
- **IGroqService interface** — swap AI providers without touching UI code
- **Theme.cs as single source of truth** — change one file to retheme everything
- **CommandRegistry pattern** — add commands without touching the main loop
- **ResponseParser** — separates markdown parsing from rendering concerns
- **SessionService as Singleton** — conversation persists across the full session

---

Built with ❤️ using C# .NET 9 + Spectre.Console + Groq API
