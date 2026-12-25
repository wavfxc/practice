using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Cafe
{
    /// <summary>Консольная программа учёта заказов кафе. Команда - в аргументах или из меню.</summary>
    internal static class Program
    {
        private static readonly string[] TimeFormats = { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd" };

        private static async Task<int> Main(string[] args)
        {
            // Отчёты печатаются с русскими разделителями: 1 234,50
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");

            string baseDir = AppContext.BaseDirectory;
            using var logs = new FileLoggerProvider(Path.Combine(baseDir, "logs", "cafe.log"));
            using ILoggerFactory factory = LoggerFactory.Create(b => b.AddProvider(logs).SetMinimumLevel(LogLevel.Information));
            ILogger log = factory.CreateLogger("Cafe");
            log.LogInformation("Запуск: {Args}", string.Join(" ", args));

            string data = Path.Combine(baseDir, "data");
            var loader = new DataLoader(log);
            Menu menu = loader.LoadMenu(Path.Combine(data, "menu.csv"), Path.Combine(data, "categories.csv"));
            loader.LoadDiscounts(Path.Combine(data, "discounts.csv"), menu);
            List<Order> orders = loader.LoadOrders(Path.Combine(data, "orders.csv"), menu);

            if (args.Length > 0) return await RunAsync(args, menu, orders, loader, baseDir);

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("1 день <дата>   2 период <с> <по>   3 топ <N>   4 крупные <сумма>");
                Console.WriteLine("5 цена со скидкой <цена>   6 блюдо <название>   7 категория <блюдо>");
                Console.WriteLine("8 последние <k>   9 убрать отменённые   10 повторить <заказ>");
                Console.WriteLine("11 выручка за 2025 год   12 экспорт <дата>   13 сохранить в облако   14 скидки   0 выход");
                Console.Write("> ");
                string line = Console.ReadLine();
                if (line == null || line.Trim() == "0") return 0;
                string[] parts = line.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                var command = new List<string> { parts[0] };
                if (parts.Length > 1) command.AddRange(SplitArgs(parts[0], parts[1]));
                await RunAsync(command.ToArray(), menu, orders, loader, baseDir);
            }
        }

        /// <summary>Команда 2 принимает две даты со временем, остальные - один аргумент целиком.</summary>
        private static IEnumerable<string> SplitArgs(string command, string rest)
        {
            if (command != "2") return new[] { rest };
            string[] words = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return words.Length == 4 ? new[] { words[0] + " " + words[1], words[2] + " " + words[3] } : words;
        }

        private static async Task<int> RunAsync(string[] a, Menu menu, List<Order> orders, DataLoader loader, string baseDir)
        {
            var reports = new ReportService(orders);
            switch (a[0])
            {
                case "1":
                    DateTime day = ParseTime(a[1]);
                    List<Order> dayOrders = reports.OrdersInPeriod(day, day.AddDays(1));
                    Console.WriteLine($"{day:dd.MM.yyyy}: заказов {dayOrders.Count}, средний чек {reports.AverageCheck(day):F2} руб.");
                    break;
                case "2":
                    foreach (Order o in reports.OrdersInPeriod(ParseTime(a[1]), ParseTime(a[2])))
                        Console.WriteLine($"{o.Id} {o.Time:dd.MM HH:mm} стол {o.Table}: {o.Total:F2} руб.");
                    break;
                case "3":
                    foreach (var (name, portions) in reports.TopDishes(int.Parse(a[1])))
                        Console.WriteLine($"{name}: {portions} порц.");
                    break;
                case "4":
                    foreach (Order o in reports.BigOrders(ParseMoney(a[1])))
                        Console.WriteLine($"{o.Id}: {o.Total:F2} руб.");
                    break;
                case "5":
                    List<MenuItem> found = menu.FindByPrice(ParseMoney(a[1]));
                    if (found.Count == 0) Console.WriteLine("Не найдено");
                    foreach (MenuItem item in found) Console.WriteLine($"{item.Name}: {item.DiscountedPrice:F2} руб.");
                    break;
                case "6":
                    double? price = menu.PriceOf(a[1]);
                    Console.WriteLine(price == null ? "Нет такого блюда" : $"{a[1]}: {price:F2} руб.");
                    break;
                case "7":
                    MenuItem dish = menu.FindByName(a[1]);
                    Console.WriteLine(dish == null ? "Нет такого блюда" : menu.GetCategoryPath(dish.Category));
                    break;
                case "8":
                    foreach (Order o in reports.LastOrders(int.Parse(a[1])))
                        Console.WriteLine($"{o.Id} {o.Time:dd.MM HH:mm}");
                    break;
                case "9":
                    int removed = OrderBook.RemoveCancelled(orders);
                    Console.WriteLine($"Удалено отменённых: {removed}, осталось заказов: {orders.Count}");
                    break;
                case "10":
                    Order original = orders.Find(o => o.Id == int.Parse(a[1]));
                    if (original == null) { Console.WriteLine("Нет такого заказа"); break; }
                    Order copy = original.Repeat(orders.Count + 9000, DateTime.Now);
                    copy.Lines.Add(new OrderLine(menu.Items[0], 1));   // в новый заказ добавили ещё одно блюдо
                    Console.WriteLine($"Заказ {original.Id}: {original.Lines.Count} поз., {original.Total:F2} руб.");
                    Console.WriteLine($"Новый заказ: {copy.Lines.Count} поз., {copy.Total:F2} руб.");
                    break;
                case "11":
                    List<Order> archive = loader.LoadOrders(Path.Combine(baseDir, "data", "archive-2025.csv"), menu);
                    long kopecks = new ReportService(archive).RevenueKopecks();
                    Console.WriteLine($"Выручка за 2025 год: {kopecks / 100.0:N2} руб.");
                    break;
                case "12":
                    DateTime reportDay = ParseTime(a[1]);
                    string path = Path.Combine(baseDir, "reports", $"day-{reportDay:yyyy-MM-dd}.txt");
                    OrderBook.Export(path, $"Отчёт за {reportDay:dd.MM.yyyy}\nСредний чек: {reports.AverageCheck(reportDay):F2} руб.\n");
                    Console.WriteLine($"Отчёт: {path}, байт: {new FileInfo(path).Length}");
                    break;
                case "13":
                    int saved = await OrderBook.SaveAndCountAsync(Path.Combine(baseDir, "cloud", "orders.txt"), orders);
                    Console.WriteLine($"В облаке заказов: {saved} из {orders.Count}");
                    break;
                case "14":
                    foreach (MenuItem item in menu.Items)
                        if (item.Discount > 0) Console.WriteLine($"{item.Name}: {item.Price:F2} -> {item.DiscountedPrice:F2} руб.");
                    break;
                default:
                    Console.WriteLine("Неизвестная команда");
                    return 2;
            }
            return 0;
        }

        private static DateTime ParseTime(string text) =>
            DateTime.ParseExact(text.Trim(), TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None);

        /// <summary>Сумма с точкой или запятой: 75.65 и 75,65.</summary>
        private static double ParseMoney(string text) =>
            double.Parse(text.Trim().Replace(',', '.'), CultureInfo.InvariantCulture);
    }
}
