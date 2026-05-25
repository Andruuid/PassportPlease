using GateCheck.Core;

namespace GateCheck.UI
{
    public static class GateCheckSession
    {
        public static Shift ActiveShift { get; private set; }
        public static RunResult LastRunResult { get; private set; }
        public static GameProgress LastProgress { get; private set; }
        public static bool LastProgressSaved { get; private set; }
        public static string LastProgressMessage { get; private set; }

        public static Shift PrepareDefaultShift()
        {
            return PrepareShift(GateCheckConstants.DefaultSeed, GateCheckConstants.DefaultShiftSeconds);
        }

        public static Shift PrepareShift(int seed, int durationSeconds)
        {
            ActiveShift = ShiftGenerator.CreateShift(seed, durationSeconds);
            LastRunResult = null;
            LastProgressSaved = false;
            LastProgressMessage = string.Empty;
            return ActiveShift;
        }

        public static Shift EnsureShift()
        {
            return ActiveShift ?? PrepareDefaultShift();
        }

        public static void StoreRunResult(RunResult result)
        {
            LastRunResult = result;
        }

        public static void StoreProgress(GameProgress progress, string message, bool saved)
        {
            LastProgress = progress;
            LastProgressMessage = message;
            LastProgressSaved = saved;
        }

        public static void Clear()
        {
            ActiveShift = null;
            LastRunResult = null;
            LastProgress = null;
            LastProgressSaved = false;
            LastProgressMessage = string.Empty;
        }
    }
}
