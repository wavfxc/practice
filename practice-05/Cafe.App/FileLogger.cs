using System;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Cafe
{
    /// <summary>Простой логгер в файл: одна строка на запись, время, тип сообщения, категория, сообщение.</summary>
    public sealed class FileLoggerProvider : ILoggerProvider
    {
        private readonly StreamWriter _writer;
        private readonly object _lock = new object();

        public FileLoggerProvider(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            _writer = new StreamWriter(path, true, new UTF8Encoding(false)) { AutoFlush = true };
        }

        public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

        public void Dispose() => _writer.Dispose();

        internal void Write(string line)
        {
            lock (_lock) _writer.WriteLine(line);
        }

        private sealed class FileLogger : ILogger
        {
            private readonly FileLoggerProvider _provider;
            private readonly string _category;

            public FileLogger(FileLoggerProvider provider, string category)
            {
                _provider = provider;
                _category = category;
            }

            public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception,
                Func<TState, Exception, string> formatter)
            {
                string line = DateTime.Now.ToString("HH:mm:ss.fff") + " " + logLevel.ToString().ToUpperInvariant()
                    + " " + _category + ": " + formatter(state, exception);
                if (exception != null) line += Environment.NewLine + exception;
                _provider.Write(line);
            }
        }
    }
}
