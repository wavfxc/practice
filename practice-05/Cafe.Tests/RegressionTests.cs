using System;
using System.Diagnostics;
using System.IO;
using System.Text;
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

        [Fact]
        public void CategoryCommand_UnknownDish_PrintsNotFound()
        {
            string baseDir = AppContext.BaseDirectory;
            string configuration = new DirectoryInfo(baseDir).Parent.Name;
            string app = Path.GetFullPath(Path.Combine(
                baseDir, "..", "..", "..", "..", "Cafe.App", "bin", configuration, "net8.0", "cafe.dll"));
            var start = new ProcessStartInfo("dotnet", $"\"{app}\" 7 Пицца")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using Process process = Process.Start(start);
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            Assert.Equal(0, process.ExitCode);
            Assert.Contains("Нет такого блюда", output);
            Assert.Equal(string.Empty, error);
        }
    }
}
