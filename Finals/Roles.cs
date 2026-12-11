using System;
using Inv_Sys;
using Handler;
using Acc_Sys;
using Ord_Sys;
using Spectre.Console;

namespace FINAL_FINAL_PROJECT
{
    public class Customer : _Console
    {
        public override void Run()
        {
            INPUT.Render_Header("KIOSK");
            Claim_Board();                          

            string choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
                .Title("  [bold #F3AA2B]OPTIONS[/]")
                .AddChoices("Place Order", "Claim Order", "Staff Login")
            );

            switch (choice)
            {
                case "Place Order":
                    if (Menu.Menu_items.Count == 0)
                    {
                        INPUT.Notice("[yellow]No items available yet. . .[/]");
                    }
                    else { Console_Manager.Next(new Place_Order()); }
                    break;

                case "Claim Order":
                    Claim_Order();
                    break;

                case "Staff Login":
                    Account account = Accounts.Login();
                    if (account == null) { break; }

                    switch (account.Role)
                    {
                        case Role.Admin:
                            Console_Manager.Next(new Admin());
                            break;
                        case Role.Chef:
                            Console_Manager.Next(new Chef());
                            break;
                        case Role.Cashier:
                            Console_Manager.Next(new Cashier());
                            break;
                    }
                    break;
            }
        }

        private static void Claim_Board()
        {
            AnsiConsole.Write(new Rule("[bold #F3AA2B]CLAIM BOARD[/]").Centered());

            var table = new Table().Border(TableBorder.Rounded);
            table.Expand = true;
            table.AddColumn(new TableColumn("[bold red]AWAITING PAYMENT[/]").Centered());
            table.AddColumn(new TableColumn("[bold yellow]PREPARING[/]").Centered());
            table.AddColumn(new TableColumn("[bold green]READY TO CLAIM[/]").Centered());
            table.AddRow(
                Board_Cell("red", Order_Status.Unpaid),
                Board_Cell("yellow", Order_Status.Queued, Order_Status.Preparing),
                Board_Cell("green", Order_Status.Ready)
            );
            AnsiConsole.Write(table);
        }
        private static Markup Board_Cell(string color, params Order_Status[] status)
        {
            List<string> numbers = Orders.With_status(status)
                .Select(x => $"[bold {color}]#{x.Number:D3}[/]")
                .ToList();
            string content = numbers.Count > 0 ? string.Join("\n", numbers) : "[grey]None[/]";
            return new Markup(content).Centered();
        }

        private static void Claim_Order()
        {
            INPUT.Render_Header("CLAIM ORDER");
            Order order = Orders.Select("> Select your order number: ", Orders.With_status(Order_Status.Ready));
            if (order == null) { return; }

            order.Display();
            if (INPUT.Confirm("Claim this order?"))
            {
                order.Status = Order_Status.Claimed;
                INPUT.Notice("[yellow]Enjoy your meal![/]");
            }
        }

        private class Place_Order : _Console
        {
            private List<(Item item, int qty)> cart = new List<(Item item, int qty)>();

            public override void Run()
            {
                INPUT.Render_Header("PLACE ORDER");
                Display_Cart();
                string choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
                    .Title("  [bold #F3AA2B]OPTIONS[/]")
                    .AddChoices("Add Item", "Remove Item", "Checkout", "Cancel Order")
                );

                switch (choice)
                {
                    case "Add Item":
                        Add_Item();
                        break;

                    case "Remove Item":
                        Remove_Item();
                        break;

                    case "Checkout":
                        Confirm_Order();
                        break;

                    case "Cancel Order":
                        if (cart.Count == 0 || INPUT.Confirm("Discard your cart?"))
                        {
                            Console_Manager.Previous();
                        }
                        break;
                }
            }

            private void Display_Cart()
            {
                if (cart.Count == 0)
                {
                    AnsiConsole.MarkupLine("[grey]Your cart is empty.[/]");
                    return;
                }

                var table = new Table().Border(TableBorder.Rounded);
                table.AddColumns("Item", "Qty", "Price", "Subtotal");
                foreach (var (item, qty) in cart)
                {
                    table.AddRow(Markup.Escape(item.Name), $"{qty}", $"{item.Price:F2}", $"{item.Price * qty:F2}");
                }
                AnsiConsole.Write(table);

                double total = cart.Sum(x => x.item.Price * x.qty);
                AnsiConsole.MarkupLine($"[bold]Total:[/] [green]PHP {total:F2}[/]");
            }

            private void Add_Item()
            {
                INPUT.Render_Header("MENU");
                Menu.Item_Table();
                int id = INPUT.Select(0, Menu.Menu_items.Count, "Select Item ID (0 to go back): ");
                if (id == 0) { return; }
                int qty = INPUT.Select(1, 20, "Quantity (1-20): ");

                Item item = Menu.Menu_items[id - 1];
                int i = cart.FindIndex(x => x.item.Name == item.Name && x.item.Type == item.Type);
                if (i >= 0) { cart[i] = (cart[i].item, cart[i].qty + qty); }
                else { cart.Add((item, qty)); }

                // if missing ingredient
                string missing = Inventory.Check_Stock(cart);
                if (missing != null)
                {
                    if (i >= 0) { cart[i] = (cart[i].item, cart[i].qty - qty); }
                    else { cart.RemoveAt(cart.Count - 1); }
                    INPUT.Notice($"[red]Sorry, we don't have enough {Markup.Escape(missing)} for that. . .[/]");
                }
            }

            private void Remove_Item()
            {
                if (cart.Count == 0)
                {
                    INPUT.Notice("[yellow]Your cart is empty. . .[/]");
                    return;
                }
                var line = AnsiConsole.Prompt(
                    new SelectionPrompt<(Item item, int qty)>()
                    .Title("> Remove which item?")
                    .UseConverter(x => $"{Markup.Escape(x.item.Name)} x{x.qty}")
                    .AddChoices(cart)
                );
                cart.Remove(line);
            }

            private void Confirm_Order()
            {
                if (cart.Count == 0)
                {
                    INPUT.Notice("[yellow]Your cart is empty. . .[/]");
                    return;
                }
                if (!INPUT.Confirm("Place this order?")) { return; }

                Order order = Orders.Finalize(cart);
                INPUT.Render_Header("ORDER PLACED");
                order.Display();
                AnsiConsole.MarkupLine($"[bold yellow]Your order number is #{order.Number:D3}. Please pay at the cashier.[/]");
                INPUT.Pause();
                Console_Manager.Previous();
            }
        }
    }

    public class Chef : _Console
    {
        public override void Run()
        {
            INPUT.Render_Header("CHEF");
            Display_Queue();

            string choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
                .Title("  [bold #F3AA2B]OPTIONS[/]")
                .AddChoices("Start Preparing", "Mark Ready", "Return")
            );

            switch (choice)
            {
                case "Start Preparing":
                    Move(Order_Status.Queued, Order_Status.Preparing, "> Select order to prepare: ");
                    break;

                case "Mark Ready":
                    Move(Order_Status.Preparing, Order_Status.Ready, "> Select finished order: ");
                    break;

                case "Return":
                    Accounts.Current = null;
                    Console_Manager.Previous();
                    break;
            }
        }

        private void Display_Queue()
        {
            List<Order> queue = Orders.With_status(Order_Status.Queued, Order_Status.Preparing);
            if (queue.Count == 0)
            {
                AnsiConsole.MarkupLine("[grey]No orders in the queue.[/]");
                return;
            }

            var table = new Table().Border(TableBorder.Rounded);
            table.AddColumns("Order", "Status", "Items", "Placed");
            foreach (Order order in queue)
            {
                string items = string.Join("\n", order.Lines.Select(x => $"{x.Qty}x {Markup.Escape(x.Name)}"));
                table.AddRow($"#{order.Number:D3}", order.Status.ToString(), items, order.Created.ToString("hh:mm tt"));
            }
            AnsiConsole.Write(table);
        }

        private void Move(Order_Status from, Order_Status to, string title)
        {
            Order order = Orders.Select(title, Orders.With_status(from));
            if (order == null) { return; }
            order.Status = to;
        }
    }

    public class Cashier : _Console
    {
        public override void Run()
        {
            INPUT.Render_Header("CASHIER");
            AnsiConsole.MarkupLine(
                $"[grey]Unpaid: {Orders.With_status(Order_Status.Unpaid).Count} | " +
                $"In kitchen: {Orders.With_status(Order_Status.Queued, Order_Status.Preparing).Count} | " +
                $"Ready: {Orders.With_status(Order_Status.Ready).Count}[/]");

            string choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
                .Title("  [bold #F3AA2B]OPTIONS[/]")
                .AddChoices("Accept Payment", "Cancel Order", "Sales Chart", "Return")
            );

            switch (choice)
            {
                case "Accept Payment":
                    Accept_Payment();
                    break;

                case "Cancel Order":
                    Cancel_Order();
                    break;

                case "Sales Chart":
                    Console_Manager.Next(new Sales_Chart());
                    break;

                case "Return":
                    Accounts.Current = null;
                    Console_Manager.Previous();
                    break;
            }
        }

        private void Accept_Payment()
        {
            INPUT.Render_Header("PAYMENT");
            Order order = Orders.Select("> Select order to pay: ", Orders.With_status(Order_Status.Unpaid));
            if (order == null) { return; }

            INPUT.Render_Header("PAYMENT");
            order.Display();
            if (!INPUT.Confirm("Proceed to payment?")) { return; }

            double cash = AnsiConsole.Prompt(
                new TextPrompt<double>("> Enter cash received: ")
                .Validate(c => c >= order.Total
                    ? ValidationResult.Success()
                    : ValidationResult.Error("[red]Insufficient cash[/]"))
            );

            order.Cash = cash;
            order.Paid_On = DateTime.Now;
            order.Status = Order_Status.Queued;

            AnsiConsole.MarkupLine($"[bold]Change:[/] [green]PHP {cash - order.Total:F2}[/]");
            INPUT.Notice("[yellow]Payment accepted! Order sent to the kitchen.[/]");
        }

        private void Cancel_Order()
        {
            INPUT.Render_Header("CANCEL ORDER");
            Order order = Orders.Select("> Select unpaid order to cancel: ", Orders.With_status(Order_Status.Unpaid));
            if (order == null) { return; }

            order.Display();
            if (INPUT.Confirm("Cancel this order?"))
            {
                Orders.Cancel(order);
                INPUT.Notice("[yellow]Order cancelled. Ingredients returned to inventory.[/]");
            }
        }

        private class Sales_Chart : _Console
        {
            public override void Run()
            {
                INPUT.Render_Header("SALES");
                string choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
                    .Title("  [bold #F3AA2B]OPTIONS[/]")
                    .AddChoices("Daily", "Monthly", "Yearly", "Return")
                );
                if (choice == "Return")
                {
                    Console_Manager.Previous();
                    return;
                }

                List<Order> paid = Orders.All.Where(x => x.Paid_On != null && x.Status != Order_Status.Cancelled).ToList();
                DateTime today = DateTime.Today;
                var chart = new BarChart().Width(60).CenterLabel();
                double sum = 0;

                switch (choice)
                {
                    case "Daily":
                        chart.Label("[bold #F3AA2B]Daily Sales (Last 7 Days)[/]");
                        for (int i = 6; i >= 0; i--)
                        {
                            DateTime day = today.AddDays(-i);
                            double total = Total(paid.Where(x => x.Paid_On.Value.Date == day));
                            chart.AddItem(day.ToString("MMM dd"), total, Color.Cyan1);
                            sum += total;
                        }
                        break;

                    case "Monthly":
                        chart.Label($"[bold #F3AA2B]Monthly Sales ({today.Year})[/]");
                        for (int m = 1; m <= 12; m++)
                        {
                            double total = Total(paid.Where(x => x.Paid_On.Value.Year == today.Year && x.Paid_On.Value.Month == m));
                            chart.AddItem(new DateTime(today.Year, m, 1).ToString("MMM"), total, Color.Green);
                            sum += total;
                        }
                        break;

                    case "Yearly":
                        chart.Label("[bold #F3AA2B]Yearly Sales (Last 5 Years)[/]");
                        for (int y = today.Year - 4; y <= today.Year; y++)
                        {
                            double total = Total(paid.Where(x => x.Paid_On.Value.Year == y));
                            chart.AddItem($"{y}", total, Color.Yellow);
                            sum += total;
                        }
                        break;
                }

                INPUT.Render_Header($"{choice.ToUpper()} SALES");
                AnsiConsole.Write(chart);
                AnsiConsole.MarkupLine($"[bold]Total:[/] [green]PHP {sum:F2}[/]");
                INPUT.Pause();
            }

            private static double Total(IEnumerable<Order> orders)
            {
                return Math.Round(orders.Sum(x => x.Total), 2);
            }
        }
    }
}
