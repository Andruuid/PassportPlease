using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GateCheck.Core
{
    [DataContract]
    public sealed class Violation
    {
        [DataMember(Order = 0)] public ViolationCode Code;
        [DataMember(Order = 1)] public ViolationSeverity Severity;
        [DataMember(Order = 2)] public CheckKey Check;
        [DataMember(Order = 3)] public string Label;
        [DataMember(Order = 4)] public string Detail;
        [DataMember(Order = 5)] public ToolType? RevealTool;
    }

    [DataContract]
    public sealed class PassengerProfile
    {
        [DataMember(Order = 0)] public string Name;
        [DataMember(Order = 1)] public string Alias;
        [DataMember(Order = 2)] public string Nationality;
        [DataMember(Order = 3)] public int Age;
        [DataMember(Order = 4)] public string FaceCode;
        [DataMember(Order = 5)] public string Phrase;
    }

    [DataContract]
    public sealed class Documents
    {
        [DataMember(Order = 0)] public string PassportName;
        [DataMember(Order = 1)] public string PassportNumber;
        [DataMember(Order = 2)] public string PassportIcon;
        [DataMember(Order = 3)] public string Expiry;
        [DataMember(Order = 4)] public string VisaName;
        [DataMember(Order = 5)] public string VisaCountry;
        [DataMember(Order = 6)] public string BoardingName;
        [DataMember(Order = 7)] public string BoardingFlight;
        [DataMember(Order = 8)] public string BoardingDestination;
        [DataMember(Order = 9)] public string BoardingGate;
        [DataMember(Order = 10)] public string Seat;
        [DataMember(Order = 11)] public string Route;
        [DataMember(Order = 12)] public string TrainStamp;
        [DataMember(Order = 13)] public string ManifestName;
        [DataMember(Order = 14)] public string Cabin;
        [DataMember(Order = 15)] public string CrewBadge;
        [DataMember(Order = 16)] public string HealthStamp;
    }

    [DataContract]
    public sealed class Luggage
    {
        [DataMember(Order = 0)] public string Color;
        [DataMember(Order = 1)] public string TagDestination;
        [DataMember(Order = 2)] public string DeclaredItem;
        [DataMember(Order = 3)] public string ScannedItem;
    }

    [DataContract]
    public sealed class NBackCue
    {
        [DataMember(Order = 0)] public string Destination;
        [DataMember(Order = 1)] public string BagColor;
        [DataMember(Order = 2)] public string Phrase;
        [DataMember(Order = 3)] public string SeatZone;
        [DataMember(Order = 4)] public string PassportIcon;
    }

    [DataContract]
    public sealed class PassengerCase
    {
        [DataMember(Order = 0)] public string Id;
        [DataMember(Order = 1)] public int Index;
        [DataMember(Order = 2)] public ScenarioType Scenario;
        [DataMember(Order = 3)] public string EventTitle;
        [DataMember(Order = 4)] public PassengerProfile Passenger;
        [DataMember(Order = 5)] public Documents Documents;
        [DataMember(Order = 6)] public Luggage Luggage;
        [DataMember(Order = 7)] public List<Violation> Violations = new List<Violation>();
        [DataMember(Order = 8)] public Decision ExpectedDecision;
        [DataMember(Order = 9)] public NBackCue NBackCue;
        [DataMember(Order = 10)] public string Flavor;
    }

    [DataContract]
    public sealed class ShiftRule
    {
        [DataMember(Order = 0)] public string Id;
        [DataMember(Order = 1)] public string Label;
        [DataMember(Order = 2)] public string Detail;
        [DataMember(Order = 3)] public int StartsAtCase;
    }

    [DataContract]
    public sealed class Shift
    {
        [DataMember(Order = 0)] public int Seed;
        [DataMember(Order = 1)] public string StartedAtLabel;
        [DataMember(Order = 2)] public int DurationSeconds;
        [DataMember(Order = 3)] public List<ShiftRule> Rules = new List<ShiftRule>();
        [DataMember(Order = 4)] public List<PassengerCase> Queue = new List<PassengerCase>();
    }

    [DataContract]
    public sealed class CheckFeedback
    {
        [DataMember(Order = 0)] public CheckFeedbackStatus Status;
        [DataMember(Order = 1)] public string Message;
    }

    [DataContract]
    public sealed class ValidationResult
    {
        [DataMember(Order = 0)] public bool Correct;
        [DataMember(Order = 1)] public Decision ExpectedDecision;
        [DataMember(Order = 2)] public Decision ReceivedDecision;
        [DataMember(Order = 3)] public string PrimaryReason;
        [DataMember(Order = 4)] public List<string> Citations = new List<string>();
        [DataMember(Order = 5)] public bool MissedDetain;
    }

    [DataContract]
    public sealed class NBackPrompt
    {
        [DataMember(Order = 0)] public int Level;
        [DataMember(Order = 1)] public NBackField Field;
        [DataMember(Order = 2)] public string Label;
        [DataMember(Order = 3)] public string CurrentValue;
        [DataMember(Order = 4)] public string PreviousValue;
        [DataMember(Order = 5)] public bool IsMatch;
    }

    [DataContract]
    public sealed class NBackAnswer
    {
        [DataMember(Order = 0)] public NBackPrompt Prompt;
        [DataMember(Order = 1)] public bool AnsweredMatch;
        [DataMember(Order = 2)] public bool Correct;
    }

    [DataContract]
    public sealed class ScoreInput
    {
        [DataMember(Order = 0)] public ValidationResult Validation;
        [DataMember(Order = 1)] public double CaseSeconds;
        [DataMember(Order = 2)] public int StreakBefore;
        [DataMember(Order = 3)] public List<ToolType> UsedTools = new List<ToolType>();
        [DataMember(Order = 4)] public NBackAnswer NBackAnswer;
    }

    [DataContract]
    public sealed class ScoreBreakdown
    {
        [DataMember(Order = 0)] public int TotalDelta;
        [DataMember(Order = 1)] public int Base;
        [DataMember(Order = 2)] public int Speed;
        [DataMember(Order = 3)] public int Streak;
        [DataMember(Order = 4)] public int NBack;
        [DataMember(Order = 5)] public int ToolPenalty;
        [DataMember(Order = 6)] public int CitationPenalty;
        [DataMember(Order = 7)] public int RiskBonus;
        [DataMember(Order = 8)] public int NextStreak;
    }

    [DataContract]
    public sealed class RunResult
    {
        [DataMember(Order = 0)] public string Id;
        [DataMember(Order = 1)] public int Seed;
        [DataMember(Order = 2)] public int Score;
        [DataMember(Order = 3)] public int Processed;
        [DataMember(Order = 4)] public int Correct;
        [DataMember(Order = 5)] public int Citations;
        [DataMember(Order = 6)] public int BestStreak;
        [DataMember(Order = 7)] public int NBackCorrect;
        [DataMember(Order = 8)] public int NBackTotal;
        [DataMember(Order = 9)] public string CompletedAt;
        [DataMember(Order = 10)] public int CorrectDetains;
        [DataMember(Order = 11)] public bool SolvedQuarantineCase;
        [DataMember(Order = 12)] public int CorrectTrainCases;
        [DataMember(Order = 13)] public int CorrectCruiseCases;
        [DataMember(Order = 14)] public int CorrectAlertCases;
        [DataMember(Order = 15)] public int CorrectQuarantineCases;
    }

    [DataContract]
    public sealed class GameProgress
    {
        [DataMember(Order = 0)] public int BestScore;
        [DataMember(Order = 1)] public int TotalRuns;
        [DataMember(Order = 2)] public int TotalProcessed;
        [DataMember(Order = 3)] public List<string> UnlockedBadges = new List<string>();
        [DataMember(Order = 4)] public RunResult LastRun;
    }
}
