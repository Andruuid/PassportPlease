using System.Collections.Generic;

namespace GateCheck.Core
{
    public static class ShiftSimulation
    {
        public static RunResult SimulatePerfectRun(Shift shift)
        {
            int score = 0;
            int streak = 0;
            int bestStreak = 0;
            int correct = 0;
            int nBackCorrect = 0;
            int nBackTotal = 0;
            int correctDetains = 0;
            int correctTrainCases = 0;
            int correctCruiseCases = 0;
            int correctAlertCases = 0;
            int correctQuarantineCases = 0;
            bool solvedQuarantine = false;
            int nBackLevel = 1;
            var history = new List<NBackCue>();
            var recentNBack = new List<bool>();

            for (int i = 0; i < shift.Queue.Count; i++)
            {
                PassengerCase passengerCase = shift.Queue[i];
                List<ToolType> tools = ToolsForCase(passengerCase);
                NBackPrompt prompt = NBackService.CreatePrompt(history, passengerCase.NBackCue, nBackLevel);
                NBackAnswer nBackAnswer = NBackService.ScoreAnswer(prompt, prompt == null ? (bool?)null : prompt.IsMatch);
                ValidationResult validation = ValidationService.ValidateDecision(passengerCase, passengerCase.ExpectedDecision, tools);
                ScoreBreakdown breakdown = ScoringService.ScoreDecision(new ScoreInput
                {
                    Validation = validation,
                    CaseSeconds = 8,
                    StreakBefore = streak,
                    UsedTools = tools,
                    NBackAnswer = nBackAnswer
                });

                score = score + breakdown.TotalDelta;
                streak = breakdown.NextStreak;
                bestStreak = bestStreak > streak ? bestStreak : streak;
                correct += validation.Correct ? 1 : 0;

                if (passengerCase.ExpectedDecision == Decision.Detain)
                {
                    correctDetains++;
                }

                if (passengerCase.Scenario == ScenarioType.Quarantine)
                {
                    solvedQuarantine = true;
                }

                if (validation.Correct)
                {
                    if (passengerCase.Scenario == ScenarioType.Train)
                    {
                        correctTrainCases++;
                    }

                    if (passengerCase.Scenario == ScenarioType.Cruise)
                    {
                        correctCruiseCases++;
                    }

                    if (passengerCase.Scenario == ScenarioType.Quarantine)
                    {
                        correctQuarantineCases++;
                    }

                    if (IsAlertCase(passengerCase))
                    {
                        correctAlertCases++;
                    }
                }

                if (nBackAnswer != null)
                {
                    nBackCorrect += nBackAnswer.Correct ? 1 : 0;
                    nBackTotal++;
                    recentNBack.Add(nBackAnswer.Correct);
                    while (recentNBack.Count > 5)
                    {
                        recentNBack.RemoveAt(0);
                    }

                    int recentCorrect = 0;
                    for (int j = 0; j < recentNBack.Count; j++)
                    {
                        recentCorrect += recentNBack[j] ? 1 : 0;
                    }

                    nBackLevel = NBackService.NextLevel(nBackLevel, recentCorrect, recentNBack.Count);
                }

                history.Add(passengerCase.NBackCue);
            }

            return new RunResult
            {
                Id = shift.Seed + "-perfect",
                Seed = shift.Seed,
                Score = score < 0 ? 0 : score,
                Processed = shift.Queue.Count,
                Correct = correct,
                Citations = 0,
                BestStreak = bestStreak,
                NBackCorrect = nBackCorrect,
                NBackTotal = nBackTotal,
                CompletedAt = "2031-05-25T06:43:00Z",
                CorrectDetains = correctDetains,
                SolvedQuarantineCase = solvedQuarantine,
                CorrectTrainCases = correctTrainCases,
                CorrectCruiseCases = correctCruiseCases,
                CorrectAlertCases = correctAlertCases,
                CorrectQuarantineCases = correctQuarantineCases
            };
        }

        private static bool IsAlertCase(PassengerCase passengerCase)
        {
            if (passengerCase.EventTitle == "Airport Alert Wave")
            {
                return true;
            }

            for (int i = 0; i < passengerCase.Violations.Count; i++)
            {
                if (passengerCase.Violations[i].Code == ViolationCode.AlertGate)
                {
                    return true;
                }
            }

            return false;
        }

        private static List<ToolType> ToolsForCase(PassengerCase passengerCase)
        {
            var tools = new List<ToolType>();

            for (int i = 0; i < passengerCase.Violations.Count; i++)
            {
                ToolType? revealTool = passengerCase.Violations[i].RevealTool;
                if (revealTool.HasValue && !tools.Contains(revealTool.Value))
                {
                    tools.Add(revealTool.Value);
                }
            }

            return tools;
        }
    }
}
