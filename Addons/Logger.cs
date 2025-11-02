using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Addons.Logging
{
    public class Logger
    {
        public void Warning(object? format)
        {
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine($"WARNING: {format}");
            Console.ResetColor();
        }
        public void Info(object? format)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"INFO: {format}");
            Console.ResetColor();
        }
        public void Error(object? format)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"ERROR: {format}");
            Console.ResetColor();
        }
        public void Debug(object? format)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"DEBUG: {format}");
            Console.ResetColor();
        }
    }
    public class InternalLoggerProvider : ILoggerProvider
    {
        private readonly Logger _logger;

        public InternalLoggerProvider(Logger logger)
        {
            _logger = logger;
        }
        public ILogger CreateLogger(string category)
        {
            return new InternalLoggerAdapter(_logger, category);
        }
        public void Dispose() { }
    }

    public class InternalLoggerAdapter : ILogger
    {

        private readonly Logger _logger;
        private readonly string _category;
        public InternalLoggerAdapter(Logger logger, string category)
        {
            _logger = logger;
            _category = category;
        }
        public IDisposable? BeginScope<TState>(TState state) => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            var msg = $"[{DateTime.Now.ToString("HH:mm:ss")}][{_category}]: {formatter(state, exception)}";
            switch (logLevel)
            {
                case LogLevel.Debug:
                    _logger.Debug(msg);
                    break;
                case LogLevel.Trace:
                case LogLevel.Information:
                    _logger.Info(msg);
                    break;
                case LogLevel.Warning:
                    _logger.Warning(msg);
                    break;
                case LogLevel.Error:
                case LogLevel.Critical:
                    _logger.Error(msg);
                    break;
            }
            if (exception != null)
            {
                _logger.Error(exception.ToString());
            }
        }
    }
}
