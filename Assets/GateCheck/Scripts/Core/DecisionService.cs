using System.Collections.Generic;

namespace GateCheck.Core
{
    public static class DecisionService
    {
        public static Decision DecideExpectedAction(IReadOnlyList<Violation> violations)
        {
            if (violations != null)
            {
                for (int i = 0; i < violations.Count; i++)
                {
                    if (violations[i].Severity == ViolationSeverity.Detain)
                    {
                        return Decision.Detain;
                    }
                }

                if (violations.Count > 0)
                {
                    return Decision.Deny;
                }
            }

            return Decision.Approve;
        }
    }
}

