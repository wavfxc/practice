using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace Cafe.Tests
{
    public class OrderBookTests
    {
        [Fact]
        public void RemoveCancelled_TwoCancelled_RemovesThem()
        {
            Menu menu = TestData.Menu();
            var orders = new List<Order>
            {
                TestData.Order(menu, 1, "2026-12-01 09:00", (1, 1)),
                TestData.Order(menu, 2, "2026-12-01 10:00", (1, 1)),
                TestData.Order(menu, 3, "2026-12-01 11:00", (1, 1)),
                TestData.Order(menu, 4, "2026-12-01 12:00", (1, 1)),
            };
            orders[1].Cancelled = true;
            orders[2].Cancelled = true;

            int removed = OrderBook.RemoveCancelled(orders);

            Assert.Equal(2, removed);
            Assert.Equal(new[] { 1, 4 }, orders.ConvertAll(o => o.Id));
        }

        [Fact]
        public void Export_Text_FileContainsText()
        {
            string path = Path.Combine(Path.GetTempPath(), "cafe-test-" + Guid.NewGuid().ToString("N"), "report.txt");
            try
            {
                OrderBook.Export(path, "Средний чек: 553,00 руб.\n");
                Assert.Equal("Средний чек: 553,00 руб.\n", File.ReadAllText(path));
            }
            finally
            {
                Directory.Delete(Path.GetDirectoryName(path), true);
            }
        }

        [Fact]
        public async Task SaveAndCountAsync_ThreeOrders_FileHasThreeRows()
        {
            Menu menu = TestData.Menu();
            var orders = new List<Order>
            {
                TestData.Order(menu, 1, "2026-12-01 09:00", (1, 1)),
                TestData.Order(menu, 2, "2026-12-01 10:00", (1, 1)),
                TestData.Order(menu, 3, "2026-12-01 11:00", (1, 1)),
            };
            string path = Path.Combine(Path.GetTempPath(), "cafe-test-" + Guid.NewGuid().ToString("N"), "orders.txt");
            int oldLatency = OrderBook.CloudLatencyMs;
            OrderBook.CloudLatencyMs = 20;
            try
            {
                int saved = await OrderBook.SaveAndCountAsync(path, orders);
                Assert.Equal(3, saved);
            }
            finally
            {
                OrderBook.CloudLatencyMs = oldLatency;
                if (Directory.Exists(Path.GetDirectoryName(path))) Directory.Delete(Path.GetDirectoryName(path), true);
            }
        }

        [Fact]
        public void LoadDiscounts_RussianCulture_AppliesAllRates()
        {
            CultureInfo old = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("ru-RU");   // как в программе: разделитель дробной части - запятая
            try
            {
                DataLoader loader = TestData.Loader();
                Menu menu = loader.LoadMenu(TestData.DataFile("menu.csv"), TestData.DataFile("categories.csv"));
                int applied = loader.LoadDiscounts(TestData.DataFile("discounts.csv"), menu);
                Assert.Equal(3, applied);
                Assert.Equal(0.15, menu.FindById(4).Discount, 9);
            }
            finally
            {
                CultureInfo.CurrentCulture = old;
            }
        }
    }
}
