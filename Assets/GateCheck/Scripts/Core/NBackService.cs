using System.Collections.Generic;

namespace GateCheck.Core
{
    public static class NBackService
    {
        private static readonly NBackFieldSpec[] PromptFields =
        {
            new NBackFieldSpec(NBackField.Destination, "destination"),
            new NBackFieldSpec(NBackField.BagColor, "bag color"),
            new NBackFieldSpec(NBackField.Phrase, "spoken phrase"),
            new NBackFieldSpec(NBackField.SeatZone, "seat zone"),
            new NBackFieldSpec(NBackField.PassportIcon, "passport icon")
        };

        public static NBackPrompt CreatePrompt(IReadOnlyList<NBackCue> history, NBackCue current, int level)
        {
            if (history == null || current == null || history.Count < level)
            {
                return null;
            }

            NBackFieldSpec field = PromptFields[(history.Count + level) % PromptFields.Length];
            NBackCue previous = history[history.Count - level];
            string currentValue = GetValue(current, field.Field);
            string previousValue = GetValue(previous, field.Field);

            return new NBackPrompt
            {
                Level = level,
                Field = field.Field,
                Label = field.Label,
                CurrentValue = currentValue,
                PreviousValue = previousValue,
                IsMatch = currentValue == previousValue
            };
        }

        public static NBackAnswer ScoreAnswer(NBackPrompt prompt, bool? answeredMatch)
        {
            if (prompt == null || !answeredMatch.HasValue)
            {
                return null;
            }

            return new NBackAnswer
            {
                Prompt = prompt,
                AnsweredMatch = answeredMatch.Value,
                Correct = prompt.IsMatch == answeredMatch.Value
            };
        }

        public static int NextLevel(int level, int recentCorrect, int recentTotal)
        {
            if (recentTotal < 4)
            {
                return level;
            }

            double accuracy = (double)recentCorrect / recentTotal;
            if (accuracy >= 0.8)
            {
                return level >= 3 ? 3 : level + 1;
            }

            if (accuracy <= 0.45)
            {
                return level <= 1 ? 1 : level - 1;
            }

            return level;
        }

        private static string GetValue(NBackCue cue, NBackField field)
        {
            switch (field)
            {
                case NBackField.BagColor:
                    return cue.BagColor;
                case NBackField.Phrase:
                    return cue.Phrase;
                case NBackField.SeatZone:
                    return cue.SeatZone;
                case NBackField.PassportIcon:
                    return cue.PassportIcon;
                default:
                    return cue.Destination;
            }
        }

        private readonly struct NBackFieldSpec
        {
            public readonly NBackField Field;
            public readonly string Label;

            public NBackFieldSpec(NBackField field, string label)
            {
                Field = field;
                Label = label;
            }
        }
    }
}

