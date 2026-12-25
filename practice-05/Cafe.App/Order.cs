using System;
using System.Collections.Generic;

namespace Cafe
{
    /// <summary>Строка заказа: блюдо и количество порций.</summary>
    public class OrderLine
    {
        public MenuItem Dish { get; }
        public int Quantity { get; }

        public OrderLine(MenuItem dish, int quantity)
        {
            Dish = dish;
            Quantity = quantity;
        }

        public double Total => Dish.Price * Quantity;
    }

    /// <summary>Заказ за столиком.</summary>
    public class Order
    {
        public int Id { get; }
        public DateTime Time { get; }
        public int Table { get; }
        public bool Cancelled { get; set; }
        public List<OrderLine> Lines { get; private set; } = new List<OrderLine>();

        public Order(int id, DateTime time, int table)
        {
            Id = id;
            Time = time;
            Table = table;
        }

        public double Total
        {
            get
            {
                double sum = 0;
                foreach (OrderLine line in Lines) sum += line.Total;
                return sum;
            }
        }

        /// <summary>Сумма заказа в копейках.</summary>
        public long TotalKopecks
        {
            get
            {
                long sum = 0;
                foreach (OrderLine line in Lines) sum += (long)line.Dish.PriceKopecks * line.Quantity;
                return sum;
            }
        }

        /// <summary>Новый заказ с теми же блюдами: «повторить заказ».</summary>
        public Order Repeat(int newId, DateTime time)
        {
            var copy = new Order(newId, time, Table);
            copy.Lines = new List<OrderLine>(Lines);
            return copy;
        }
    }
}
