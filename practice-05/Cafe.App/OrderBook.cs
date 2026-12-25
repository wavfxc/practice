using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Cafe
{
    /// <summary>Операции над списком заказов, экспорт и сохранение.</summary>
    public static class OrderBook
    {
        /// <summary>Удаляет отменённые заказы, возвращает число удалённых.</summary>
        public static int RemoveCancelled(List<Order> orders)
        {
            int removed = 0;
            foreach (Order o in orders.ToArray())
            {
                if (o.Cancelled)
                {
                    orders.Remove(o);
                    removed++;
                }
            }
            return removed;
        }

        /// <summary>Записывает текст отчёта в файл (UTF-8), файл перезаписывается.</summary>
        public static void Export(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            using var writer = new StreamWriter(path, false, new UTF8Encoding(false));
            writer.Write(text);
        }

        /// <summary>«Облачное» хранилище: имитирует задержку сети перед записью.</summary>
        public static int CloudLatencyMs = 300;

        public static async Task SaveToCloudAsync(string path, List<Order> orders)
        {
            await Task.Delay(CloudLatencyMs);
            var text = new StringBuilder();
            foreach (Order o in orders) text.Append(o.Id).Append(';').Append(o.Lines.Count).Append('\n');
            await File.WriteAllTextAsync(path, text.ToString());
        }

        /// <summary>Сохраняет заказы и возвращает, сколько заказов оказалось в файле.</summary>
        public static async Task<int> SaveAndCountAsync(string path, List<Order> orders)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            if (File.Exists(path)) File.Delete(path);
            await SaveToCloudAsync(path, orders);
            return File.Exists(path) ? File.ReadAllLines(path).Length : 0;
        }
    }
}
