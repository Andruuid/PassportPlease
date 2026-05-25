using System;
using System.Collections.Generic;
using System.IO;
using GateCheck.Logging;
using NUnit.Framework;

namespace GateCheck.Tests
{
    public sealed class GameFileLoggerTests
    {
        [Test]
        public void LoggerCreatesLogFileAndWritesEvent()
        {
            string root = CreateTempRoot();

            try
            {
                using (var logger = new GameFileLogger(root, new DateTime(2031, 5, 25, 6, 40, 0, DateTimeKind.Utc)))
                {
                    logger.LogEvent("phase_zero_smoke", new Dictionary<string, object>
                    {
                        { "phase", 0 },
                        { "status", "ok" }
                    });

                    Assert.That(File.Exists(logger.CurrentLogPath), Is.True);
                    Assert.That(File.Exists(logger.LatestPathFile), Is.True);
                    Assert.That(ReadSharedText(logger.CurrentLogPath), Does.Contain("phase_zero_smoke"));
                }
            }
            finally
            {
                DeleteTempRoot(root);
            }
        }

        [Test]
        public void LoggerPrunesOldLogFiles()
        {
            string root = CreateTempRoot();

            try
            {
                string logsDirectory = Path.Combine(root, "Logs");
                Directory.CreateDirectory(logsDirectory);

                for (int i = 0; i < 12; i++)
                {
                    File.WriteAllText(Path.Combine(logsDirectory, "gatecheck_20310525_064" + i.ToString("00") + ".log"), "old");
                }

                using (new GameFileLogger(root, new DateTime(2031, 5, 25, 7, 0, 0, DateTimeKind.Utc), maxLogFiles: 10))
                {
                    Assert.That(Directory.GetFiles(logsDirectory, "gatecheck_*.log").Length, Is.LessThanOrEqualTo(10));
                }
            }
            finally
            {
                DeleteTempRoot(root);
            }
        }

        private static string CreateTempRoot()
        {
            return Path.Combine(Path.GetTempPath(), "GateCheckLoggerTests", Guid.NewGuid().ToString("N"));
        }

        private static string ReadSharedText(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            {
                return reader.ReadToEnd();
            }
        }

        private static void DeleteTempRoot(string root)
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
