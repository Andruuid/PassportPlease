using System.Collections.Generic;

namespace GateCheck.Core
{
    public static class RuleService
    {
        public static List<ShiftRule> GetActiveRules(IReadOnlyList<ShiftRule> rules, int caseIndex)
        {
            var activeRules = new List<ShiftRule>();

            if (rules == null)
            {
                return activeRules;
            }

            for (int i = 0; i < rules.Count; i++)
            {
                if (rules[i].StartsAtCase <= caseIndex)
                {
                    activeRules.Add(rules[i]);
                }
            }

            return activeRules;
        }
    }
}

