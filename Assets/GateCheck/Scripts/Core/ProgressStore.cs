using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace GateCheck.Core
{
    public sealed class ProgressStore
    {
        public const string ProgressFileName = "gatecheck.progress.v1.json";

        private readonly string progressPath;
        private readonly Action<string> log;

        public ProgressStore(string persistentDataPath, Action<string> log = null)
        {
            if (string.IsNullOrWhiteSpace(persistentDataPath))
            {
                throw new ArgumentException("Persistent data path is required.", nameof(persistentDataPath));
            }

            Directory.CreateDirectory(persistentDataPath);
            progressPath = Path.Combine(persistentDataPath, ProgressFileName);
            this.log = log;
        }

        public string ProgressPath
        {
            get { return progressPath; }
        }

        public static GameProgress EmptyProgress()
        {
            return new GameProgress
            {
                BestScore = 0,
                TotalRuns = 0,
                TotalProcessed = 0,
                UnlockedBadges = new List<string>()
            };
        }

        public GameProgress LoadProgress()
        {
            if (!File.Exists(progressPath))
            {
                Log("progress_load_missing");
                return EmptyProgress();
            }

            try
            {
                using (var stream = new FileStream(progressPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var serializer = new DataContractJsonSerializer(typeof(GameProgress));
                    var progress = serializer.ReadObject(stream) as GameProgress;
                    if (progress == null)
                    {
                        Log("progress_load_null");
                        return EmptyProgress();
                    }

                    progress.UnlockedBadges = progress.UnlockedBadges ?? new List<string>();
                    Log("progress_load_success");
                    return progress;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SerializationException || ex is ArgumentException)
            {
                Log("progress_load_failed:" + ex.GetType().Name);
                return EmptyProgress();
            }
        }

        public GameProgress SaveRunResult(RunResult result)
        {
            GameProgress current = LoadProgress();
            var badges = new HashSet<string>(current.UnlockedBadges ?? new List<string>());

            if (result.Score >= 1000)
            {
                badges.Add("Fast Stamp Club");
            }

            if (result.NBackTotal > 0 && result.NBackCorrect == result.NBackTotal)
            {
                badges.Add("Memory Lane");
            }

            if (result.Citations == 0 && result.Processed >= 8)
            {
                badges.Add("Clean Desk");
            }

            if (result.CorrectDetains >= 3)
            {
                badges.Add("Red Button Responsible");
            }

            if (result.SolvedQuarantineCase)
            {
                badges.Add("Quarantine Clerk");
            }

            if (result.CorrectTrainCases >= 4)
            {
                badges.Add("Rail Stamp Ace");
            }

            if (result.CorrectCruiseCases >= 4)
            {
                badges.Add("Deck Manifest Pro");
            }

            if (result.CorrectAlertCases >= 3)
            {
                badges.Add("Alert Desk Captain");
            }

            if (result.CorrectQuarantineCases >= 2)
            {
                badges.Add("Green Stamp Specialist");
            }

            var next = new GameProgress
            {
                BestScore = Math.Max(current.BestScore, result.Score),
                TotalRuns = current.TotalRuns + 1,
                TotalProcessed = current.TotalProcessed + result.Processed,
                UnlockedBadges = new List<string>(badges),
                LastRun = result
            };

            try
            {
                using (var stream = new FileStream(progressPath, FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    var serializer = new DataContractJsonSerializer(typeof(GameProgress));
                    serializer.WriteObject(stream, next);
                }

                Log("progress_save_success");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SerializationException || ex is ArgumentException)
            {
                Log("progress_save_failed:" + ex.GetType().Name);
                throw;
            }

            return next;
        }

        private void Log(string message)
        {
            if (log != null)
            {
                log(message);
            }
        }
    }
}
