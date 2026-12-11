using Spectre.Console;
using System;
using System.Numerics;
using System.Text.Json.Serialization;
using Handler;
using System.Reflection.Metadata.Ecma335;

namespace Inv_Sys
{
	public class Inventory
	{
		public static List<Ingredient> Current_Inventory = new List<Ingredient>();

        public static int Find(string name)
        {
            return Current_Inventory.FindIndex(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        // Check for missing ingredient
        public static string Check_Stock(List<(Item item, int qty)> cart)
        {
            var need = new Dictionary<string, double>();
            foreach (var (item, qty) in cart)
            {
                foreach (Ingredient recipe in item.ingredients)
                {
                    need[recipe.Name] = need.GetValueOrDefault(recipe.Name) + (recipe.Amount * qty);
                }
            }
            foreach (var pair in need)
            {
                int i = Find(pair.Key);
                if (i < 0 || Current_Inventory[i].Amount < pair.Value)
                {
                    return pair.Key;
                }
            }
            return null;
        }

        public static void Add_To_Inventory()
        {
            INPUT.Render_Header("Add Stock");
            if (Current_Inventory.Count == 0)
            {
                INPUT.Notice("[yellow]Add Ingredients first. . .[/]");
                return;
            }
            Ingredient ingredient = AnsiConsole.Prompt(
                new SelectionPrompt<Ingredient>()
                .PageSize(10)
                .Title("Ingredients: ")
                .UseConverter(item => $"{Markup.Escape(item.Name)} ({item.Per_Case}/{item.Unit}): {item.Amount} {item.Unit}")
                .EnableSearch()
                .AddChoices(Current_Inventory)
                );

            int i = Find(ingredient.Name);
            ingredient.Add_Case();
            Current_Inventory[i] = ingredient;
        }

	}


	public struct Ingredient
	{
		public string Name { get; }
		public string Unit { get; init; }
		public double Amount { get; set; }
		public double Per_Case { get; set; }

        // for save/system
        [JsonConstructor]
        public Ingredient(string name, string unit, double amount, double per_case)
        {
            Name = name;
            Unit = unit;
            Amount = amount;
            Per_Case = per_case;
        }

		public Ingredient()
		{
            INPUT.Render_Header("ADD INGREDIENT");
            Amount = 0;
			Name = AnsiConsole.Prompt(
                new TextPrompt<string>("> Enter ingredient name")
                .Validate(n => Inventory.Find(n.Trim()) >= 0
                    ? ValidationResult.Error("[red]Ingredient already exists[/]")
                    : ValidationResult.Success())
                ).Trim();
			Unit = AnsiConsole.Prompt(
				new SelectionPrompt<string>()
				.Title("> Select Units Per: ")
				.AddChoices("mL", "oz", "pcs")
			);

			if (Unit == "pcs")
			{
                Per_Case = AnsiConsole.Ask<int>($"> Enter the {Unit} per Container: ");
            }
			else
			{
				Per_Case = AnsiConsole.Ask<double>($"> Enter the {Unit} per Container: ");
			}
            Inventory.Current_Inventory.Add(this);
		}
        public void Set_Amount()
        {
            this.Display();
            if (Unit == "pcs")
            {
                Amount = AnsiConsole.Ask<int>($"> Enter the {Unit} needed: ");
            }
            else
            {
                Amount = AnsiConsole.Ask<double>($"> Enter the {Unit} needed: ");
            }
        }
        public void Add_Case()
        {
            INPUT.Render_Header("ADD INGREDIENT CASE");
            this.Display();
            int multiply = AnsiConsole.Ask<int>($"> Enter the amount of cases ({Per_Case} {Unit}/Case): ");
            Amount += (multiply * Per_Case);
        }
        public void Display()
        {
            string content = $"""
                [bold]Name:[/] {Markup.Escape(Name)}
                [bold]Amount:[/] [green]{Amount:F2}[/]{Unit}
                """;

            var panel = new Panel(content)
                .Header("[bold cyan] Ingredient Details [/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.LightCyan1);

            AnsiConsole.Write(panel);
        }
	}

    public class Menu
    {
        public static List<Item> Menu_items = new List<Item>();
        public static void Sort_Items()
        {
            var order = new List<string> { "Food", "Drink", "Extra" };
            Menu_items = Menu_items
                .OrderBy(x => order.IndexOf(x.Type))
                .ThenBy(x => x.Name)
                .ToList();

            // IDs are the position in the list + 1
            for (int i = 0; i < Menu_items.Count; i++)
            {
                Item temp = Menu_items[i];
                temp.ID = i + 1;
                Menu_items[i] = temp;
            }
        }
        public static void Item_Table()
        {
            Sort_Items();
            //------------------------------------------//
            #region FOOD TABLE
            var table_food = new Table();
            table_food.AddColumns("Food", "Price", "ID");

            foreach (Item item in Menu_items.Where(x => x.Type.Equals("Food", StringComparison.OrdinalIgnoreCase)))
            {
                table_food.AddRow(Markup.Escape(item.Name), $"{item.Price:F2}", $"{item.ID}");
            }
            
            #endregion
            //------------------------------------------//
            #region DRINK TABLE
            var table_drink = new Table();
            table_drink.AddColumns("Drink", "Price", "ID");
            foreach (Item item in Menu_items.Where(x => x.Type.Equals("Drink", StringComparison.OrdinalIgnoreCase)))
            {
                table_drink.AddRow(Markup.Escape(item.Name), $"{item.Price:F2}", $"{item.ID}");
            }


            #endregion
            //------------------------------------------//
            #region EXTRA TABLE
            var table_extra = new Table();
            table_extra.AddColumns("Extra", "Price", "ID");
            foreach (Item item in Menu_items.Where(x => x.Type.Equals("Extra", StringComparison.OrdinalIgnoreCase)))
            {
                table_extra.AddRow(Markup.Escape(item.Name), $"{item.Price:F2}", $"{item.ID}");
            }


            #endregion
            //------------------------------------------//
            var table_items = new Columns
            (
                table_food,
                new Markup(""),
                table_drink,
                new Markup(""),
                table_extra
            );

            var panel = new Panel(table_items)
                .Header("[bold #F3AA2B]  Menu Items  [/]")
                .HeaderAlignment(Justify.Center)
                .BorderColor(Color.LightGreen);
            AnsiConsole.Write(panel);

        }

    }

	public struct Item
	{
        public string Name;
        public string Type;
        public float Price;
        public int ID;
        public List<Ingredient> ingredients  = new List<Ingredient>();

        // Used by Save/Load (no prompts)
        [JsonConstructor]
        public Item(string name, string type, float price, List<Ingredient> ingredients)
        {
            Name = name;
            Type = type;
            Price = price;
            ID = 0;
            this.ingredients = ingredients;
        }

        public Item()
        {
            INPUT.Render_Header("ADD ITEM");
            Type = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                .Title("> Select Item Type: ")
                .AddChoices("Food", "Drink", "Extra")
            );
            Name = AnsiConsole.Ask<string>($"> Enter the {Type} name: ");
            Price = AnsiConsole.Ask<float>("> Enter the price: ");

            Add_Ingredient();

            AnsiConsole.Clear();
            switch (INPUT.Confirm("Confirm Item?"))
            {
                case true:
                    Menu.Menu_items.Add(this);
                    AnsiConsole.MarkupLine("[yellow]Item Added![/]");
                    INPUT.Pause();
                    break;
                case false:
                    AnsiConsole.MarkupLine("[yellow]Item Cancelled.[/]");
                    INPUT.Pause();
                    break;
            }
        }

        // Item is a struct: the caller has to put the modified copy back in the list
        public void Modify()
        {
            while (true) { 
                INPUT.Render_Header("MODIFY ITEM");
                Display();
                string choice = AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                    .Title("Modify")
                    .AddChoices("Name", "Price", "Ingredients", "Exit")
                    );
                if (choice == "Exit") { break; }
                if (choice == "Name") {Name = AnsiConsole.Ask<string>($"> Enter the {Type} name: "); }
                if (choice == "Price") {Price = AnsiConsole.Ask<float>("> Enter the price: "); }
                if (choice == "Ingredients")
                {
                    choice = AnsiConsole.Prompt(
                        new SelectionPrompt<string>()
                        .AddChoices("Add", "Remove", "Modify Amount")
                        );
                    if (choice == "Add")
                    {
                        Add_Ingredient();
                    }
                    else if (ingredients.Count == 0)
                    {
                        INPUT.Notice("[yellow]No ingredients to change. . .[/]");
                    }
                    else
                    {
                        Ingredient ingredient = AnsiConsole.Prompt(
                            new SelectionPrompt<Ingredient>()
                            .UseConverter(item => $"{Markup.Escape(item.Name)}: {item.Amount} {item.Unit}")
                            .AddChoices(ingredients)
                            );
                        int i = ingredients.IndexOf(ingredient);
                        if (choice == "Remove") { ingredients.RemoveAt(i); }
                        if (choice == "Modify Amount") { ingredient.Set_Amount(); ingredients[i] = ingredient; }


                    }
                }
            }
        }

        public void Add_Ingredient()
        {
            while (true)
            {
                INPUT.Render_Header("Add Ingredients");
                Ingredient ingredient = AnsiConsole.Prompt(
                new SelectionPrompt<Ingredient>()
                .PageSize(10)
                .Title("Ingredients: ")
                .UseConverter(item => $"{Markup.Escape(item.Name)}")
                .EnableSearch()
                .AddChoices(Inventory.Current_Inventory)
                );

                if (ingredients.Any(x => x.Name == ingredient.Name))
                {
                    INPUT.Notice("[yellow]Ingredient is already in this item. Use Modify Amount instead.[/]");
                }
                else
                {
                    ingredient.Set_Amount();
                    ingredients.Add(ingredient);
                }
                bool confirm = INPUT.Confirm("Add More?");
                if (!confirm) { break; }
            }
        }
        public void Display()
        {
            string ingredientList = ingredients.Count > 0
                ? string.Join("\n", ingredients.Select(i => $"  - {Markup.Escape(i.Name)}: {i.Amount} {i.Unit}"))
                : "  [grey]None[/]";
            string content = $"""
                [bold]Name:[/] {Markup.Escape(Name)}
                [bold]Type:[/] {Type}
                [bold]Price:[/] [green]PHP {Price:F2}[/]
                [bold]Ingredients:[/]
                {ingredientList}
                """;

            var panel = new Panel(content)
                .Header("[bold cyan] Item Details [/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.LightCyan1);

            AnsiConsole.Write(panel);
        }
        
    }

}
