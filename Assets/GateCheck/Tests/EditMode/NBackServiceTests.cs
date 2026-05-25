using System.Collections.Generic;
using GateCheck.Core;
using NUnit.Framework;

namespace GateCheck.Tests
{
    public sealed class NBackServiceTests
    {
        [Test]
        public void PromptWaitsForEnoughHistory()
        {
            Assert.That(NBackService.CreatePrompt(new List<NBackCue>(), Cue("Metro Gate", "red"), 2), Is.Null);
        }

        [Test]
        public void ScoreAnswerHandlesMatchAndMismatch()
        {
            var history = new List<NBackCue>
            {
                Cue("Cloud Pier", "red"),
                Cue("Metro Gate", "teal")
            };
            NBackCue current = Cue("Cloud Pier", "black");

            NBackPrompt prompt = NBackService.CreatePrompt(history, current, 2);

            Assert.That(prompt.IsMatch, Is.True);
            Assert.That(NBackService.ScoreAnswer(prompt, true).Correct, Is.True);
            Assert.That(NBackService.ScoreAnswer(prompt, false).Correct, Is.False);
        }

        [Test]
        public void DifficultyAdaptsFromRecentAccuracy()
        {
            Assert.That(NBackService.NextLevel(1, 4, 4), Is.EqualTo(2));
            Assert.That(NBackService.NextLevel(2, 1, 4), Is.EqualTo(1));
            Assert.That(NBackService.NextLevel(3, 3, 5), Is.EqualTo(3));
        }

        [Test]
        public void NBackScoreAddsLevelScaledBonus()
        {
            NBackPrompt prompt = new NBackPrompt
            {
                Level = 3,
                Field = NBackField.Destination,
                Label = "destination",
                CurrentValue = "Cloud Pier",
                PreviousValue = "Cloud Pier",
                IsMatch = true
            };

            NBackAnswer answer = NBackService.ScoreAnswer(prompt, true);
            ScoreBreakdown score = ScoringService.ScoreDecision(new ScoreInput
            {
                Validation = new ValidationResult { Correct = true, ExpectedDecision = Decision.Approve, ReceivedDecision = Decision.Approve },
                CaseSeconds = 8,
                StreakBefore = 0,
                UsedTools = new List<ToolType>(),
                NBackAnswer = answer
            });

            Assert.That(score.NBack, Is.EqualTo(75));
        }

        private static NBackCue Cue(string destination, string bagColor)
        {
            return new NBackCue
            {
                Destination = destination,
                BagColor = bagColor,
                Phrase = "Test phrase",
                SeatZone = "front",
                PassportIcon = "sun"
            };
        }
    }
}

