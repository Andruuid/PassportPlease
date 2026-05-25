using System;

namespace GateCheck.Core
{
    public static class ScoringService
    {
        public static ScoreBreakdown ScoreDecision(ScoreInput input)
        {
            bool correct = input.Validation.Correct;
            int baseScore = correct ? BaseForExpected(input.Validation.ExpectedDecision) : 0;
            int speed = correct ? Clamp((int)Math.Round((22.0 - input.CaseSeconds) * 4.0, MidpointRounding.AwayFromZero), 0, 80) : 0;
            int streak = correct ? Math.Min(70, input.StreakBefore * 9) : 0;
            int riskBonus = correct && input.Validation.ExpectedDecision == Decision.Detain ? 55 : 0;
            int toolPenalty = (input.UsedTools == null ? 0 : input.UsedTools.Count) * -8;
            int nBack = input.NBackAnswer == null ? 0 : (input.NBackAnswer.Correct ? input.NBackAnswer.Prompt.Level * 25 : -35);
            int citationPenalty = correct ? 0 : (input.Validation.MissedDetain ? -110 : -75);
            int totalDelta = baseScore + speed + streak + riskBonus + toolPenalty + nBack + citationPenalty;

            return new ScoreBreakdown
            {
                TotalDelta = totalDelta,
                Base = baseScore,
                Speed = speed,
                Streak = streak,
                NBack = nBack,
                ToolPenalty = toolPenalty,
                CitationPenalty = citationPenalty,
                RiskBonus = riskBonus,
                NextStreak = correct ? input.StreakBefore + 1 : 0
            };
        }

        private static int BaseForExpected(Decision expected)
        {
            switch (expected)
            {
                case Decision.Detain:
                    return 140;
                case Decision.Deny:
                    return 105;
                default:
                    return 80;
            }
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }
}

