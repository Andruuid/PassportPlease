using System.Collections.Generic;
using System.Linq;
using GateCheck.Core;
using NUnit.Framework;

namespace GateCheck.Tests
{
    public sealed class ValidationServiceTests
    {
        [Test]
        public void ExpiredPassportRequiresDeny()
        {
            PassengerCase passengerCase = FindCase(ViolationCode.ExpiredPassport);

            Assert.That(ValidationService.ValidateDecision(passengerCase, Decision.Deny, new List<ToolType>()).Correct, Is.True);
            Assert.That(ValidationService.ValidateDecision(passengerCase, Decision.Approve, new List<ToolType>()).Citations, Does.Contain("Expired passport"));
        }

        [Test]
        public void DetainOverridesDenyWhenBothViolationSeveritiesExist()
        {
            var passengerCase = new PassengerCase
            {
                ExpectedDecision = DecisionService.DecideExpectedAction(new List<Violation>
                {
                    new Violation
                    {
                        Code = ViolationCode.WrongGate,
                        Severity = ViolationSeverity.Deny,
                        Check = CheckKey.Gate,
                        Label = "Wrong gate",
                        Detail = "Gate closed."
                    },
                    new Violation
                    {
                        Code = ViolationCode.WatchlistHit,
                        Severity = ViolationSeverity.Detain,
                        Check = CheckKey.Watchlist,
                        Label = "Watchlist hit",
                        Detail = "Watchlist match.",
                        RevealTool = ToolType.Watchlist
                    }
                }),
                Violations = new List<Violation>
                {
                    new Violation
                    {
                        Code = ViolationCode.WrongGate,
                        Severity = ViolationSeverity.Deny,
                        Check = CheckKey.Gate,
                        Label = "Wrong gate",
                        Detail = "Gate closed."
                    },
                    new Violation
                    {
                        Code = ViolationCode.WatchlistHit,
                        Severity = ViolationSeverity.Detain,
                        Check = CheckKey.Watchlist,
                        Label = "Watchlist hit",
                        Detail = "Watchlist match.",
                        RevealTool = ToolType.Watchlist
                    }
                }
            };

            passengerCase.ExpectedDecision = DecisionService.DecideExpectedAction(passengerCase.Violations);

            Assert.That(passengerCase.ExpectedDecision, Is.EqualTo(Decision.Detain));
            Assert.That(ValidationService.ValidateDecision(passengerCase, Decision.Deny, new List<ToolType> { ToolType.Watchlist }).MissedDetain, Is.True);
            Assert.That(ValidationService.ValidateDecision(passengerCase, Decision.Detain, new List<ToolType> { ToolType.Watchlist }).Correct, Is.True);
        }

        [Test]
        public void HiddenViolationsRequireTheirRevealToolForFeedback()
        {
            PassengerCase passengerCase = FindCase(ViolationCode.Smuggler);

            CheckFeedback hidden = ValidationService.GetCheckFeedback(passengerCase, CheckKey.Luggage, new List<ToolType>());
            CheckFeedback revealed = ValidationService.GetCheckFeedback(passengerCase, CheckKey.Luggage, new List<ToolType> { ToolType.Scanner });

            Assert.That(hidden.Status, Is.EqualTo(CheckFeedbackStatus.Hidden));
            Assert.That(revealed.Status, Is.EqualTo(CheckFeedbackStatus.Mismatch));
            Assert.That(revealed.Message, Does.Contain("contraband"));
        }

        [Test]
        public void MatchingCheckReturnsMatchFeedback()
        {
            PassengerCase passengerCase = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed).Queue[0];

            CheckFeedback feedback = ValidationService.GetCheckFeedback(passengerCase, CheckKey.Name, new List<ToolType>());

            Assert.That(feedback.Status, Is.EqualTo(CheckFeedbackStatus.Match));
        }

        [Test]
        public void QuarantineHealthViolationRequiresDetain()
        {
            PassengerCase passengerCase = FindCase(ViolationCode.InvalidHealthStamp);

            Assert.That(passengerCase.Scenario, Is.EqualTo(ScenarioType.Quarantine));
            Assert.That(passengerCase.ExpectedDecision, Is.EqualTo(Decision.Detain));
            Assert.That(ValidationService.ValidateDecision(passengerCase, Decision.Detain, new List<ToolType> { ToolType.Interview }).Correct, Is.True);
        }

        private static PassengerCase FindCase(ViolationCode code)
        {
            return ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed)
                .Queue
                .First(item => item.Violations.Any(violation => violation.Code == code));
        }
    }
}

