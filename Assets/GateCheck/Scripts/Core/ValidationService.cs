using System.Collections.Generic;

namespace GateCheck.Core
{
    public static class ValidationService
    {
        public static bool IsViolationRevealed(Violation violation, IReadOnlyList<ToolType> usedTools)
        {
            if (violation == null)
            {
                return false;
            }

            if (!violation.RevealTool.HasValue)
            {
                return true;
            }

            return ContainsTool(usedTools, violation.RevealTool.Value);
        }

        public static ValidationResult ValidateDecision(PassengerCase passengerCase, Decision decision, IReadOnlyList<ToolType> usedTools)
        {
            bool correct = decision == passengerCase.ExpectedDecision;
            List<Violation> revealedViolations = GetRevealedViolations(passengerCase.Violations, usedTools);
            List<Violation> visibleReasons = revealedViolations.Count > 0 ? revealedViolations : passengerCase.Violations;
            bool missedDetain = passengerCase.ExpectedDecision == Decision.Detain && decision != passengerCase.ExpectedDecision;

            var result = new ValidationResult
            {
                Correct = correct,
                ExpectedDecision = passengerCase.ExpectedDecision,
                ReceivedDecision = decision,
                PrimaryReason = GetPrimaryReason(correct, passengerCase.ExpectedDecision, visibleReasons),
                MissedDetain = missedDetain,
                Citations = new List<string>()
            };

            if (!correct)
            {
                for (int i = 0; i < visibleReasons.Count; i++)
                {
                    result.Citations.Add(visibleReasons[i].Label);
                }

                result.Citations.Add("Correct action: " + passengerCase.ExpectedDecision);
            }

            return result;
        }

        public static CheckFeedback GetCheckFeedback(PassengerCase passengerCase, CheckKey check, IReadOnlyList<ToolType> usedTools)
        {
            Violation violation = FindViolation(passengerCase.Violations, check);

            if (violation == null)
            {
                return new CheckFeedback
                {
                    Status = CheckFeedbackStatus.Match,
                    Message = "Matching data."
                };
            }

            if (!IsViolationRevealed(violation, usedTools))
            {
                return new CheckFeedback
                {
                    Status = CheckFeedbackStatus.Hidden,
                    Message = "No visible proof yet. Try " + violation.RevealTool.Value + "."
                };
            }

            return new CheckFeedback
            {
                Status = CheckFeedbackStatus.Mismatch,
                Message = violation.Detail
            };
        }

        private static string GetPrimaryReason(bool correct, Decision expectedDecision, List<Violation> visibleReasons)
        {
            if (visibleReasons != null && visibleReasons.Count > 0)
            {
                return visibleReasons[0].Detail;
            }

            return correct ? "All visible papers line up." : "This traveler should be " + expectedDecision + ".";
        }

        private static List<Violation> GetRevealedViolations(IReadOnlyList<Violation> violations, IReadOnlyList<ToolType> usedTools)
        {
            var revealed = new List<Violation>();

            if (violations == null)
            {
                return revealed;
            }

            for (int i = 0; i < violations.Count; i++)
            {
                if (IsViolationRevealed(violations[i], usedTools))
                {
                    revealed.Add(violations[i]);
                }
            }

            return revealed;
        }

        private static Violation FindViolation(IReadOnlyList<Violation> violations, CheckKey check)
        {
            if (violations == null)
            {
                return null;
            }

            for (int i = 0; i < violations.Count; i++)
            {
                if (violations[i].Check == check)
                {
                    return violations[i];
                }
            }

            return null;
        }

        private static bool ContainsTool(IReadOnlyList<ToolType> usedTools, ToolType tool)
        {
            if (usedTools == null)
            {
                return false;
            }

            for (int i = 0; i < usedTools.Count; i++)
            {
                if (usedTools[i] == tool)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

