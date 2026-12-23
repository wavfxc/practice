#if !STOPWATCH_ONLY
using BenchmarkDotNet.Running;
#endif

namespace PartA.Benchmarks
{
    internal static class Program
    {
        // Запуск замеров (из папки решения):
        //   dotnet run -c Release --project PartA.Benchmarks
        // Запасной режим без BenchmarkDotNet (Stopwatch, медиана из 5):
        //   dotnet run -c Release --project PartA.Benchmarks -- --stopwatch
        // Если пакет BenchmarkDotNet вообще не скачивается (NU1101), пакет отключается:
        //   dotnet run -c Release --project PartA.Benchmarks -p:StopwatchOnly=true -- --stopwatch
        private static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--stopwatch")
            {
                StopwatchRunner.Run(typeof(Program).Assembly);
                return;
            }
#if STOPWATCH_ONLY
            System.Console.WriteLine("Сборка без BenchmarkDotNet: запускайте с параметром -- --stopwatch");
#else
            BenchmarkRunner.Run(typeof(Program).Assembly, args: args);
#endif
        }
    }
}
