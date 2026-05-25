using System.Collections.Generic;
using System.Linq;
using GateCheck.Core;
using NUnit.Framework;

namespace GateCheck.Tests
{
    public sealed class ShiftGeneratorTests
    {
        [Test]
        public void CreateShiftIsDeterministicForSeed()
        {
            Shift first = ShiftGenerator.CreateShift(12345);
            Shift second = ShiftGenerator.CreateShift(12345);

            Assert.That(first.Queue.Select(item => item.Id), Is.EqualTo(second.Queue.Select(item => item.Id)));
            Assert.That(first.Queue.Select(item => item.Passenger.Name), Is.EqualTo(second.Queue.Select(item => item.Passenger.Name)));
            Assert.That(first.Queue.Select(item => item.ExpectedDecision), Is.EqualTo(second.Queue.Select(item => item.ExpectedDecision)));
        }

        [Test]
        public void CreateShiftBuildsDefaultQueueLengthAndExpectedDecisions()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);

            Assert.That(shift.Queue, Has.Count.EqualTo(GateCheckConstants.DefaultQueueLength));
            Assert.That(shift.Queue.All(item => item.ExpectedDecision == DecisionService.DecideExpectedAction(item.Violations)), Is.True);
        }

        [Test]
        public void DefaultShiftIncludesEveryPhaseOneScenario()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);

            Assert.That(shift.Queue.Any(item => item.Scenario == ScenarioType.Airport), Is.True);
            Assert.That(shift.Queue.Any(item => item.Scenario == ScenarioType.Train), Is.True);
            Assert.That(shift.Queue.Any(item => item.Scenario == ScenarioType.Cruise), Is.True);
            Assert.That(shift.Queue.Any(item => item.Scenario == ScenarioType.Quarantine), Is.True);
        }

        [Test]
        public void DefaultShiftKeepsSidequestLearningOrderAndCoverage()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);

            Assert.That(shift.Queue.FindIndex(item => item.Scenario == ScenarioType.Train), Is.GreaterThanOrEqualTo(6));
            Assert.That(shift.Queue.FindIndex(item => item.Scenario == ScenarioType.Cruise), Is.GreaterThanOrEqualTo(10));
            Assert.That(shift.Queue.FindIndex(item => item.EventTitle == "Airport Alert Wave"), Is.GreaterThanOrEqualTo(14));
            Assert.That(shift.Queue.FindIndex(item => item.Scenario == ScenarioType.Quarantine), Is.GreaterThanOrEqualTo(22));
            Assert.That(shift.Queue.Count(item => item.Scenario == ScenarioType.Train), Is.GreaterThanOrEqualTo(4));
            Assert.That(shift.Queue.Count(item => item.Scenario == ScenarioType.Cruise), Is.GreaterThanOrEqualTo(4));
            Assert.That(shift.Queue.Count(item => item.EventTitle == "Airport Alert Wave"), Is.GreaterThanOrEqualTo(3));
            Assert.That(shift.Queue.Count(item => item.Scenario == ScenarioType.Quarantine), Is.EqualTo(2));
            Assert.That(shift.Queue.Any(item => item.Scenario == ScenarioType.Train && item.ExpectedDecision == Decision.Approve), Is.True);
            Assert.That(shift.Queue.Any(item => item.Scenario == ScenarioType.Cruise && item.ExpectedDecision == Decision.Approve), Is.True);
        }

        [Test]
        public void DefaultShiftIncludesPhaseOneViolationCoverage()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);
            var codes = new HashSet<ViolationCode>(shift.Queue.SelectMany(item => item.Violations).Select(item => item.Code));

            Assert.That(codes.Contains(ViolationCode.ExpiredPassport), Is.True);
            Assert.That(codes.Contains(ViolationCode.NameMismatch), Is.True);
            Assert.That(codes.Contains(ViolationCode.MissingVisa), Is.True);
            Assert.That(codes.Contains(ViolationCode.WrongGate), Is.True);
            Assert.That(codes.Contains(ViolationCode.BagMismatch), Is.True);
            Assert.That(codes.Contains(ViolationCode.WatchlistHit), Is.True);
            Assert.That(codes.Contains(ViolationCode.Smuggler), Is.True);
            Assert.That(codes.Contains(ViolationCode.RouteMismatch), Is.True);
            Assert.That(codes.Contains(ViolationCode.SeatMismatch), Is.True);
            Assert.That(codes.Contains(ViolationCode.ManifestMismatch), Is.True);
            Assert.That(codes.Contains(ViolationCode.InvalidCabin), Is.True);
            Assert.That(codes.Contains(ViolationCode.CrewBadgeMismatch), Is.True);
            Assert.That(codes.Contains(ViolationCode.AlertGate), Is.True);
            Assert.That(codes.Contains(ViolationCode.InvalidHealthStamp), Is.True);
            Assert.That(codes.Contains(ViolationCode.ContaminatedScan), Is.True);
        }

        [Test]
        public void RuleServiceReturnsRulesActiveAtCaseIndex()
        {
            List<ShiftRule> rules = ShiftGenerator.CreateRules();

            List<ShiftRule> early = RuleService.GetActiveRules(rules, 0);
            List<ShiftRule> late = RuleService.GetActiveRules(rules, 22);

            Assert.That(early.Any(rule => rule.Id == "date"), Is.True);
            Assert.That(early.Any(rule => rule.Id == "train"), Is.False);
            Assert.That(late.Any(rule => rule.Id == "train"), Is.True);
            Assert.That(late.Any(rule => rule.Id == "quarantine"), Is.True);
        }

        [Test]
        public void SidequestCasesExposeReadableComparisonData()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);

            foreach (PassengerCase passengerCase in shift.Queue.Where(item => item.Scenario == ScenarioType.Train))
            {
                Assert.That(passengerCase.Documents.Route, Is.Not.Empty);
                Assert.That(passengerCase.Documents.TrainStamp, Does.Contain("zone"));
                Assert.That(ShiftGenerator.GetExpectedSeatZoneFromStamp(passengerCase.Documents.TrainStamp), Is.Not.EqualTo("unknown"));
                Assert.That(ShiftGenerator.GetSeatZone(passengerCase.Documents.Seat), Is.Not.EqualTo("invalid"));
            }

            foreach (PassengerCase passengerCase in shift.Queue.Where(item => item.Scenario == ScenarioType.Cruise))
            {
                Assert.That(passengerCase.Documents.ManifestName, Is.Not.Empty);
                Assert.That(passengerCase.Documents.Cabin, Is.Not.Empty);
                Assert.That(passengerCase.Documents.CrewBadge, Is.Not.Empty);
            }

            foreach (PassengerCase passengerCase in shift.Queue.Where(item => item.Scenario == ScenarioType.Quarantine))
            {
                Assert.That(passengerCase.Documents.HealthStamp, Is.Not.Empty);
                Assert.That(passengerCase.Luggage.ScannedItem, Is.Not.Empty);
            }
        }

        [Test]
        public void GeneratedCasesValidateAsSolvableWithExpectedDecision()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);

            foreach (PassengerCase passengerCase in shift.Queue)
            {
                List<ToolType> tools = passengerCase.Violations
                    .Where(violation => violation.RevealTool.HasValue)
                    .Select(violation => violation.RevealTool.Value)
                    .Distinct()
                    .ToList();

                ValidationResult result = ValidationService.ValidateDecision(passengerCase, passengerCase.ExpectedDecision, tools);

                Assert.That(result.Correct, Is.True, passengerCase.Id);
            }
        }

        [Test]
        public void PerfectSimulationProcessesEntireShiftWithoutCitations()
        {
            Shift shift = ShiftGenerator.CreateShift(GateCheckConstants.DefaultSeed);

            RunResult result = ShiftSimulation.SimulatePerfectRun(shift);

            Assert.That(result.Processed, Is.EqualTo(shift.Queue.Count));
            Assert.That(result.Correct, Is.EqualTo(shift.Queue.Count));
            Assert.That(result.Citations, Is.EqualTo(0));
            Assert.That(result.CorrectDetains, Is.GreaterThan(0));
            Assert.That(result.SolvedQuarantineCase, Is.True);
            Assert.That(result.CorrectTrainCases, Is.GreaterThanOrEqualTo(4));
            Assert.That(result.CorrectCruiseCases, Is.GreaterThanOrEqualTo(4));
            Assert.That(result.CorrectAlertCases, Is.GreaterThanOrEqualTo(3));
            Assert.That(result.CorrectQuarantineCases, Is.EqualTo(2));
        }
    }
}
