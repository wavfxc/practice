using System;
using BenchmarkDotNet.Attributes;
using PartA.Core;

namespace PartA.Benchmarks
{
    [MemoryDiagnoser]   // кроме времени - выделенная память (Allocated)
    [ShortRunJob]       // короткий прогон: 3 прогревочных + 3 замерных итерации
    public class BaseConverterBenchmarks
    {
        // Сколько чисел переводится за один вызов метода замера. Не больше трёх значений.
        [Params(1000, 10000, 100000)]
        public int N;

        private long[] _values;
        private int[] _bases;
        private string[] _texts;
        private int[] _toBases;

        // Выполняется один раз перед замерами для каждого N: готовит вход.
        [GlobalSetup]
        public void Setup()
        {
            var random = new Random(42);   // фиксированный seed: вход одинаковый «до» и «после»
            _values = new long[N];
            _bases = new int[N];
            _texts = new string[N];
            _toBases = new int[N];
            for (int i = 0; i < N; i++)
            {
                // сдвиг на 0..63 бита: короткие и длинные числа, обоих знаков
                _values[i] = random.NextInt64(long.MinValue, long.MaxValue) >> random.Next(64);
                _bases[i] = random.Next(2, 37);   // основание 2..36
                _texts[i] = BaseConverter.Format(_values[i], _bases[i]);
                _toBases[i] = random.Next(2, 37); // основание результата для Convert
            }
        }

        // N вызовов Format. Сумма длин возвращается,
        // чтобы компилятор не выбросил вызовы.
        [Benchmark]
        public int Format()
        {
            int total = 0;
            for (int i = 0; i < N; i++) total += BaseConverter.Format(_values[i], _bases[i]).Length;
            return total;
        }

        // N вызовов Parse на строках, полученных Format из тех же чисел.
        // Сумма возвращается, чтобы компилятор не выбросил вызовы.
        [Benchmark]
        public long Parse()
        {
            long total = 0;
            for (int i = 0; i < N; i++) total += BaseConverter.Parse(_texts[i], _bases[i]);
            return total;
        }

        // N вызовов Convert: разбор и запись вместе, как в консольной программе.
        [Benchmark]
        public int Convert()
        {
            int total = 0;
            for (int i = 0; i < N; i++) total += BaseConverter.Convert(_texts[i], _bases[i], _toBases[i]).Length;
            return total;
        }
    }
}
