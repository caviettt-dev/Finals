using Spectre.Console;
using System;
using System.Numerics;

namespace Handler
{
    public static class INPUT
    {
        public static bool Confirm(string text)
        {
            bool choice = AnsiConsole.Prompt(new SelectionPrompt<bool>()
                .Title(text)
                .AddChoices(true, false)
                .UseConverter(b => b ? "Yes" : "No")
            );
            return choice;
        }
        public static int Select(int lowerB, int upperB, string Message)
        {
            while (true)
            {
                try
                {
                    int d = AnsiConsole.Ask<int>(Message);
                    if (d < lowerB || d > upperB)
                    {
                        AnsiConsole.MarkupLine("[red]Invalid Input. . .[/]");
                    }
                    else
                    {
                        return d;
                    }
                }
                catch (Exception e)
                {
                    AnsiConsole.MarkupLine("[red]Invalid Input. . .[/]");
                }
            }
        }
        public static string Password(string text, bool confirm = true)
        {
            while (true)
            {
                var prompt = new TextPrompt<string>(text).Secret();
                if (confirm)
                {
                    prompt.Validate(p => p.Length >= 4
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]Minimum of 4 characters[/]"));
                }
                string pass = AnsiConsole.Prompt(prompt);
                if (!confirm) { return pass; }

                string again = AnsiConsole.Prompt(new TextPrompt<string>("> Confirm password: ").Secret());
                if (pass == again) { return pass; }
                AnsiConsole.MarkupLine("[red]Passwords do not match.[/]");
            }
        }
        public static void Pause()
        {
            AnsiConsole.Write("Enter any key to proceed. . .");
            Console.ReadLine();
        }
        public static void Notice(string markup)
        {
            AnsiConsole.MarkupLine(markup);
            Pause();
        }
        public static void Render_Header(string text)
        {
            AnsiConsole.Clear();
            var rule = new Rule($"[yellow]{text}[/]").Centered();
            AnsiConsole.Write(rule);
        }
    }
    public class _Console
    {
        public virtual void Run() { }
        public _Console Prev;
        public _Console Next;
    }

    public class Console_Manager
    {
        private static _Console Previous_Console;
        private static _Console Current_Console;
        public static Action After_Run;

        public static void Start(_Console n)
        {
            Current_Console = n;
            while (Current_Console != null)
            {
                Current_Console.Run();
                After_Run?.Invoke();
            }
        }
        public static void Previous()
        {
            if (Current_Console.Prev != null)
            {
                Previous_Console = Current_Console;
                Current_Console = Current_Console.Prev;
            }
        }
        public static void Next(_Console n)
        {
            n.Prev = Current_Console;
            if (Current_Console != null) { Current_Console.Next = n; }
            Previous_Console = Current_Console;
            Current_Console = n;
        }
        public static void Exit()
        {
            Current_Console = null;
        }
        

    }
}
