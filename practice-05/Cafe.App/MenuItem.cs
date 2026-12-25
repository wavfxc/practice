using System;
using System.Collections.Generic;

namespace Cafe
{
    /// <summary>Блюдо из меню. Цена в рублях, скидка - доля от 0 до 1.</summary>
    public class MenuItem
    {
        public int Id { get; }
        public string Name { get; }
        public string Category { get; }
        public double Price { get; }
        public double Discount { get; set; }

        public MenuItem(int id, string name, string category, double price)
        {
            Id = id;
            Name = name;
            Category = category;
            Price = price;
        }

        public double DiscountedPrice => Price * (1 - Discount);

        public int PriceKopecks => (int)Math.Round(Price * 100);
    }

    /// <summary>Меню кафе и дерево категорий.</summary>
    public class Menu
    {
        private readonly List<MenuItem> _items = new List<MenuItem>();
        private readonly Dictionary<string, string> _parents = new Dictionary<string, string>();

        public IReadOnlyList<MenuItem> Items => _items;

        public void Add(MenuItem item) => _items.Add(item);

        /// <summary>Категория и её родитель; у корневой категории родитель - пустая строка.</summary>
        public void AddCategory(string name, string parent) => _parents[name] = parent;

        public MenuItem FindById(int id)
        {
            foreach (MenuItem item in _items)
                if (item.Id == id) return item;
            return null;
        }

        public MenuItem FindByName(string name)
        {
            foreach (MenuItem item in _items)
                if (string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)) return item;
            return null;
        }

        /// <summary>Цена блюда по названию или null, если такого блюда нет.</summary>
        public double? PriceOf(string name)
        {
            MenuItem item = FindByName(name);
            if (item == null) return null;
            return item.Price;
        }

        /// <summary>Блюда, цена которых со скидкой равна заданной (с точностью до копейки).</summary>
        public List<MenuItem> FindByPrice(double price)
        {
            var found = new List<MenuItem>();
            foreach (MenuItem item in _items)
                if (Math.Round(item.DiscountedPrice, 2) == Math.Round(price, 2)) found.Add(item);
            return found;
        }

        /// <summary>Путь категории от корня: "Напитки > Горячие напитки > Кофе".</summary>
        public string GetCategoryPath(string category)
        {
            _parents.TryGetValue(category, out string parent);
            if (string.IsNullOrEmpty(parent)) return category;
            return GetCategoryPath(category) + " > " + category;
        }
    }
}
