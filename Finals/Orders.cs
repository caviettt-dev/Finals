using Spectre.Console;
using System;
using System.Text.Json.Serialization;
using Inv_Sys;
using Handler;

namespace Ord_Sys
{
    public enum Order_Status { Unpaid, Queued, Preparing, Ready, Claimed, Cancelled }

    public class Ingredient_Use
    {
        public string Name { get; set; } = "";
        public double Amount { get; set; }
    }

    public class Order_Line
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public double Price { get; set; }
        public int Qty { get; set; }
        // what was used in inventory (remember this)
        public List<Ingredient_Use> Used { get; set; } = new List<Ingredient_Use>();

        [JsonIgnore]
        public double Subtotal => Price * Qty;
    }

    public class Order
    {
        public int Number { get; set; }
        public Order_Status Status { get; set; }
        public DateTime Created { get; set; }
        public DateTime? Paid_On { get; set; }
        public double Cash { get; set; }
        public List<Order_Line> Lines { get; set; } = new List<Order_Line>();

        [JsonIgnore]
        public double Total => Math.Round(Lines.Sum(x => x.Subtotal), 2);

        public void Display()
        {
            string lines = string.Join("\n", Lines.Select(x => $"  {x.Qty}x {Markup.Escape(x.Name)} - PHP {x.Subtotal:F2}"));
            string content = $"""
                [bold]Order:[/] #{Number:D3}
                [bold]Status:[/] {Status}
                [bold]Items:[/]
                {lines}
                [bold]Total:[/] [green]PHP {Total:F2}[/]
                """;

            var panel = new Panel(content)
                .Header("[bold cyan] Order Details [/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.LightCyan1);

            AnsiConsole.Write(panel);
        }
    }

    public class Orders
    {
        public static List<Order> All = new List<Order>();
        public static int Last_Number = 0;

        public static List<Order> With_status(params Order_Status[] status)
        {
            return All.Where(x => status.Contains(x.Status)).OrderBy(x => x.Created).ToList();
        }

        public static Order Finalize(List<(Item item, int qty)> cart)
        {
            Order order = new Order
            {
                Number = ++Last_Number,
                Status = Order_Status.Unpaid,
                Created = DateTime.Now
            };

            foreach (var (item, qty) in cart)
            {
                Order_Line line = new Order_Line
                {
                    Name = item.Name,
                    Type = item.Type,
                    Price = Math.Round(item.Price, 2),
                    Qty = qty
                };

                foreach (Ingredient recipe in item.ingredients)
                {
                    double used = recipe.Amount * qty;
                    line.Used.Add(new Ingredient_Use { Name = recipe.Name, Amount = used });

                    int i = Inventory.Find(recipe.Name);
                    if (i >= 0)
                    {
                        Ingredient stock = Inventory.Current_Inventory[i];
                        stock.Amount -= used;
                        Inventory.Current_Inventory[i] = stock;
                    }
                }
                order.Lines.Add(line);
            }
            All.Add(order);
            return order;
        }

        public static void Cancel(Order order)
        {
            foreach (Order_Line line in order.Lines)
            {
                foreach (Ingredient_Use use in line.Used)
                {
                    int i = Inventory.Find(use.Name);
                    if (i < 0) { continue; }

                    Ingredient stock = Inventory.Current_Inventory[i];
                    stock.Amount += use.Amount;
                    Inventory.Current_Inventory[i] = stock;
                }
            }
            order.Status = Order_Status.Cancelled;
        }

        public static string Description(Order order)
        {
            return $"#{order.Number:D3}  PHP {order.Total:F2}  ({order.Lines.Sum(x => x.Qty)} items)";
        }

        public static Order Select(string title, List<Order> list)
        {
            if (list.Count == 0)
            {
                INPUT.Notice("[yellow]No orders available. . .[/]");
                return null;
            }

            int number = AnsiConsole.Prompt(
                new SelectionPrompt<int>()
                .Title(title)
                .PageSize(10)
                .UseConverter(n => n == 0 ? "[grey]Back[/]" : Description(list.First(x => x.Number == n)))
                .AddChoices(list.Select(x => x.Number).Prepend(0))
            );
            return number == 0 ? null : list.First(x => x.Number == number);
        }
    }
}
