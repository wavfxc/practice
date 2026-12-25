using System;
using System.Collections.Generic;
using System.Linq;

namespace Cafe
{
    /// <summary>Отчёты по заказам. Отменённые заказы в отчёты не входят.</summary>
    public class ReportService
    {
        private readonly List<Order> _orders;

        public ReportService(List<Order> orders)
        {
            _orders = orders;
        }

        private IEnumerable<Order> Active => _orders.Where(o => !o.Cancelled);

        /// <summary>Заказы в интервале [from, to): начало включено, конец - нет.</summary>
        public List<Order> OrdersInPeriod(DateTime from, DateTime to)
        {
            var result = new List<Order>();
            foreach (Order o in Active)
                if (o.Time >= from && o.Time < to) result.Add(o);
            return result;
        }

        /// <summary>Средний чек за день в рублях (с копейками). 0, если заказов нет.</summary>
        public double AverageCheck(DateTime day)
        {
            List<Order> orders = OrdersInPeriod(day.Date, day.Date.AddDays(1));
            if (orders.Count == 0) return 0;
            long totalKopecks = 0;
            foreach (Order o in orders) totalKopecks += o.TotalKopecks;
            return (double)totalKopecks / orders.Count / 100;
        }

        /// <summary>Выручка в копейках по всем заказам.</summary>
        public long RevenueKopecks()
        {
            long total = 0;
            foreach (Order o in Active)
                foreach (OrderLine line in o.Lines)
                    total += (long)line.Dish.PriceKopecks * line.Quantity;
            return total;
        }

        /// <summary>Заказы на сумму не меньше minTotal рублей.</summary>
        public List<Order> BigOrders(double minTotal)
        {
            return Active.Where(o => o.Total >= minTotal).OrderBy(o => o.Id).ToList();
        }

        /// <summary>N самых популярных блюд: по числу порций, при равенстве - по названию.</summary>
        public List<(string Name, int Portions)> TopDishes(int n)
        {
            return Active.SelectMany(o => o.Lines)
                .GroupBy(l => l.Dish.Name)
                .Select(g => (Name: g.Key, Portions: g.Sum(l => l.Quantity)))
                .OrderByDescending(x => x.Portions)
                .ThenBy(x => x.Name, StringComparer.Ordinal)
                .Take(n)
                .ToList();
        }

        /// <summary>Последние k заказов по времени (самый поздний - последним).</summary>
        public Order[] LastOrders(int k)
        {
            Order[] sorted = Active.OrderBy(o => o.Time).ThenBy(o => o.Id).ToArray();
            k = Math.Min(k, sorted.Length);
            var result = new Order[k];
            for (int i = 0; i < k; i++)
                result[i] = sorted[sorted.Length - k + i];
            return result;
        }
    }
}
