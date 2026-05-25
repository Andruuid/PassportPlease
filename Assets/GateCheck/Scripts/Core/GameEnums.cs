namespace GateCheck.Core
{
    public enum ScenarioType
    {
        Airport,
        Train,
        Cruise,
        Quarantine
    }

    public enum Decision
    {
        Approve,
        Deny,
        Detain
    }

    public enum ToolType
    {
        Search,
        Scanner,
        Interview,
        Watchlist
    }

    public enum CheckKey
    {
        Name,
        Expiry,
        Visa,
        Gate,
        Destination,
        Watchlist,
        Luggage,
        Route,
        Seat,
        Manifest,
        Cabin,
        Crew,
        Health
    }

    public enum ViolationSeverity
    {
        Deny,
        Detain
    }

    public enum ViolationCode
    {
        ExpiredPassport,
        NameMismatch,
        MissingVisa,
        WrongGate,
        WatchlistHit,
        BagMismatch,
        Smuggler,
        RouteMismatch,
        SeatMismatch,
        ManifestMismatch,
        InvalidCabin,
        CrewBadgeMismatch,
        AlertGate,
        InvalidHealthStamp,
        ContaminatedScan
    }

    public enum CheckFeedbackStatus
    {
        Match,
        Mismatch,
        Hidden
    }

    public enum NBackField
    {
        Destination,
        BagColor,
        Phrase,
        SeatZone,
        PassportIcon
    }
}

