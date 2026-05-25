using System;
using System.IO;
using GateCheck.Core;
using NUnit.Framework;

namespace GateCheck.Tests
{
    public sealed class ProgressStoreTests
    {
        [Test]
        public void LoadProgressReturnsEmptyWhenFileIsMissing()
        {
            string root = CreateTempRoot();

            try
            {
                var store = new ProgressStore(root);

                GameProgress progress = store.LoadProgress();

                Assert.That(progress.BestScore, Is.EqualTo(0));
                Assert.That(progress.TotalRuns, Is.EqualTo(0));
                Assert.That(progress.UnlockedBadges, Is.Empty);
            }
            finally
            {
                DeleteTempRoot(root);
            }
        }

        [Test]
        public void LoadProgressReturnsEmptyWhenFileIsCorrupt()
        {
            string root = CreateTempRoot();

            try
            {
                Directory.CreateDirectory(root);
                File.WriteAllText(Path.Combine(root, ProgressStore.ProgressFileName), "{not-json");
                var store = new ProgressStore(root);

                GameProgress progress = store.LoadProgress();

                Assert.That(progress.BestScore, Is.EqualTo(0));
                Assert.That(progress.TotalRuns, Is.EqualTo(0));
            }
            finally
            {
                DeleteTempRoot(root);
            }
        }

        [Test]
        public void SaveRunResultPersistsProgressAndBadges()
        {
            string root = CreateTempRoot();

            try
            {
                var store = new ProgressStore(root);
                var result = new RunResult
                {
                    Id = "run-1",
                    Seed = GateCheckConstants.DefaultSeed,
                    Score = 1200,
                    Processed = 24,
                    Correct = 24,
                    Citations = 0,
                    BestStreak = 24,
                    NBackCorrect = 5,
                    NBackTotal = 5,
                    CompletedAt = "2031-05-25T06:43:00Z",
                    CorrectDetains = 3,
                    SolvedQuarantineCase = true,
                    CorrectTrainCases = 4,
                    CorrectCruiseCases = 4,
                    CorrectAlertCases = 3,
                    CorrectQuarantineCases = 2
                };

                GameProgress saved = store.SaveRunResult(result);
                GameProgress loaded = store.LoadProgress();

                Assert.That(File.Exists(store.ProgressPath), Is.True);
                Assert.That(saved.TotalRuns, Is.EqualTo(1));
                Assert.That(loaded.BestScore, Is.EqualTo(1200));
                Assert.That(loaded.LastRun.Id, Is.EqualTo("run-1"));
                Assert.That(loaded.UnlockedBadges, Does.Contain("Fast Stamp Club"));
                Assert.That(loaded.UnlockedBadges, Does.Contain("Memory Lane"));
                Assert.That(loaded.UnlockedBadges, Does.Contain("Clean Desk"));
                Assert.That(loaded.UnlockedBadges, Does.Contain("Red Button Responsible"));
                Assert.That(loaded.UnlockedBadges, Does.Contain("Quarantine Clerk"));
                Assert.That(loaded.UnlockedBadges, Does.Contain("Rail Stamp Ace"));
                Assert.That(loaded.UnlockedBadges, Does.Contain("Deck Manifest Pro"));
                Assert.That(loaded.UnlockedBadges, Does.Contain("Alert Desk Captain"));
                Assert.That(loaded.UnlockedBadges, Does.Contain("Green Stamp Specialist"));
            }
            finally
            {
                DeleteTempRoot(root);
            }
        }

        private static string CreateTempRoot()
        {
            return Path.Combine(Path.GetTempPath(), "GateCheckProgressTests", Guid.NewGuid().ToString("N"));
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
