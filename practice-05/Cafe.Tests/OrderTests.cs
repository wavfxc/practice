using System;
using System.Collections.Generic;
using Xunit;

namespace Cafe.Tests
{
    public class OrderTests
    {
        [Fact]
        public void Total_TwoLines_Sum()
        {
            Menu menu = TestData.Menu();
            Order order = TestData.Order(menu, 1, "2026-12-01 10:00", (1, 2), (4, 1));
            Assert.Equal(389.00, order.Total, 9);
        }

        [Fact]
        public void Repeat_AddLineToCopy_OriginalUnchanged()
        {
            Menu menu = TestData.Menu();
            Order original = TestData.Order(menu, 1, "2026-12-01 10:00", (1, 1));
            Order copy = original.Repeat(2, new DateTime(2026, 12, 2, 10, 0, 0));
            copy.Lines.Add(new OrderLine(menu.FindById(2), 1));
            Assert.Single(original.Lines);
            Assert.Equal(2, copy.Lines.Count);
        }

        [Fact]
        public void LoadOrders_DataFile_AllOrdersLoaded()
        {
            Menu menu = TestData.Loader().LoadMenu(TestData.DataFile("menu.csv"), TestData.DataFile("categories.csv"));
            List<Order> orders = TestData.Loader().LoadOrders(TestData.DataFile("orders.csv"), menu);
            Assert.Equal(27, orders.Count);
            Assert.Equal(1027, orders[orders.Count - 1].Id);
        }

        [Fact]
        public void LoadOrders_UnknownDish_LineSkipped()
        {
            Menu menu = TestData.Loader().LoadMenu(TestData.DataFile("menu.csv"), TestData.DataFile("categories.csv"));
            List<Order> orders = TestData.Loader().LoadOrders(TestData.DataFile("orders.csv"), menu);
            Order order = orders.Find(o => o.Id == 1016);
            Assert.DoesNotContain(order.Lines, l => l.Dish == null);
        }
    }
}
