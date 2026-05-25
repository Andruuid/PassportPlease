using GateCheck.Core;
using UnityEngine;

namespace GateCheck.UI
{
    internal static class GateCheckTheme
    {
        public static readonly Color Background = new Color(0.055f, 0.073f, 0.066f, 1f);
        public static readonly Color Console = new Color(0.086f, 0.118f, 0.107f, 1f);
        public static readonly Color ConsoleRaised = new Color(0.117f, 0.157f, 0.145f, 1f);
        public static readonly Color Paper = new Color(0.953f, 0.902f, 0.784f, 1f);
        public static readonly Color PaperInk = new Color(0.145f, 0.126f, 0.102f, 1f);
        public static readonly Color PaperMuted = new Color(0.345f, 0.297f, 0.230f, 1f);
        public static readonly Color Text = new Color(0.922f, 0.953f, 0.898f, 1f);
        public static readonly Color MutedText = new Color(0.678f, 0.738f, 0.690f, 1f);
        public static readonly Color Line = new Color(0.239f, 0.302f, 0.278f, 1f);
        public static readonly Color Mint = new Color(0.420f, 0.890f, 0.620f, 1f);
        public static readonly Color Amber = new Color(0.965f, 0.667f, 0.259f, 1f);
        public static readonly Color Red = new Color(0.925f, 0.286f, 0.259f, 1f);
        public static readonly Color Blue = new Color(0.310f, 0.608f, 0.839f, 1f);
        public static readonly Color Violet = new Color(0.620f, 0.482f, 0.902f, 1f);
        public static readonly Color WarningGreen = new Color(0.430f, 0.847f, 0.511f, 1f);

        public static Color ScenarioColor(ScenarioType scenario)
        {
            switch (scenario)
            {
                case ScenarioType.Train:
                    return new Color(0.886f, 0.600f, 0.282f, 1f);
                case ScenarioType.Cruise:
                    return new Color(0.282f, 0.706f, 0.761f, 1f);
                case ScenarioType.Quarantine:
                    return WarningGreen;
                default:
                    return Blue;
            }
        }

        public static Color DecisionColor(Decision decision)
        {
            switch (decision)
            {
                case Decision.Deny:
                    return Amber;
                case Decision.Detain:
                    return Red;
                default:
                    return Mint;
            }
        }

        public static Color FeedbackColor(CheckFeedbackStatus status)
        {
            switch (status)
            {
                case CheckFeedbackStatus.Mismatch:
                    return Amber;
                case CheckFeedbackStatus.Hidden:
                    return Violet;
                default:
                    return Mint;
            }
        }
    }
}
