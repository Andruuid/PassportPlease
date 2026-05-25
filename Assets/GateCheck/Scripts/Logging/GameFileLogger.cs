using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace GateCheck.Logging
{
    public sealed class GameFileLogger : IDisposable
    {
        private const string DefaultPrefix = "gatecheck";
        private static readonly IReadOnlyDictionary<string, object> EmptyFields = new Dictionary<string, object>();

        private readonly int maxLogFiles;
        private readonly string prefix;
        private readonly StreamWriter writer;
        private bool disposed;

        public GameFileLogger(string persistentDataPath, DateTime? startedAtUtc = null, int maxLogFiles = 10, string prefix = DefaultPrefix)
        {
            if (string.IsNullOrWhiteSpace(persistentDataPath))
            {
                throw new ArgumentException("Persistent data path is required.", nameof(persistentDataPath));
            }

            this.maxLogFiles = Math.Max(1, maxLogFiles);
            this.prefix = string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;

            LogsDirectory = Path.Combine(persistentDataPath, "Logs");
            Directory.CreateDirectory(LogsDirectory);

            DateTime timestamp = (startedAtUtc ?? DateTime.UtcNow).ToUniversalTime();
            string fileName = string.Format(CultureInfo.InvariantCulture, "{0}_{1:yyyyMMdd_HHmmss}.log", this.prefix, timestamp);
            CurrentLogPath = Path.Combine(LogsDirectory, fileName);
            LatestPathFile = Path.Combine(LogsDirectory, this.prefix + "_latest_path.txt");

            writer = new StreamWriter(new FileStream(CurrentLogPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            {
                AutoFlush = true
            };

            File.WriteAllText(LatestPathFile, CurrentLogPath);
            PruneOldLogs();
            LogEvent("logger_start", new Dictionary<string, object>
            {
                { "path", CurrentLogPath }
            });
        }

        public string LogsDirectory { get; }

        public string CurrentLogPath { get; }

        public string LatestPathFile { get; }

        public void LogEvent(string eventName)
        {
            LogEvent(eventName, EmptyFields);
        }

        public void LogEvent(string eventName, IReadOnlyDictionary<string, object> fields)
        {
            if (disposed)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(eventName))
            {
                eventName = "unnamed_event";
            }

            var payload = new Dictionary<string, object>
            {
                { "timeUtc", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture) },
                { "event", eventName }
            };

            if (fields != null)
            {
                foreach (KeyValuePair<string, object> field in fields)
                {
                    if (!string.IsNullOrWhiteSpace(field.Key))
                    {
                        payload[field.Key] = field.Value;
                    }
                }
            }

            writer.WriteLine(ToJsonLine(payload));
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            LogEvent("logger_stop");
            disposed = true;
            writer.Dispose();
        }

        private void PruneOldLogs()
        {
            FileInfo[] logFiles = new DirectoryInfo(LogsDirectory)
                .GetFiles(prefix + "_*.log")
                .OrderByDescending(file => file.CreationTimeUtc)
                .ThenByDescending(file => file.Name)
                .ToArray();

            foreach (FileInfo oldFile in logFiles.Skip(maxLogFiles))
            {
                try
                {
                    oldFile.Delete();
                }
                catch (IOException)
                {
                    // Best-effort cleanup only. Logging must never block the game.
                }
                catch (UnauthorizedAccessException)
                {
                    // Best-effort cleanup only. Logging must never block the game.
                }
            }
        }

        private static string ToJsonLine(IReadOnlyDictionary<string, object> values)
        {
            var builder = new StringBuilder();
            builder.Append('{');
            bool first = true;

            foreach (KeyValuePair<string, object> value in values)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                builder.Append('"');
                builder.Append(Escape(value.Key));
                builder.Append("\":");
                AppendJsonValue(builder, value.Value);
                first = false;
            }

            builder.Append('}');
            return builder.ToString();
        }

        private static void AppendJsonValue(StringBuilder builder, object value)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }

            if (value is bool boolValue)
            {
                builder.Append(boolValue ? "true" : "false");
                return;
            }

            if (value is int || value is long || value is float || value is double || value is decimal)
            {
                builder.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }

            builder.Append('"');
            builder.Append(Escape(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty));
            builder.Append('"');
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
        }
    }
}
