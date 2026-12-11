using System;
using Inv_Sys;
using Handler;
using Acc_Sys;
using Save_Sys;
using Spectre.Console;

namespace FINAL_FINAL_PROJECT
{
    internal class Program
    {
        static void Main(string[] args)
        {
            AnsiConsole.Write(
                new FigletText("KIOSK")
                .Color(Color.Cyan1)
                .Centered()
                );

            Data_Manager.Load();
            Console_Manager.After_Run = Data_Manager.Save;      // auto-save after every screen

            if (!Accounts.All.Any(x => x.Role == Role.Admin))
            {
                AnsiConsole.MarkupLine("[yellow]First time setup: create the Admin account.[/]");
                Accounts.Create(Role.Admin);
                Data_Manager.Save();
            }

            AnsiConsole.Write("Press Any key to Start: ");
            Console.ReadKey();
            Console_Manager.Start(new Customer());
        }
    }

    public class Admin : _Console
    {
        public override void Run()
        {
            INPUT.Render_Header("ADMIN");
            switch (AnsiConsole.Prompt(new SelectionPrompt<string>()
                .Title("  [bold #F3AA2B]OPTIONS[/]")
                .AddChoices("Manage Items", "Manage Inventory", "Manage Accounts", "Save Data", "Load Data", "Shut Down Kiosk", "Return")
            ))
            {
                case "Manage Items":
                    Console_Manager.Next(new Manage_Items());
                    break;

                case "Manage Inventory":
                    Console_Manager.Next(new Manage_Inventory());
                    break;

                case "Manage Accounts":
                    Console_Manager.Next(new Manage_Accounts());
                    break;

                case "Save Data":
                    Data_Manager.Save();
                    INPUT.Notice("[yellow]Data saved![/]");
                    break;

                case "Load Data":
                    if (INPUT.Confirm("Unsaved changes will be replaced. Load saved data?"))
                    {
                        if (Data_Manager.Load()) { INPUT.Notice("[yellow]Data loaded![/]"); }
                        else { INPUT.Notice("[red]Nothing was loaded.[/]"); }
                        Console.ReadKey();
                    }
                    break;

                case "Shut Down Kiosk":
                    if (INPUT.Confirm("Shut down the kiosk?"))
                    {
                        Console_Manager.Exit();      // auto-save still runs after this screen
                    }
                    break;

                case "Return":
                    Accounts.Current = null;
                    Console_Manager.Previous();
                    break;
            }
        }
    }
    public class Manage_Accounts : _Console
    {
        public override void Run()
        {
            INPUT.Render_Header("ADMIN");
            Accounts.Show();
            string choice = AnsiConsole.Prompt
                (
                    new SelectionPrompt<string>()
                    .Title("  [bold #F3AA2B]OPTIONS[/]")
                    .AddChoices("Create Account", "Reset Password", "Delete Account", "Return")
                );

            switch (choice)
            {
                case "Create Account":
                    Accounts.Create();
                    break;

                case "Reset Password":
                    Accounts.Reset_Password();
                    break;

                case "Delete Account":
                    Accounts.Delete();
                    break;

                case "Return":
                    Console_Manager.Previous();
                    break;
            }
        }
    }
    public class Manage_Inventory : _Console
    {
        public override void Run()
        {
            INPUT.Render_Header("ADMIN");
            string choice = AnsiConsole.Prompt
                (
                    new SelectionPrompt<string>()
                    .Title("  [bold #F3AA2B]OPTIONS[/]")
                    .AddChoices("Add Stocks", "Remove Ingredients", "Add Ingredients", "Return")
                );

            switch (choice)
            {
                case "Add Stocks":
                    Inventory.Add_To_Inventory();
                    break;

                case "Remove Ingredients":
                    Console_Manager.Next(new Remove_Ingredients());
                    break;

                case "Add Ingredients":
                    new Ingredient();
                    break;
                case "Return":
                    Console_Manager.Previous();
                    break;
            }
        }
        private class Remove_Ingredients : _Console
        {
            public override void Run()
            {
                INPUT.Render_Header("ADMIN");
                if (Inventory.Current_Inventory.Count == 0)
                {
                    INPUT.Notice("[yellow]No ingredients to remove. . .[/]");
                    Console_Manager.Previous();
                    return;
                }

                Ingredient ingredient = AnsiConsole.Prompt(
                    new SelectionPrompt<Ingredient>()
                    .PageSize(10)
                    .Title("Ingredients: ")
                    .UseConverter(item => $"{Markup.Escape(item.Name)} ({item.Per_Case}/{item.Unit}): {item.Amount} {item.Unit}")
                    .EnableSearch()
                    .AddChoices(Inventory.Current_Inventory)
                    );

                if (Menu.Menu_items.Any(x => x.ingredients.Any(r => r.Name == ingredient.Name)))
                {
                    INPUT.Notice("[red]That ingredient is used by a menu item. Remove or modify the item first.[/]");
                }
                else if (INPUT.Confirm("Confirm Item Removal?"))
                {
                    Inventory.Current_Inventory.Remove(ingredient);
                }
                Console_Manager.Previous();

            }
        }
    }
    public class Manage_Items : _Console
    {
        public override void Run()
        {
            INPUT.Render_Header("ADMIN");
            string choice = AnsiConsole.Prompt
                (
                    new SelectionPrompt<string>()
                    .Title("  [bold #F3AA2B]OPTIONS[/]")
                    .AddChoices("Add Items", "Remove Items", "Modify Items", "Return")
                );

            switch (choice)
            {
                case "Add Items":
                    if (Inventory.Current_Inventory.Count <= 0)
                    {
                        INPUT.Notice("[yellow]Add Ingredients to Inventory. . .[/]");
                    }
                    else { new Item(); }
                    break;

                case "Remove Items":
                    Console_Manager.Next(new Remove_Items());
                    break;

                case "Modify Items":
                    Console_Manager.Next(new Modify_Items());
                    break;
                case "Return":
                    Console_Manager.Previous();
                    break;
            }

        }
        private class Modify_Items : _Console
        {
            public override void Run()
            {
                INPUT.Render_Header("ADMIN");
                if (Menu.Menu_items.Count == 0)
                {
                    INPUT.Notice("[yellow]No items to modify. . .[/]");
                    Console_Manager.Previous();
                    return;
                }
                Menu.Item_Table();
                int choice = INPUT.Select(0, Menu.Menu_items.Count, "Select Item ID to Modify (0 to go back): ");
                if (choice != 0)
                {
                    // Item is a struct, so modify the copy and put it back
                    Item item = Menu.Menu_items[choice - 1];
                    item.Modify();
                    Menu.Menu_items[choice - 1] = item;
                }
                Console_Manager.Previous();
            }
        }
        private class Remove_Items : _Console
        {
            public override void Run()
            {
                INPUT.Render_Header("ADMIN");
                if (Menu.Menu_items.Count == 0)
                {
                    INPUT.Notice("[yellow]No items to remove. . .[/]");
                    Console_Manager.Previous();
                    return;
                }
                Menu.Item_Table();
                int choice = INPUT.Select(0, Menu.Menu_items.Count, "Select Item ID to Remove (0 to go back): ");
                if (choice != 0)
                {
                    Menu.Menu_items[choice - 1].Display();
                    if (INPUT.Confirm("Confirm Item Removal?"))
                    {
                        Menu.Menu_items.RemoveAt(choice - 1);
                    }
                }
                Console_Manager.Previous();

            } 
        }

    }

}
