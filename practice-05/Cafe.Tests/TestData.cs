using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cafe.Tests
{
    /// <summary>Небольшое меню и заказы для тестов: данные собраны в коде, файлы не нужны.</summary>
    internal static class TestData
    {
        public static Menu Menu()
        {
            var menu = new Menu();
            menu.Add(new MenuItem(1, "Американо", "Кофе", 150.00));
            menu.Add(new MenuItem(2, "Капучино", "Кофе", 190.00));
            menu.Add(new MenuItem(4, "Чай чёрный", "Чай", 89.00));
            menu.Add(new MenuItem(8, "Сырники", "Завтраки", 240.00));
            menu.Add(new MenuItem(15, "Торт Наполеон целый", "Сезонное", 3500.00));
            menu.AddCategory("Кофе", "Горячие напитки");
            menu.AddCategory("Чай", "Горячие напитки");
            menu.AddCategory("Горячие напитки", "Напитки");
            menu.AddCategory("Напитки", "");
            menu.AddCategory("Завтраки", "Кухня");
            menu.AddCategory("Кухня", "");
            return menu;
        }

        public static Order Order(Menu menu, int id, string time, params (int Dish, int Qty)[] lines)
        {
            var order = new Order(id, DateTime.Parse(time, System.Globalization.CultureInfo.InvariantCulture), 1);
            foreach (var (dish, qty) in lines) order.Lines.Add(new OrderLine(menu.FindById(dish), qty));
            return order;
        }

        public static string DataFile(string name) => Path.Combine(AppContext.BaseDirectory, "data", name);

        public static DataLoader Loader() => new DataLoader(NullLogger.Instance);
    }
}
