# Как запускать замеры

1. Ноутбук подключён к сети, браузер и тяжёлые программы закрыты.
2. Замер — только в Release и без отладчика. Из папки решения:

   ```text
   dotnet run -c Release --project PartA.Benchmarks
   ```

   В Visual Studio: конфигурация Release, проект запуска `PartA.Benchmarks`, Debug → Start Without Debugging (Ctrl+F5).
3. Прогон идёт 1–3 минуты. Итоговая таблица — в конце вывода и в файле `BenchmarkDotNet.Artifacts/results/*-report-github.md`.
4. Только часть методов: `dotnet run -c Release --project PartA.Benchmarks -- --filter "*Encode*"`.
5. Если BenchmarkDotNet не запускается (антивирус удаляет созданный им exe, нет прав, нет пакетов), замер через Stopwatch:

   ```text
   dotnet run -c Release --project PartA.Benchmarks -- --stopwatch
   ```

   Если пакет BenchmarkDotNet не скачивается совсем (сообщение `NU1101`), добавляется `-p:StopwatchOnly=true`: проект собирается без пакета, а нужные атрибуты берутся из файла `BenchmarkStubs.cs`.

   Таблица печатается сразу в формате Markdown. В `docs/benchmark.md` способ замера — «Stopwatch», и «до», и «после» снимаются этим же способом.
6. «До» и «после» снимаются на одной машине, в один день, одним способом.
7. Папка `BenchmarkDotNet.Artifacts` в репозиторий не добавляется: строка `BenchmarkDotNet.Artifacts/` в `.gitignore`.

Частые сообщения:

| Сообщение | Причина | Что делать |
| --- | --- | --- |
| `Assembly PartA.Benchmarks ... is non-optimized` | сборка Debug | запуск с `-c Release` |
| цифры в разы хуже обычных, предупреждение об отладчике | запуск через F5 (под отладчиком) | Ctrl+F5 или `dotnet run` |
| `NU1101: Unable to find package BenchmarkDotNet` | нет пакета в локальном источнике | `dotnet restore --source <папка с пакетами>`; если пакета нет совсем — запуск без пакета: `dotnet run -c Release --project PartA.Benchmarks -p:StopwatchOnly=true -- --stopwatch` |
| Строки `NA` в таблице | метод упал с исключением | запустить `--stopwatch`, там видно исключение |
