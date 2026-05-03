// Program.cs placeholder
using ShopBot.Config;
using ShopBot.Core;
using ShopBot.Models;
using ShopBot.Services;

namespace ShopBot;

class Program
{
    static async Task Main(string[] args)
    {
        PrintBanner();

        // ── Ensure data dirs exist ────────────────────────────────────────
        AppConfig.EnsureDirectories();

        // ── Optional: override Groq key from env ─────────────────────────
        if (string.IsNullOrWhiteSpace(AppConfig.GroqApiKey))
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("[Info] GROQ_API_KEY not set. Using built-in command parser.");
            Console.ResetColor();
        }

        // ── Init core services ────────────────────────────────────────────
        var creds   = new CredentialManager();
        using var browser  = new BrowserManager();
        var parser  = new CommandParser();
        TaskExecutor? executor = null;

        bool browserStarted = false;

        Console.WriteLine("\nType a command (e.g. \"buy iphone on amazon\") or \"help\" or \"quit\".\n");

        // ── REPL loop ─────────────────────────────────────────────────────
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write("ShopBot> ");
            Console.ResetColor();

            string? input = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(input)) continue;

            // Built-in commands
            if (input.Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                PrintHelp();
                continue;
            }

            if (input.Equals("headless", StringComparison.OrdinalIgnoreCase))
            {
                AppConfig.Headless = !AppConfig.Headless;
                Console.WriteLine($"Headless mode: {(AppConfig.Headless ? "ON" : "OFF")} (takes effect on next browser start)");
                continue;
            }

            // Parse command
            Console.WriteLine("[ShopBot] Parsing command...");
            ParsedCommand cmd;
            try
            {
                cmd = await parser.ParseAsync(input);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[Parser Error] {ex.Message}");
                Console.ResetColor();
                continue;
            }

            // Quit
            if (cmd.Type == CommandType.Quit)
            {
                Console.WriteLine("[ShopBot] Shutting down. Goodbye! 👋");
                break;
            }

            Console.WriteLine($"[ShopBot] Intent: {cmd.Type} | Product: \"{cmd.Product}\" | Platform: {cmd.Platform ?? "auto"}");

            // Start browser on first real task
            if (!browserStarted && cmd.Type != CommandType.Unknown)
            {
                Console.WriteLine("[ShopBot] Starting browser...");
                try
                {
                    browser.Start();
                    executor = new TaskExecutor(browser, creds);
                    browserStarted = true;
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[Browser Error] Could not start Chrome: {ex.Message}");
                    Console.WriteLine("Make sure Google Chrome is installed.");
                    Console.ResetColor();
                    continue;
                }
            }

            if (executor == null)
            {
                Console.WriteLine("[ShopBot] Unknown command. Type \"help\" for examples.");
                continue;
            }

            // Execute
            Console.WriteLine("[ShopBot] Executing task...\n");
            try
            {
                var result = await executor.ExecuteAsync(cmd);

                if (result.Success)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"\n✅ Done: {result.Message}");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"\n❌ Failed: {result.Message}");
                }
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[Unhandled Error] {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Console.ResetColor();
            }

            Console.WriteLine();
        }
    }

    static void PrintBanner()
    {
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine(@"
  ____  _                 ____        _   
 / ___|| |__   ___  _ __ | __ )  ___ | |_ 
 \___ \| '_ \ / _ \| '_ \|  _ \ / _ \| __|
  ___) | | | | (_) | |_) | |_) | (_) | |_ 
 |____/|_| |_|\___/| .__/|____/ \___/ \__|
                   |_|  v1.0  by ShopBot   
");
        Console.ResetColor();
        Console.WriteLine("  Automated shopping assistant for Amazon, Flipkart");
        Console.WriteLine("  " + new string('─', 58));
    }

    static void PrintHelp()
    {
        Console.WriteLine(@"
  COMMANDS
  ─────────────────────────────────────────────────────────
  buy <product>                  Auto-select best platform
  buy <product> on <platform>    Use specific platform
  search <product>               Search without buying
  open <url>                     Open any website
  headless                       Toggle headless mode
  quit / exit                    Exit ShopBot

  PLATFORMS
  ─────────────────────────────────────────────────────────
  amazon   flipkart

  EXAMPLES
  ─────────────────────────────────────────────────────────
  buy iphone 15
  buy samsung galaxy s24 on flipkart
  buy milk on blinkit
  search wireless earbuds on amazon
  open https://www.myntra.com

  CREDENTIALS
  ─────────────────────────────────────────────────────────
  Saved in: data/credentials.json (first run prompts you)
  Sessions: data/cookies/ (auto-reused for 12 hours)
");
    }
}