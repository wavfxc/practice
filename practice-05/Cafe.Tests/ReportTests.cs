using System;
using System.Collections.Generic;
using Xunit;

namespace Cafe.Tests
{
    public class ReportTests
    {
        private static ReportService Reports(out Menu menu)
        {
            menu = TestData.Menu();
            var orders = new List<Order>
            {
                TestData.Order(menu, 1, "2026-12-01 09:00", (1, 1)),            // 150.00
                TestData.Order(menu, 2, "2026-12-01 12:00", (2, 2), (4, 1)),    // 469.00
                TestData.Order(menu, 3, "2026-12-01 18:30", (8, 1)),            // 240.00
                TestData.Order(menu, 4, "2026-12-02 10:00", (1, 3)),            // 450.00
                TestData.Order(menu, 5, "2026-12-03 10:00", (8, 6)),            // 1440.00
            };
            return new ReportService(orders);
        }

        [Fact]
        public void OrdersInPeriod_HalfOpenInterval_EndExcluded()
        {
            ReportService reports = Reports(out _);
            List<Order> result = reports.OrdersInPeriod(new DateTime(2026, 12, 1, 9, 0, 0), new DateTime(2026, 12, 1, 12, 0, 0));
            Assert.Equal(new[] { 1 }, result.ConvertAll(o => o.Id));
        }

        [Fact]
        public void OrdersInPeriod_WholeDay_OnlyThatDay()
        {
            ReportService reports = Reports(out _);
            List<Order> result = reports.OrdersInPeriod(new DateTime(2026, 12, 2), new DateTime(2026, 12, 3));
            Assert.Equal(new[] { 4 }, result.ConvertAll(o => o.Id));
        }

        [Fact]
        public void AverageCheck_ThreeOrders_WithKopecks()
        {
            ReportService reports = Reports(out _);
            // (150 + 469 + 240) / 3 = 286.333...
            Assert.Equal(286.33, reports.AverageCheck(new DateTime(2026, 12, 1)), 2);
        }

        [Fact]
        public void AverageCheck_NoOrders_Zero()
        {
            ReportService reports = Reports(out _);
            Assert.Equal(0, reports.AverageCheck(new DateTime(2026, 1, 1)), 9);
        }

        [Fact]
        public void BigOrders_ThresholdEqualsTotal_Included()
        {
            ReportService reports = Reports(out _);
            List<Order> result = reports.BigOrders(450.00);
            Assert.Equal(new[] { 2, 4, 5 }, result.ConvertAll(o => o.Id));
        }

        [Fact]
        public void TopDishes_Two_MostPortionsFirst()
        {
            ReportService reports = Reports(out _);
            var top = reports.TopDishes(2);
            Assert.Equal(("Сырники", 7), top[0]);
            Assert.Equal(("Американо", 4), top[1]);
        }

        [Fact]
        public void LastOrders_Two_LatestAtEnd()
        {
            ReportService reports = Reports(out _);
            Order[] last = reports.LastOrders(2);
            Assert.Equal(new[] { 4, 5 }, Array.ConvertAll(last, o => o.Id));
        }

        [Fact]
        public void RevenueKopecks_LargeOrders_NoOverflow()
        {
            Menu menu = TestData.Menu();
            var orders = new List<Order>
            {
                TestData.Order(menu, 1, "2025-03-08 10:00", (15, 4000)),   // 14 000 000 руб.
                TestData.Order(menu, 2, "2025-05-09 11:00", (15, 3000)),   // 10 500 000 руб.
            };
            Assert.Equal(2_450_000_000L, new ReportService(orders).RevenueKopecks());
        }
    }
}
