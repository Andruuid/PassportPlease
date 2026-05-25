using System.Collections.Generic;

namespace GateCheck.Core
{
    public static class ShiftGenerator
    {
        public const string CurrentDate = "2031-05-25";
        public const string SafeExpiry = "2032-04-18";
        public const string ExpiredDate = "2030-11-02";

        private static readonly string[] FirstNames = { "Mira", "Otto", "Nia", "Basil", "Ada", "Toma", "Rafi", "Juno" };
        private static readonly string[] LastNames = { "Voss", "Kline", "Maru", "Pike", "Sato", "Nadir", "Hale", "Quill" };
        private static readonly string[] Nationalities = { "North Mare", "Lydora", "Bastion", "Selki", "Orba", "Kestrel" };
        private static readonly string[] Destinations = { "Cloud Pier", "Metro Gate", "Harbor Nine", "Sun Loop", "Old Terminal" };
        private static readonly string[] Airlines = { "Skyglass", "AeroMoth", "Blue Tern", "Nimbus Rail", "Pearl Deck" };
        private static readonly string[] BagColors = { "red", "teal", "yellow", "black", "white", "violet" };
        private static readonly string[] Phrases =
        {
            "My suitcase is mostly socks.",
            "I always forget my gate.",
            "The coffee here tastes official.",
            "I am allergic to paperwork.",
            "My aunt invented layovers.",
            "No one told me about the tiny stamps.",
            "The platform clock and I disagree emotionally.",
            "My cruise shoes are more organized than I am.",
            "I coughed once and everyone got dramatic.",
            "This badge came with a very confident lanyard."
        };
        private static readonly string[] PassportIcons = { "sun", "kite", "tower", "wave", "bolt", "leaf" };
        private static readonly string[] DeclaredItems = { "snack tins", "conference badges", "model trains", "deck shoes", "gift mugs", "souvenir whistles", "folding maps" };
        private static readonly string[] HiddenItems = { "signal beads", "false-bottom watch", "silent drill", "cargo dye", "coded walnuts", "unauthorized fog machine", "stamp jammer", "pocket foghorn" };
        private static readonly TrainRouteProfile[] TrainRoutes =
        {
            new TrainRouteProfile("West Rail / Pier Border", "Pier Border", "middle"),
            new TrainRouteProfile("North Loop / Cloud Customs", "Cloud Customs", "front"),
            new TrainRouteProfile("Harbor Shuttle / Old Terminal", "Old Terminal", "rear")
        };
        private static readonly string[] WrongTrainStamps = { "Wrong Valley", "Snack Tunnel", "Moon Platform" };
        private static readonly string[] CruiseCabins = { "D-18", "B-24", "C-31", "A-16" };
        private static readonly string[] RestrictedCabins = { "X-00", "EVIDENCE-7", "BRIG-02" };
        private static readonly string[] InvalidCrewBadges = { "CREW-VOID", "CREW-NOPE", "CREW-000" };
        private static readonly string[] HealthStamps = { "CLEAR-2031-05-25", "GREEN-2031-05-25", "QUIETLY FINE-2031-05-25" };
        private static readonly string[] ExpiredHealthStamps = { "CLEAR-EXPIRED", "GREEN-2030-12-12", "SNEEZE REVIEW-OLD" };
        private static readonly string[] ContaminatedItems = { "wiggling lunchbox", "humming bandage roll", "undead snack container" };

        private static readonly CaseBlueprint[] Blueprints =
        {
            new CaseBlueprint(ScenarioType.Airport),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.ExpiredPassport),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.NameMismatch),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.WrongGate),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.MissingVisa),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.Smuggler),
            new CaseBlueprint(ScenarioType.Train, ViolationCode.RouteMismatch, "Border Train Ticket Inspector"),
            new CaseBlueprint(ScenarioType.Train, ViolationCode.SeatMismatch, "Border Train Ticket Inspector"),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.WatchlistHit),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.BagMismatch),
            new CaseBlueprint(ScenarioType.Cruise, ViolationCode.ManifestMismatch, "Cruise Ship Raid"),
            new CaseBlueprint(ScenarioType.Cruise, eventTitle: "Cruise Ship Raid"),
            new CaseBlueprint(ScenarioType.Cruise, ViolationCode.InvalidCabin, "Cruise Ship Raid"),
            new CaseBlueprint(ScenarioType.Cruise, ViolationCode.CrewBadgeMismatch, "Cruise Ship Raid"),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.AlertGate, "Airport Alert Wave"),
            new CaseBlueprint(ScenarioType.Airport, eventTitle: "Airport Alert Wave"),
            new CaseBlueprint(ScenarioType.Train, eventTitle: "Border Train Ticket Inspector"),
            new CaseBlueprint(ScenarioType.Cruise, eventTitle: "Cruise Ship Raid"),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.BagMismatch),
            new CaseBlueprint(ScenarioType.Airport, ViolationCode.WatchlistHit, "Airport Alert Wave"),
            new CaseBlueprint(ScenarioType.Train, ViolationCode.RouteMismatch, "Border Train Ticket Inspector"),
            new CaseBlueprint(ScenarioType.Cruise, ViolationCode.ManifestMismatch, "Cruise Ship Raid"),
            new CaseBlueprint(ScenarioType.Quarantine, ViolationCode.InvalidHealthStamp, "Quarantine Drill"),
            new CaseBlueprint(ScenarioType.Quarantine, ViolationCode.ContaminatedScan, "Zombie Paperwork Drill")
        };

        public static Shift CreateShift(int seed, int durationSeconds = GateCheckConstants.DefaultShiftSeconds)
        {
            var rng = new SeededRng(seed);
            var shift = new Shift
            {
                Seed = seed,
                DurationSeconds = durationSeconds,
                StartedAtLabel = "Terminal K, 06:40",
                Rules = CreateRules(),
                Queue = new List<PassengerCase>()
            };

            for (int i = 0; i < Blueprints.Length; i++)
            {
                shift.Queue.Add(BuildCase(seed, i, Blueprints[i], rng));
            }

            return shift;
        }

        public static List<ShiftRule> CreateRules()
        {
            return new List<ShiftRule>
            {
                new ShiftRule
                {
                    Id = "date",
                    Label = "Documents must be current",
                    Detail = "Passport expiry must be after " + CurrentDate + ".",
                    StartsAtCase = 0
                },
                new ShiftRule
                {
                    Id = "visa",
                    Label = "Orba visitors need visas",
                    Detail = "Passengers from Orba must carry a visa matching their passport name.",
                    StartsAtCase = 0
                },
                new ShiftRule
                {
                    Id = "airport",
                    Label = "Airport papers must align",
                    Detail = "Passport, boarding pass, gate, destination, and luggage tag must agree.",
                    StartsAtCase = 0
                },
                new ShiftRule
                {
                    Id = "train",
                    Label = "Train border stop",
                    Detail = "Train riders need the right route stamp and a seat in the declared zone.",
                    StartsAtCase = 6
                },
                new ShiftRule
                {
                    Id = "cruise",
                    Label = "Cruise ship raid",
                    Detail = "Cruise passengers must match the manifest; crew need clean cabin and badge data.",
                    StartsAtCase = 10
                },
                new ShiftRule
                {
                    Id = "alert",
                    Label = "Airport alert wave",
                    Detail = "After the alert, North Mare flights must use Gate C12.",
                    StartsAtCase = 14
                },
                new ShiftRule
                {
                    Id = "quarantine",
                    Label = "Quarantine drill",
                    Detail = "Health stamps and contaminated scans override spooky vibes.",
                    StartsAtCase = 22
                }
            };
        }

        public static string GetSeatZone(string seat)
        {
            if (string.IsNullOrWhiteSpace(seat))
            {
                return "invalid";
            }

            int row = 0;
            int position = 0;
            while (position < seat.Length && char.IsDigit(seat[position]))
            {
                row = row * 10 + (seat[position] - '0');
                position++;
            }

            if (row <= 0)
            {
                return "invalid";
            }

            if (row <= 10)
            {
                return "front";
            }

            if (row <= 22)
            {
                return "middle";
            }

            return "rear";
        }

        public static string GetExpectedSeatZoneFromStamp(string trainStamp)
        {
            if (string.IsNullOrWhiteSpace(trainStamp))
            {
                return "unknown";
            }

            string lower = trainStamp.ToLowerInvariant();
            if (lower.Contains("front"))
            {
                return "front";
            }

            if (lower.Contains("middle"))
            {
                return "middle";
            }

            if (lower.Contains("rear"))
            {
                return "rear";
            }

            return "unknown";
        }

        private static PassengerCase BuildCase(int seed, int index, CaseBlueprint blueprint, SeededRng rng)
        {
            TrainRouteProfile trainRoute = TrainRoutes[index % TrainRoutes.Length];
            string name = rng.Pick(FirstNames) + " " + rng.Pick(LastNames);
            string destination = rng.Pick(Destinations);
            string nationality = index == 4 ? "Orba" : rng.Pick(Nationalities);
            if (blueprint.EventTitle == "Airport Alert Wave")
            {
                nationality = "North Mare";
            }

            string gate = nationality == "North Mare" && index >= 14 ? "C12" : "B" + rng.Int(12, 49);
            string airline = rng.Pick(Airlines).Replace(" ", string.Empty);
            string flight = airline.Substring(0, 3).ToUpperInvariant() + "-" + rng.Int(120, 899);
            string seat = blueprint.Scenario == ScenarioType.Train
                ? CreateSeatInZone(rng, trainRoute.SeatZone)
                : rng.Int(3, 32) + rng.Pick(new[] { "A", "C", "D", "F" });

            var profile = new PassengerProfile
            {
                Name = name,
                Nationality = nationality,
                Age = rng.Int(19, 72),
                FaceCode = rng.Pick(new[] { "round", "sharp", "soft" }) + "-" + rng.Pick(new[] { "hat", "glasses", "badge" }),
                Phrase = rng.Pick(Phrases)
            };

            var docs = new Documents
            {
                PassportName = name,
                PassportNumber = nationality.Substring(0, 2).ToUpperInvariant() + "-" + (seed % 1000).ToString("000") + "-" + (index + 41),
                PassportIcon = rng.Pick(PassportIcons),
                Expiry = SafeExpiry,
                VisaName = nationality == "Orba" ? name : null,
                VisaCountry = nationality == "Orba" ? "Transit Union" : null,
                BoardingName = name,
                BoardingFlight = flight,
                BoardingDestination = destination,
                BoardingGate = gate,
                Seat = seat,
                Route = blueprint.Scenario == ScenarioType.Train ? trainRoute.Route : null,
                TrainStamp = blueprint.Scenario == ScenarioType.Train ? FormatTrainStamp(trainRoute) : null,
                ManifestName = blueprint.Scenario == ScenarioType.Cruise ? name : null,
                Cabin = blueprint.Scenario == ScenarioType.Cruise ? rng.Pick(CruiseCabins) : null,
                CrewBadge = blueprint.Scenario == ScenarioType.Cruise ? "CREW-" + rng.Int(200, 899) : null,
                HealthStamp = blueprint.Scenario == ScenarioType.Quarantine ? rng.Pick(HealthStamps) : null
            };

            var luggage = new Luggage
            {
                Color = rng.Pick(BagColors),
                TagDestination = destination,
                DeclaredItem = blueprint.Scenario == ScenarioType.Quarantine ? "sealed snack brain substitute" : rng.Pick(DeclaredItems),
                ScannedItem = blueprint.Scenario == ScenarioType.Quarantine ? "sealed snack bundle" : "clean bundle"
            };

            List<Violation> violations = ApplyIssue(blueprint.Issue, docs, profile, luggage, destination);

            return new PassengerCase
            {
                Id = seed + "-" + index,
                Index = index,
                Scenario = blueprint.Scenario,
                EventTitle = blueprint.EventTitle,
                Passenger = profile,
                Documents = docs,
                Luggage = luggage,
                Violations = violations,
                ExpectedDecision = DecisionService.DecideExpectedAction(violations),
                NBackCue = new NBackCue
                {
                    Destination = destination,
                    BagColor = luggage.Color,
                    Phrase = profile.Phrase,
                    SeatZone = GetSeatZone(docs.Seat),
                    PassportIcon = docs.PassportIcon
                },
                Flavor = GetFlavor(blueprint.Scenario, DecisionService.DecideExpectedAction(violations))
            };
        }

        private static List<Violation> ApplyIssue(ViolationCode? issue, Documents docs, PassengerProfile profile, Luggage luggage, string destination)
        {
            var violations = new List<Violation>();

            if (!issue.HasValue)
            {
                return violations;
            }

            switch (issue.Value)
            {
                case ViolationCode.ExpiredPassport:
                    docs.Expiry = ExpiredDate;
                    violations.Add(Deny(issue.Value, CheckKey.Expiry, "Expired passport", "Passport expired on " + ExpiredDate + "."));
                    break;
                case ViolationCode.NameMismatch:
                    docs.BoardingName = profile.Name.Split(' ')[0] + " Vale";
                    violations.Add(Deny(issue.Value, CheckKey.Name, "Name mismatch", "Boarding pass name does not match the passport."));
                    break;
                case ViolationCode.MissingVisa:
                    profile.Nationality = "Orba";
                    docs.VisaName = null;
                    docs.VisaCountry = null;
                    violations.Add(Deny(issue.Value, CheckKey.Visa, "Missing visa", "Orba travelers need a matching visa."));
                    break;
                case ViolationCode.WrongGate:
                    docs.BoardingGate = "Z99";
                    violations.Add(Deny(issue.Value, CheckKey.Gate, "Wrong gate", "Boarding pass uses a closed gate."));
                    break;
                case ViolationCode.WatchlistHit:
                    profile.Alias = "The Polite Canary";
                    violations.Add(Detain(issue.Value, CheckKey.Watchlist, "Watchlist hit", "Name and face code match the morning watchlist.", ToolType.Watchlist));
                    break;
                case ViolationCode.BagMismatch:
                    luggage.TagDestination = "Nowhere Annex";
                    violations.Add(Deny(issue.Value, CheckKey.Luggage, "Luggage tag mismatch", "Bag destination does not match the boarding pass."));
                    break;
                case ViolationCode.Smuggler:
                    luggage.ScannedItem = HiddenItems[profile.Age % HiddenItems.Length];
                    violations.Add(Detain(issue.Value, CheckKey.Luggage, "Concealed goods", "Scanner found undeclared contraband in the bag lining.", ToolType.Scanner));
                    break;
                case ViolationCode.RouteMismatch:
                    docs.TrainStamp = CreateWrongTrainStamp(docs.TrainStamp, profile.Age);
                    violations.Add(Deny(issue.Value, CheckKey.Route, "Route stamp mismatch", "Train stamp does not authorize " + docs.Route + "."));
                    break;
                case ViolationCode.SeatMismatch:
                    docs.Seat = CreateSeatOutsideZone(GetExpectedSeatZoneFromStamp(docs.TrainStamp));
                    violations.Add(Deny(issue.Value, CheckKey.Seat, "Seat zone mismatch", "Seat is outside the " + GetExpectedSeatZoneFromStamp(docs.TrainStamp) + " train zone."));
                    break;
                case ViolationCode.ManifestMismatch:
                    docs.ManifestName = profile.Name.Split(' ')[0] + " Dock";
                    violations.Add(Deny(issue.Value, CheckKey.Manifest, "Manifest mismatch", "Cruise manifest does not match passport identity."));
                    break;
                case ViolationCode.InvalidCabin:
                    docs.Cabin = RestrictedCabins[profile.Age % RestrictedCabins.Length];
                    violations.Add(Detain(issue.Value, CheckKey.Cabin, "Restricted cabin", "Cabin key belongs to a sealed evidence deck.", ToolType.Search));
                    break;
                case ViolationCode.CrewBadgeMismatch:
                    docs.CrewBadge = InvalidCrewBadges[profile.Age % InvalidCrewBadges.Length];
                    violations.Add(Detain(issue.Value, CheckKey.Crew, "Badge mismatch", "Crew badge checksum fails the raid scanner.", ToolType.Scanner));
                    break;
                case ViolationCode.AlertGate:
                    profile.Nationality = "North Mare";
                    docs.BoardingGate = "B14";
                    luggage.TagDestination = destination;
                    violations.Add(Deny(issue.Value, CheckKey.Gate, "Alert gate violation", "North Mare flights must use Gate C12 after the alert."));
                    break;
                case ViolationCode.InvalidHealthStamp:
                    docs.HealthStamp = ExpiredHealthStamps[profile.Age % ExpiredHealthStamps.Length];
                    violations.Add(Detain(issue.Value, CheckKey.Health, "Invalid health stamp", "Quarantine stamp expired before the traveler finished saying \"probably fine\".", ToolType.Interview));
                    break;
                case ViolationCode.ContaminatedScan:
                    luggage.ScannedItem = ContaminatedItems[profile.Age % ContaminatedItems.Length];
                    violations.Add(Detain(issue.Value, CheckKey.Health, "Contaminated luggage", "Scanner found a suspiciously undead snack container.", ToolType.Scanner));
                    break;
            }

            return violations;
        }

        private static Violation Deny(ViolationCode code, CheckKey check, string label, string detail)
        {
            return new Violation
            {
                Code = code,
                Severity = ViolationSeverity.Deny,
                Check = check,
                Label = label,
                Detail = detail
            };
        }

        private static Violation Detain(ViolationCode code, CheckKey check, string label, string detail, ToolType revealTool)
        {
            return new Violation
            {
                Code = code,
                Severity = ViolationSeverity.Detain,
                Check = check,
                Label = label,
                Detail = detail,
                RevealTool = revealTool
            };
        }

        private static string GetFlavor(ScenarioType scenario, Decision decision)
        {
            if (scenario == ScenarioType.Train)
            {
                return decision == Decision.Approve
                    ? "They keep checking the station clock like it owes them money."
                    : "Their ticket has been folded into a suspiciously perfect triangle.";
            }

            if (scenario == ScenarioType.Cruise)
            {
                return decision == Decision.Approve
                    ? "They smell faintly of sunscreen and panic."
                    : "Their cabin key jingles with the confidence of a tiny lie.";
            }

            if (scenario == ScenarioType.Quarantine)
            {
                return decision == Decision.Approve
                    ? "They blink normally, which is either comforting or excellent acting."
                    : "They insist the groaning is just regional singing.";
            }

            return decision == Decision.Approve
                ? "They give the kiosk camera a heroic little nod."
                : "They have the calm smile of someone who rehearsed too much.";
        }

        private static string FormatTrainStamp(TrainRouteProfile route)
        {
            return route.Stamp + " / " + route.SeatZone + " zone";
        }

        private static string CreateWrongTrainStamp(string currentStamp, int salt)
        {
            for (int i = 0; i < WrongTrainStamps.Length; i++)
            {
                string stamp = WrongTrainStamps[(salt + i) % WrongTrainStamps.Length];
                if (string.IsNullOrWhiteSpace(currentStamp) || !currentStamp.Contains(stamp))
                {
                    return stamp + " / " + GetExpectedSeatZoneFromStamp(currentStamp) + " zone";
                }
            }

            return "Wrong Valley / middle zone";
        }

        private static string CreateSeatInZone(SeededRng rng, string zone)
        {
            switch (zone)
            {
                case "front":
                    return rng.Int(1, 10) + rng.Pick(new[] { "A", "C", "D", "F" });
                case "rear":
                    return rng.Int(23, 34) + rng.Pick(new[] { "A", "C", "D", "F" });
                default:
                    return rng.Int(11, 22) + rng.Pick(new[] { "A", "C", "D", "F" });
            }
        }

        private static string CreateSeatOutsideZone(string expectedZone)
        {
            switch (expectedZone)
            {
                case "front":
                    return "24F";
                case "rear":
                    return "08A";
                default:
                    return "31C";
            }
        }

        private readonly struct CaseBlueprint
        {
            public readonly ScenarioType Scenario;
            public readonly ViolationCode? Issue;
            public readonly string EventTitle;

            public CaseBlueprint(ScenarioType scenario, ViolationCode? issue = null, string eventTitle = null)
            {
                Scenario = scenario;
                Issue = issue;
                EventTitle = eventTitle;
            }
        }

        private readonly struct TrainRouteProfile
        {
            public readonly string Route;
            public readonly string Stamp;
            public readonly string SeatZone;

            public TrainRouteProfile(string route, string stamp, string seatZone)
            {
                Route = route;
                Stamp = stamp;
                SeatZone = seatZone;
            }
        }
    }
}
