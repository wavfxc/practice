using Xunit;

namespace Cafe.Tests
{
    public class RegressionTests
    {
        [Fact]
        public void GetCategoryPath_NestedCategory_FullPath_Regression()
        {
            Menu menu = TestData.Menu();
            Assert.Equal("Напитки > Горячие напитки > Кофе", menu.GetCategoryPath("Кофе"));
        }
    }
}
