using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using BenchmarkDotNet.Attributes;

namespace PartA.Benchmarks
{
    /// <summary>
    /// Запасной замер без BenchmarkDotNet: dotnet run -c Release -- --stopwatch
    /// Берёт те же классы, [Params], [GlobalSetup] и [Benchmark], что и BenchmarkDotNet.
    /// Для каждого метода: прогрев, подбор числа вызовов на пачку (не меньше 100 мс),
    /// 5 пачек, медиана времени на один вызов и выделенная память на один вызов.
    /// </summary>
    public static class StopwatchRunner
    {
        private const int Batches = 5;
        private const double MinBatchMs = 100;

        public static void Run(Assembly assembly)
        {
            if (Debugger.IsAttached)
                Console.WriteLine("ВНИМАНИЕ: запущено под отладчиком, цифры не годятся. Запуск: Ctrl+F5 или dotnet run -c Release");
            if (IsDebugBuild(assembly))
                Console.WriteLine("ВНИМАНИЕ: сборка Debug, цифры не годятся. Запуск: dotnet run -c Release -- --stopwatch");

            Console.WriteLine("| Класс | Метод | Параметр | Медиана, мкс | Мин, мкс | Макс, мкс | Выделено, байт |");
            Console.WriteLine("| --- | --- | --- | ---: | ---: | ---: | ---: |");
            foreach (Type type in assembly.GetTypes())
            {
                if (!type.IsClass || type.IsAbstract) continue;
                List<MethodInfo> benchmarks = MethodsWith<BenchmarkAttribute>(type);
                if (benchmarks.Count == 0) continue;
                RunClass(type, benchmarks);
            }
        }

        private static void RunClass(Type type, List<MethodInfo> benchmarks)
        {
            object instance = Activator.CreateInstance(type);
            MemberInfo param = null;
            object[] values = { null };
            foreach (MemberInfo member in type.GetMembers(BindingFlags.Public | BindingFlags.Instance))
            {
                var attr = member.GetCustomAttribute<ParamsAttribute>();
                if (attr == null) continue;
                param = member;
                values = attr.Values;
                break;
            }

            foreach (object value in values)
            {
                if (param is FieldInfo field) field.SetValue(instance, value);
                else if (param is PropertyInfo property) property.SetValue(instance, value);
                foreach (MethodInfo setup in MethodsWith<GlobalSetupAttribute>(type)) setup.Invoke(instance, null);

                foreach (MethodInfo method in benchmarks)
                {
                    Result r = Measure(instance, method);
                    string paramText = param == null ? "-" : param.Name + "=" + Convert.ToString(value, CultureInfo.InvariantCulture);
                    Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "| {0} | {1} | {2} | {3:F2} | {4:F2} | {5:F2} | {6} |",
                        type.Name, method.Name, paramText, r.MedianUs, r.MinUs, r.MaxUs, r.AllocatedBytes));
                }

                foreach (MethodInfo cleanup in MethodsWith<GlobalCleanupAttribute>(type)) cleanup.Invoke(instance, null);
            }
        }

        private struct Result
        {
            public double MedianUs, MinUs, MaxUs;
            public long AllocatedBytes;
        }

        private static Result Measure(object instance, MethodInfo method)
        {
            Func<int, long> batch = MakeBatch(instance, method);

            // прогрев и подбор размера пачки
            int count = 1;
            batch(1);
            while (true)
            {
                var sw = Stopwatch.StartNew();
                batch(count);
                if (sw.Elapsed.TotalMilliseconds >= MinBatchMs || count >= (1 << 24)) break;
                count *= 2;
            }

            var timesUs = new double[Batches];
            long allocated = 0;
            for (int b = 0; b < Batches; b++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                long before = GC.GetAllocatedBytesForCurrentThread();
                var sw = Stopwatch.StartNew();
                batch(count);
                sw.Stop();
                long after = GC.GetAllocatedBytesForCurrentThread();
                timesUs[b] = sw.Elapsed.TotalMilliseconds * 1000.0 / count;
                if (b == 0) allocated = (after - before) / count;
            }
            Array.Sort(timesUs);
            return new Result
            {
                MedianUs = timesUs[Batches / 2],
                MinUs = timesUs[0],
                MaxUs = timesUs[Batches - 1],
                AllocatedBytes = allocated,
            };
        }

        /// <summary>Пачка из n вызовов без отражения внутри цикла: иначе Invoke сам выделяет память.</summary>
        private static Func<int, long> MakeBatch(object instance, MethodInfo method)
        {
            if (method.ReturnType == typeof(void))
            {
                var action = (Action)Delegate.CreateDelegate(typeof(Action), instance, method);
                return n => { for (int i = 0; i < n; i++) action(); return n; };
            }
            MethodInfo make = typeof(StopwatchRunner).GetMethod(nameof(MakeTypedBatch), BindingFlags.NonPublic | BindingFlags.Static)
                .MakeGenericMethod(method.ReturnType);
            return (Func<int, long>)make.Invoke(null, new object[] { instance, method });
        }

        private static Func<int, long> MakeTypedBatch<T>(object instance, MethodInfo method)
        {
            var func = (Func<T>)Delegate.CreateDelegate(typeof(Func<T>), instance, method);
            return n =>
            {
                T last = default(T);
                for (int i = 0; i < n; i++) last = func();
                Sink<T>.Value = last;   // результат «используется»: JIT не выбросит вызов
                return n;
            };
        }

        private static class Sink<T>
        {
            public static T Value;
        }

        private static List<MethodInfo> MethodsWith<TAttr>(Type type) where TAttr : Attribute
        {
            var list = new List<MethodInfo>();
            foreach (MethodInfo m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                if (m.GetCustomAttribute<TAttr>() != null && m.GetParameters().Length == 0) list.Add(m);
            return list;
        }

        private static bool IsDebugBuild(Assembly assembly)
        {
            var attr = assembly.GetCustomAttribute<DebuggableAttribute>();
            return attr != null && attr.IsJITOptimizerDisabled;
        }
    }
}
