using System;
using System.Collections.Generic;
using GateCheck.Core;

namespace GateCheck.UI
{
    public sealed class ShiftRunState
    {
        public const double ToolTimeCostSeconds = 1.5;

        private readonly List<ToolType> usedTools = new List<ToolType>();
        private readonly List<NBackCue> nBackHistory = new List<NBackCue>();
        private readonly List<bool> recentNBack = new List<bool>();
        private readonly Action<string, IReadOnlyDictionary<string, object>> logEvent;
        private readonly bool includeExpectedDecision;
        private readonly Func<DateTime> getUtcNow;

        public ShiftRunState(
            Shift shift,
            Action<string, IReadOnlyDictionary<string, object>> logEvent = null,
            bool includeExpectedDecision = false,
            Func<DateTime> getUtcNow = null)
        {
            Shift = shift ?? throw new ArgumentNullException(nameof(shift));
            this.logEvent = logEvent;
            this.includeExpectedDecision = includeExpectedDecision;
            this.getUtcNow = getUtcNow ?? (() => DateTime.UtcNow);
            RemainingSeconds = shift.DurationSeconds;
            NBackLevel = 1;

            Log("shift_start", new Dictionary<string, object>
            {
                { "seed", shift.Seed },
                { "duration", shift.DurationSeconds },
                { "queueLength", shift.Queue.Count }
            });

            if (shift.Queue.Count == 0)
            {
                FinishShift("empty_queue");
            }
            else
            {
                StartCurrentCase();
            }
        }

        public Shift Shift { get; }
        public int CurrentIndex { get; private set; }
        public double RemainingSeconds { get; private set; }
        public double CaseSeconds { get; private set; }
        public int Score { get; private set; }
        public int Processed { get; private set; }
        public int Correct { get; private set; }
        public int Citations { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public int NBackLevel { get; private set; }
        public int NBackCorrect { get; private set; }
        public int NBackTotal { get; private set; }
        public int CorrectDetains { get; private set; }
        public int CorrectTrainCases { get; private set; }
        public int CorrectCruiseCases { get; private set; }
        public int CorrectAlertCases { get; private set; }
        public int CorrectQuarantineCases { get; private set; }
        public bool SolvedQuarantineCase { get; private set; }
        public bool IsFinished { get; private set; }
        public NBackPrompt CurrentPrompt { get; private set; }
        public bool? SelectedNBackAnswer { get; private set; }
        public CheckKey? LastCheck { get; private set; }
        public CheckFeedback LastCheckFeedback { get; private set; }
        public ValidationResult LastValidation { get; private set; }
        public ScoreBreakdown LastScoreBreakdown { get; private set; }
        public string LastDecisionSummary { get; private set; }
        public RunResult LastRunResult { get; private set; }

        public PassengerCase CurrentCase
        {
            get
            {
                if (CurrentIndex < 0 || CurrentIndex >= Shift.Queue.Count)
                {
                    return null;
                }

                return Shift.Queue[CurrentIndex];
            }
        }

        public IReadOnlyList<ToolType> UsedTools
        {
            get { return usedTools; }
        }

        public bool HasUsedTool(ToolType tool)
        {
            return usedTools.Contains(tool);
        }

        public void Tick(double deltaSeconds)
        {
            if (IsFinished || deltaSeconds <= 0)
            {
                return;
            }

            RemainingSeconds -= deltaSeconds;
            CaseSeconds += deltaSeconds;

            if (RemainingSeconds <= 0)
            {
                RemainingSeconds = 0;
                FinishShift("timer");
            }
        }

        public void UseTool(ToolType tool)
        {
            if (IsFinished || usedTools.Contains(tool))
            {
                return;
            }

            usedTools.Add(tool);
            RemainingSeconds = Math.Max(0, RemainingSeconds - ToolTimeCostSeconds);
            CaseSeconds += ToolTimeCostSeconds;

            Log("tool_use", new Dictionary<string, object>
            {
                { "caseId", CurrentCase == null ? string.Empty : CurrentCase.Id },
                { "tool", tool.ToString() },
                { "timeCost", ToolTimeCostSeconds }
            });

            if (LastCheck.HasValue && CurrentCase != null)
            {
                LastCheckFeedback = ValidationService.GetCheckFeedback(CurrentCase, LastCheck.Value, usedTools);
            }

            if (RemainingSeconds <= 0)
            {
                FinishShift("timer");
            }
        }

        public CheckFeedback SelectCheck(CheckKey check)
        {
            if (CurrentCase == null)
            {
                return null;
            }

            LastCheck = check;
            LastCheckFeedback = ValidationService.GetCheckFeedback(CurrentCase, check, usedTools);

            Log("check_feedback", new Dictionary<string, object>
            {
                { "caseId", CurrentCase.Id },
                { "check", check.ToString() },
                { "status", LastCheckFeedback.Status.ToString() },
                { "message", LastCheckFeedback.Message }
            });

            return LastCheckFeedback;
        }

        public void SetNBackAnswer(bool answeredMatch)
        {
            if (CurrentPrompt == null || IsFinished)
            {
                return;
            }

            SelectedNBackAnswer = answeredMatch;
        }

        public RunResult SubmitDecision(Decision decision)
        {
            if (IsFinished)
            {
                return LastRunResult;
            }

            PassengerCase passengerCase = CurrentCase;
            if (passengerCase == null)
            {
                return FinishShift("missing_case");
            }

            NBackAnswer nBackAnswer = NBackService.ScoreAnswer(CurrentPrompt, SelectedNBackAnswer);
            ValidationResult validation = ValidationService.ValidateDecision(passengerCase, decision, usedTools);
            ScoreBreakdown scoreBreakdown = ScoringService.ScoreDecision(new ScoreInput
            {
                Validation = validation,
                CaseSeconds = CaseSeconds,
                StreakBefore = Streak,
                UsedTools = new List<ToolType>(usedTools),
                NBackAnswer = nBackAnswer
            });

            LastValidation = validation;
            LastScoreBreakdown = scoreBreakdown;
            Score = Math.Max(0, Score + scoreBreakdown.TotalDelta);
            Streak = scoreBreakdown.NextStreak;
            BestStreak = Math.Max(BestStreak, Streak);
            Processed++;

            if (validation.Correct)
            {
                Correct++;
                TrackScenarioMastery(passengerCase);
            }
            else
            {
                Citations++;
            }

            if (validation.Correct && validation.ExpectedDecision == Decision.Detain)
            {
                CorrectDetains++;
            }

            if (validation.Correct && passengerCase.Scenario == ScenarioType.Quarantine)
            {
                SolvedQuarantineCase = true;
            }

            UpdateNBack(nBackAnswer, passengerCase);
            LogDecision(passengerCase, decision, validation, scoreBreakdown);

            LastDecisionSummary = validation.Correct
                ? "Stamped correct. +" + scoreBreakdown.TotalDelta + " points."
                : "Citation: " + validation.PrimaryReason;

            nBackHistory.Add(passengerCase.NBackCue);
            CurrentIndex++;

            if (CurrentIndex >= Shift.Queue.Count || RemainingSeconds <= 0)
            {
                return FinishShift(CurrentIndex >= Shift.Queue.Count ? "queue_complete" : "timer");
            }

            StartCurrentCase();
            return null;
        }

        public RunResult FinishShift(string reason)
        {
            if (IsFinished)
            {
                return LastRunResult;
            }

            IsFinished = true;
            LastRunResult = new RunResult
            {
                Id = Shift.Seed + "-" + getUtcNow().Ticks,
                Seed = Shift.Seed,
                Score = Score,
                Processed = Processed,
                Correct = Correct,
                Citations = Citations,
                BestStreak = BestStreak,
                NBackCorrect = NBackCorrect,
                NBackTotal = NBackTotal,
                CompletedAt = getUtcNow().ToString("o"),
                CorrectDetains = CorrectDetains,
                SolvedQuarantineCase = SolvedQuarantineCase,
                CorrectTrainCases = CorrectTrainCases,
                CorrectCruiseCases = CorrectCruiseCases,
                CorrectAlertCases = CorrectAlertCases,
                CorrectQuarantineCases = CorrectQuarantineCases
            };

            Log("shift_end", new Dictionary<string, object>
            {
                { "reason", reason },
                { "seed", LastRunResult.Seed },
                { "score", LastRunResult.Score },
                { "processed", LastRunResult.Processed },
                { "correct", LastRunResult.Correct },
                { "citations", LastRunResult.Citations },
                { "bestStreak", LastRunResult.BestStreak },
                { "nBackCorrect", LastRunResult.NBackCorrect },
                { "nBackTotal", LastRunResult.NBackTotal }
            });

            Log("run_result", new Dictionary<string, object>
            {
                { "id", LastRunResult.Id },
                { "score", LastRunResult.Score },
                { "processed", LastRunResult.Processed },
                { "correctDetains", LastRunResult.CorrectDetains },
                { "solvedQuarantineCase", LastRunResult.SolvedQuarantineCase },
                { "correctTrainCases", LastRunResult.CorrectTrainCases },
                { "correctCruiseCases", LastRunResult.CorrectCruiseCases },
                { "correctAlertCases", LastRunResult.CorrectAlertCases },
                { "correctQuarantineCases", LastRunResult.CorrectQuarantineCases }
            });

            return LastRunResult;
        }

        private void StartCurrentCase()
        {
            usedTools.Clear();
            CaseSeconds = 0;
            SelectedNBackAnswer = null;
            LastCheck = null;
            LastCheckFeedback = null;
            LastValidation = null;
            LastScoreBreakdown = null;

            PassengerCase passengerCase = CurrentCase;
            CurrentPrompt = NBackService.CreatePrompt(nBackHistory, passengerCase.NBackCue, NBackLevel);

            var fields = new Dictionary<string, object>
            {
                { "caseId", passengerCase.Id },
                { "index", passengerCase.Index },
                { "scenario", passengerCase.Scenario.ToString() },
                { "eventTitle", passengerCase.EventTitle ?? string.Empty }
            };

            if (includeExpectedDecision)
            {
                fields.Add("expectedDecision", passengerCase.ExpectedDecision.ToString());
            }

            Log("case_start", fields);

            if (CurrentPrompt != null)
            {
                Log("nback_prompt", new Dictionary<string, object>
                {
                    { "caseId", passengerCase.Id },
                    { "level", CurrentPrompt.Level },
                    { "field", CurrentPrompt.Field.ToString() },
                    { "isMatch", CurrentPrompt.IsMatch }
                });
            }
        }

        private void UpdateNBack(NBackAnswer answer, PassengerCase passengerCase)
        {
            if (answer == null)
            {
                return;
            }

            NBackTotal++;
            if (answer.Correct)
            {
                NBackCorrect++;
            }

            recentNBack.Add(answer.Correct);
            while (recentNBack.Count > 5)
            {
                recentNBack.RemoveAt(0);
            }

            int recentCorrect = 0;
            for (int i = 0; i < recentNBack.Count; i++)
            {
                if (recentNBack[i])
                {
                    recentCorrect++;
                }
            }

            NBackLevel = NBackService.NextLevel(NBackLevel, recentCorrect, recentNBack.Count);

            Log("nback_result", new Dictionary<string, object>
            {
                { "caseId", passengerCase.Id },
                { "answeredMatch", answer.AnsweredMatch },
                { "correct", answer.Correct },
                { "nextLevel", NBackLevel }
            });
        }

        private void TrackScenarioMastery(PassengerCase passengerCase)
        {
            if (passengerCase.Scenario == ScenarioType.Train)
            {
                CorrectTrainCases++;
            }

            if (passengerCase.Scenario == ScenarioType.Cruise)
            {
                CorrectCruiseCases++;
            }

            if (passengerCase.Scenario == ScenarioType.Quarantine)
            {
                CorrectQuarantineCases++;
            }

            if (IsAlertCase(passengerCase))
            {
                CorrectAlertCases++;
            }
        }

        private static bool IsAlertCase(PassengerCase passengerCase)
        {
            return passengerCase.EventTitle == "Airport Alert Wave" ||
                   HasViolation(passengerCase, ViolationCode.AlertGate);
        }

        private static bool HasViolation(PassengerCase passengerCase, ViolationCode code)
        {
            if (passengerCase == null || passengerCase.Violations == null)
            {
                return false;
            }

            for (int i = 0; i < passengerCase.Violations.Count; i++)
            {
                if (passengerCase.Violations[i].Code == code)
                {
                    return true;
                }
            }

            return false;
        }

        private void LogDecision(PassengerCase passengerCase, Decision decision, ValidationResult validation, ScoreBreakdown score)
        {
            var fields = new Dictionary<string, object>
            {
                { "caseId", passengerCase.Id },
                { "decision", decision.ToString() },
                { "caseSeconds", Math.Round(CaseSeconds, 2) },
                { "usedTools", usedTools.Count },
                { "correct", validation.Correct }
            };

            if (includeExpectedDecision)
            {
                fields.Add("expectedDecision", validation.ExpectedDecision.ToString());
            }

            Log("decision_submitted", fields);
            Log("score_breakdown", new Dictionary<string, object>
            {
                { "caseId", passengerCase.Id },
                { "totalDelta", score.TotalDelta },
                { "base", score.Base },
                { "speed", score.Speed },
                { "streak", score.Streak },
                { "nBack", score.NBack },
                { "toolPenalty", score.ToolPenalty },
                { "citationPenalty", score.CitationPenalty },
                { "riskBonus", score.RiskBonus },
                { "displayScore", Score }
            });

            if (!validation.Correct)
            {
                Log(validation.MissedDetain ? "missed_detain" : "citation", new Dictionary<string, object>
                {
                    { "caseId", passengerCase.Id },
                    { "primaryReason", validation.PrimaryReason },
                    { "citationCount", validation.Citations.Count }
                });
            }
        }

        private void Log(string eventName, IReadOnlyDictionary<string, object> fields)
        {
            if (logEvent != null)
            {
                logEvent(eventName, fields);
            }
        }
    }
}
