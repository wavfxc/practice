using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Extensions.Logging;

namespace Cafe
{
    /// <summary>Чтение файлов из папки data. Формат: CSV с разделителем ';' и строкой заголовка.</summary>
    public class DataLoader
    {
        private readonly ILogger _log;

        public DataLoader(ILogger log)
        {
            _log = log;
        }

        /// <summary>menu.csv: id;name;category;price (цена с точкой: 150.00).</summary>
        public Menu LoadMenu(string menuPath, string categoriesPath)
        {
            var menu = new Menu();
            foreach (string[] f in ReadRows(menuPath))
                menu.Add(new MenuItem(int.Parse(f[0]), f[1], f[2], double.Parse(f[3], CultureInfo.InvariantCulture)));
            foreach (string[] f in ReadRows(categoriesPath))
                menu.AddCategory(f[0], f[1]);
            _log.LogInformation("Меню: {Count} блюд", menu.Items.Count);
            return menu;
        }

        /// <summary>discounts.csv: id;rate (доля: 0.15). Неверная строка пропускается с предупреждением.</summary>
        public int LoadDiscounts(string path, Menu menu)
        {
            int applied = 0;
            int row = 1;
            foreach (string[] f in ReadRows(path))
            {
                row++;
                try
                {
                    MenuItem item = menu.FindById(int.Parse(f[0]));
                    double rate = double.Parse(f[1], CultureInfo.InvariantCulture);
                    if (item == null || rate < 0 || rate >= 1)
                    {
                        _log.LogWarning("{File}, строка {Row}: скидка пропущена", Path.GetFileName(path), row);
                        continue;
                    }
                    item.Discount = rate;
                    applied++;
                }
                catch (FormatException)
                {
                    _log.LogWarning("{File}, строка {Row}: не разобрано '{Text}'", Path.GetFileName(path), row, f[1]);
                }
            }
            _log.LogInformation("Скидки: применено {Count}", applied);
            return applied;
        }

        /// <summary>orders.csv: order;date;time;table;dish;qty;status. Строки одного заказа идут подряд.</summary>
        public List<Order> LoadOrders(string path, Menu menu)
        {
            string[] lines = File.ReadAllLines(path);
            var orders = new List<Order>();
            Order current = null;
            int read = 0;
            for (int i = 1; i < lines.Length - 1; i++)
            {
                if (lines[i].Length == 0) continue;
                read++;
                string[] f = lines[i].Split(';');
                int id = int.Parse(f[0]);
                if (current == null || current.Id != id)
                {
                    DateTime time = DateTime.ParseExact(f[1] + " " + f[2], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                    current = new Order(id, time, int.Parse(f[3]));
                    current.Cancelled = f[6] == "cancelled";
                    orders.Add(current);
                }
                MenuItem dish = menu.FindById(int.Parse(f[4]));
                if (dish == null)
                {
                    _log.LogWarning("{File}, строка {Row}: блюда {Dish} нет в меню", Path.GetFileName(path), i + 1, f[4]);
                    continue;
                }
                current.Lines.Add(new OrderLine(dish, int.Parse(f[5])));
            }
            int total = 0;
            for (int i = 1; i < lines.Length; i++)
                if (lines[i].Length > 0) total++;
            _log.LogInformation("{File}: строк данных {Total}, прочитано {Read}, заказов {Count}", Path.GetFileName(path), total, read, orders.Count);
            return orders;
        }

        private static IEnumerable<string[]> ReadRows(string path)
        {
            string[] lines = File.ReadAllLines(path);
            for (int i = 1; i < lines.Length; i++)
                if (lines[i].Length > 0) yield return lines[i].Split(';');
        }
    }
}
