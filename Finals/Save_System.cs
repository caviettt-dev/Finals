using Spectre.Console;
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Acc_Sys;
using Inv_Sys;
using Ord_Sys;

namespace Save_Sys
{
    public class Save_Data
    {
        public List<Account> Accounts { get; set; } = new List<Account>();
        public List<Ingredient> Current_Inventory { get; set; } = new List<Ingredient>();
        public List<Item> Menu_items { get; set; } = new List<Item>();
        public List<Order> Orders { get; set; } = new List<Order>();
        public int Last_Order_Number { get; set; }
    }

    public class Data_Manager
    {
        public static readonly string File_Path = Path.Combine(AppContext.BaseDirectory, "kiosk_data.json");

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            IncludeFields = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static void Save()
        {
            try
            {
                Save_Data data = new Save_Data
                {
                    Accounts = Accounts.All,
                    Current_Inventory = Inventory.Current_Inventory,
                    Menu_items = Menu.Menu_items,
                    Orders = Orders.All,
                    Last_Order_Number = Orders.Last_Number
                };
                File.WriteAllText(File_Path, JsonSerializer.Serialize(data, Options));
            }
            catch (IOException e)
            {
                AnsiConsole.MarkupLine($"[red]Save failed: {Markup.Escape(e.Message)}[/]");
            }
        }

        public static bool Load()
        {
            if (!File.Exists(File_Path)) { return false; }

            try
            {
                Save_Data data = JsonSerializer.Deserialize<Save_Data>(File.ReadAllText(File_Path), Options);
                if (data == null || !data.Accounts.Any(x => x.Role == Role.Admin))
                {
                    throw new InvalidDataException("Save file has no Admin account.");
                }

                Accounts.All = data.Accounts;
                Inventory.Current_Inventory = data.Current_Inventory;
                Menu.Menu_items = data.Menu_items;
                Menu.Sort_Items();
                Orders.All = data.Orders;
                Orders.Last_Number = Math.Max(data.Last_Order_Number, data.Orders.Count == 0 ? 0 : data.Orders.Max(x => x.Number));

                if (Accounts.Current != null)
                {
                    Accounts.Current = Accounts.All.FirstOrDefault(x => x.Username == Accounts.Current.Username);
                }
                return true;
            }
            catch (Exception e)
            {
                AnsiConsole.MarkupLine($"[red]Load failed: {Markup.Escape(e.Message)}[/]");
                Console.ReadKey();
                return false;
            }
        }
    }
}
