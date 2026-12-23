// Запасной режим без пакета BenchmarkDotNet: dotnet run -c Release --project PartA.Benchmarks -p:StopwatchOnly=true -- --stopwatch
// В обычной сборке (без StopwatchOnly) файл пуст, пакет BenchmarkDotNet подключён как обычно.
#if STOPWATCH_ONLY
using System;

namespace BenchmarkDotNet.Attributes
{
    // Пустые копии атрибутов BenchmarkDotNet: классы замеров компилируются без пакета,
    // а StopwatchRunner находит методы по этим же атрибутам.
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class BenchmarkAttribute : Attribute
    {
        public bool Baseline { get; set; }
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ParamsAttribute : Attribute
    {
        public ParamsAttribute(params object[] values) { Values = values; }
        public object[] Values { get; }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class GlobalSetupAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class GlobalCleanupAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class MemoryDiagnoserAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ShortRunJobAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CategoriesColumnAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public sealed class BenchmarkCategoryAttribute : Attribute
    {
        public BenchmarkCategoryAttribute(params string[] categories) { Categories = categories; }
        public string[] Categories { get; }
    }
}

namespace BenchmarkDotNet.Configs
{
    public enum BenchmarkLogicalGroupRule { ByMethod, ByJob, ByParams, ByCategory }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class GroupBenchmarksByAttribute : Attribute
    {
        public GroupBenchmarksByAttribute(params BenchmarkLogicalGroupRule[] rules) { Rules = rules; }
        public BenchmarkLogicalGroupRule[] Rules { get; }
    }
}
#endif
