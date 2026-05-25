using System.Collections.Generic;
using GateCheck.Core;
using NUnit.Framework;

namespace GateCheck.Tests
{
    public sealed class ScoringServiceTests
    {
        [Test]
        public void FastCorrectDecisionScoresMoreThanSlowCorrectDecision()
        {
            ValidationResult validation = ValidationService.ValidateDecision(MakeCase(new List<Violation>()), Decision.Approve, new List<ToolType>());

            ScoreBreakdown fast = ScoringService.ScoreDecision(new ScoreInput
            {
                Validation = validation,
                CaseSeconds = 5,
                StreakBefore = 0,
                UsedTools = new List<ToolType>()
            });
            ScoreBreakdown slow = ScoringService.ScoreDecision(new ScoreInput
            {
                Validation = validation,
                CaseSeconds = 30,
                StreakBefore = 0,
                UsedTools = new List<ToolType>()
            });

            Assert.That(fast.TotalDelta, Is.GreaterThan(slow.TotalDelta));
            Assert.That(slow.Speed, Is.EqualTo(0));
        }

        [Test]
        public void ToolUseAppliesPenalty()
        {
            ValidationResult validation = ValidationService.ValidateDecision(MakeCase(new List<Violation>()), Decision.Approve, new List<ToolType>());

            ScoreBreakdown noTools = ScoringService.ScoreDecision(new ScoreInput
            {
                Validation = validation,
                CaseSeconds = 8,
                StreakBefore = 0,
                UsedTools = new List<ToolType>()
            });
            ScoreBreakdown tools = ScoringService.ScoreDecision(new ScoreInput
            {
                Validation = validation,
                CaseSeconds = 8,
                StreakBefore = 0,
                UsedTools = new List<ToolType> { ToolType.Scanner, ToolType.Search }
            });

            Assert.That(tools.ToolPenalty, Is.EqualTo(-16));
            Assert.That(noTools.TotalDelta - tools.TotalDelta, Is.EqualTo(16));
        }

        [Test]
        public void MissedDetainPenalizesHarderThanNormalCitation()
        {
            PassengerCase denyCase = MakeCase(new List<Violation>
            {
                new Violation
                {
                    Code = ViolationCode.WrongGate,
                    Severity = ViolationSeverity.Deny,
                    Check = CheckKey.Gate,
                    Label = "Wrong gate",
                    Detail = "Gate closed."
                }
            });
            PassengerCase detainCase = MakeCase(new List<Violation>
            {
                new Violation
                {
                    Code = ViolationCode.Smuggler,
                    Severity = ViolationSeverity.Detain,
                    Check = CheckKey.Luggage,
                    Label = "Concealed goods",
                    Detail = "Hidden goods.",
                    RevealTool = ToolType.Scanner
                }
            });

            ScoreBreakdown normalCitation = ScoringService.ScoreDecision(new ScoreInput
            {
                Validation = ValidationService.ValidateDecision(denyCase, Decision.Approve, new List<ToolType>()),
                CaseSeconds = 8,
                StreakBefore = 3,
                UsedTools = new List<ToolType>()
            });
            ScoreBreakdown missedDetain = ScoringService.ScoreDecision(new ScoreInput
            {
                Validation = ValidationService.ValidateDecision(detainCase, Decision.Approve, new List<ToolType> { ToolType.Scanner }),
                CaseSeconds = 8,
                StreakBefore = 3,
                UsedTools = new List<ToolType> { ToolType.Scanner }
            });

            Assert.That(normalCitation.CitationPenalty, Is.EqualTo(-75));
            Assert.That(missedDetain.CitationPenalty, Is.EqualTo(-110));
            Assert.That(missedDetain.CitationPenalty, Is.LessThan(normalCitation.CitationPenalty));
        }

        [Test]
        public void CorrectDetainGetsRiskBonus()
        {
            PassengerCase passengerCase = MakeCase(new List<Violation>
            {
                new Violation
                {
                    Code = ViolationCode.WatchlistHit,
                    Severity = ViolationSeverity.Detain,
                    Check = CheckKey.Watchlist,
                    Label = "Watchlist hit",
                    Detail = "Watchlist match.",
                    RevealTool = ToolType.Watchlist
                }
            });

            ScoreBreakdown score = ScoringService.ScoreDecision(new ScoreInput
            {
                Validation = ValidationService.ValidateDecision(passengerCase, Decision.Detain, new List<ToolType> { ToolType.Watchlist }),
                CaseSeconds = 8,
                StreakBefore = 0,
                UsedTools = new List<ToolType> { ToolType.Watchlist }
            });

            Assert.That(score.RiskBonus, Is.EqualTo(55));
            Assert.That(score.Base, Is.EqualTo(140));
        }

        private static PassengerCase MakeCase(List<Violation> violations)
        {
            return new PassengerCase
            {
                Id = "test",
                Index = 0,
                Scenario = ScenarioType.Airport,
                Passenger = new PassengerProfile { Name = "Mira Voss", Nationality = "Orba", Age = 33, FaceCode = "round-hat", Phrase = "Test phrase" },
                Documents = new Documents { PassportName = "Mira Voss", Expiry = "2032-01-01", BoardingName = "Mira Voss", BoardingDestination = "Cloud Pier", BoardingGate = "B12", Seat = "8A" },
                Luggage = new Luggage { Color = "red", TagDestination = "Cloud Pier", DeclaredItem = "snack tins", ScannedItem = "clean bundle" },
                Violations = violations,
                ExpectedDecision = DecisionService.DecideExpectedAction(violations),
                NBackCue = new NBackCue { Destination = "Cloud Pier", BagColor = "red", Phrase = "Test phrase", SeatZone = "front", PassportIcon = "sun" },
                Flavor = "Test traveler."
            };
        }
    }
}

