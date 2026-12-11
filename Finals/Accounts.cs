using Spectre.Console;
using System;
using Handler;

namespace Acc_Sys
{
    public enum Role { Admin, Chef, Cashier }

    public class Account
    {
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public Role Role { get; set; }
    }

    public class Accounts
    {
        public static List<Account> All = new List<Account>();
        public static Account Current;
        private const string BACK = "<<back>>";

        public static bool Exists(string username)
        {
            return All.Any(x => x.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static void Create(Role? fixed_role = null)
        {
            INPUT.Render_Header("CREATE ACCOUNT");
            Role role = fixed_role ?? AnsiConsole.Prompt(
                new SelectionPrompt<Role>()
                .Title("> Select Role: ")
                .AddChoices(Role.Admin, Role.Chef, Role.Cashier)
            );

            string username = AnsiConsole.Prompt(
                new TextPrompt<string>("> Enter username: ")
                .Validate(u => Exists(u)
                    ? ValidationResult.Error("[red]Username already taken[/]")
                    : ValidationResult.Success())
            ).Trim();

            string password = INPUT.Password("> Enter password: ");

            All.Add(new Account { Username = username, Password = password, Role = role });

            INPUT.Notice($"[yellow]{role} account '{Markup.Escape(username)}' created![/]");
        }

        public static Account Login()
        {
            INPUT.Render_Header("STAFF LOGIN");
            string username = AnsiConsole.Prompt(
                new TextPrompt<string>("> Username (leave blank to cancel): ")
                .AllowEmpty()
            ).Trim();
            if (username == "") { return null; }

            string password = INPUT.Password("> Password: ", false);

            Account account = All.FirstOrDefault(x => x.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
            if (account != null && account.Password == password)
            {
                Current = account;
                return account;
            }
            INPUT.Notice("[red]Invalid username or password.[/]");
            return null;
        }

        public static void Show()
        {
            var table = new Table().Border(TableBorder.Rounded);
            table.AddColumns("Username", "Role");
            foreach (Account a in All)
            {
                table.AddRow(Markup.Escape(a.Username), a.Role.ToString());
            }
            AnsiConsole.Write(table);
        }

        public static Account Select(string title)
        {
            string name = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                .Title(title)
                .PageSize(10)
                .UseConverter(n => n == BACK
                    ? "[grey]Back[/]"
                    : $"{Markup.Escape(n)} ({All.First(x => x.Username == n).Role})")
                .AddChoices(All.Select(x => x.Username).Prepend(BACK))
            );
            return name == BACK ? null : All.First(x => x.Username == name);
        }

        public static void Reset_Password()
        {
            INPUT.Render_Header("RESET PASSWORD");
            Account account = Select("> Select account: ");
            if (account == null) { return; }

            account.Password = INPUT.Password("> Enter new password: ");
            INPUT.Notice("[yellow]Password updated![/]");
        }

        public static void Delete()
        {
            INPUT.Render_Header("DELETE ACCOUNT");
            Account account = Select("> Select account: ");
            if (account == null) { return; }

            if (Current != null && account.Username == Current.Username)
            {
                INPUT.Notice("[red]You cannot delete the account you are logged into.[/]");
                return;
            }
            if (account.Role == Role.Admin && All.Count(x => x.Role == Role.Admin) == 1)
            {
                INPUT.Notice("[red]You cannot delete the last Admin account.[/]");
                return;
            }
            if (INPUT.Confirm($"Delete '{Markup.Escape(account.Username)}'?"))
            {
                All.Remove(account);
                INPUT.Notice("[yellow]Account deleted.[/]");
            }
        }
    }
}
