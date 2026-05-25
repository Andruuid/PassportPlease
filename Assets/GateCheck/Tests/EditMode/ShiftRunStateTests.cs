using System;
using System.Linq;
using GateCheck.Core;
using GateCheck.UI;
using NUnit.Framework;

namespace GateCheck.Tests
{
    public sealed class ShiftRunStateTests
    {
        [Test]
        public void SubmitDecisionScoresAndAdvancesCase()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);
            var run = new ShiftRunState(shift, getUtcNow: FixedClock);
            string firstCaseId = run.CurrentCase.Id;

            run.SubmitDecision(run.CurrentCase.ExpectedDecision);

            Assert.That(run.Processed, Is.EqualTo(1));
            Assert.That(run.Correct, Is.EqualTo(1));
            Assert.That(run.Score, Is.GreaterThan(0));
            Assert.That(run.Streak, Is.EqualTo(1));
            Assert.That(run.CurrentIndex, Is.EqualTo(1));
            Assert.That(run.CurrentCase.Id, Is.Not.EqualTo(firstCaseId));
        }

        [Test]
        public void ToolUseCostsTimeAndRevealsHiddenFeedback()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);
            var run = new ShiftRunState(shift, getUtcNow: FixedClock);

            while (!run.CurrentCase.Violations.Any(violation => violation.RevealTool == ToolType.Scanner))
            {
                run.SubmitDecision(run.CurrentCase.ExpectedDecision);
            }

            CheckFeedback hidden = run.SelectCheck(CheckKey.Luggage);
            double remainingBeforeTool = run.RemainingSeconds;
            run.UseTool(ToolType.Scanner);
            CheckFeedback revealed = run.SelectCheck(CheckKey.Luggage);

            Assert.That(hidden.Status, Is.EqualTo(CheckFeedbackStatus.Hidden));
            Assert.That(revealed.Status, Is.EqualTo(CheckFeedbackStatus.Mismatch));
            Assert.That(run.HasUsedTool(ToolType.Scanner), Is.True);
            Assert.That(run.RemainingSeconds, Is.LessThan(remainingBeforeTool));
        }

        [Test]
        public void FinishShiftBuildsRunResult()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);
            var run = new ShiftRunState(shift, getUtcNow: FixedClock);

            RunResult result = run.FinishShift("test");

            Assert.That(run.IsFinished, Is.True);
            Assert.That(result.Seed, Is.EqualTo(GateCheckConstants.DefaultSeed));
            Assert.That(result.Score, Is.EqualTo(run.Score));
            Assert.That(result.Processed, Is.EqualTo(run.Processed));
            Assert.That(result.CompletedAt, Does.StartWith("2031-05-25T06:40:00"));
        }

        [Test]
        public void CorrectDecisionsTrackSidequestMasteryCounts()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);
            var run = new ShiftRunState(shift, getUtcNow: FixedClock);

            while (!run.IsFinished)
            {
                PassengerCase passengerCase = run.CurrentCase;
                foreach (Violation violation in passengerCase.Violations.Where(violation => violation.RevealTool.HasValue))
                {
                    run.UseTool(violation.RevealTool.Value);
                }

                run.SubmitDecision(passengerCase.ExpectedDecision);
            }

            Assert.That(run.LastRunResult.CorrectTrainCases, Is.GreaterThanOrEqualTo(4));
            Assert.That(run.LastRunResult.CorrectCruiseCases, Is.GreaterThanOrEqualTo(4));
            Assert.That(run.LastRunResult.CorrectAlertCases, Is.GreaterThanOrEqualTo(3));
            Assert.That(run.LastRunResult.CorrectQuarantineCases, Is.EqualTo(2));
        }

        private static DateTime FixedClock()
        {
            return new DateTime(2031, 5, 25, 6, 40, 0, DateTimeKind.Utc);
        }
    }
}
