# GateCheck Unity Specification

READ THIS FIRST in every fresh context before making code changes.

This document is the canonical product and engineering specification for the Unity version of the game. If another file, chat summary, or implementation detail conflicts with this document, treat this document as the source of truth and update it intentionally if the design changes.

Last updated: 2026-05-25

## 1. Product Summary

GateCheck is a sharp, fast mobile inspection game inspired by the document-checking tension of classic inspection games such as Papers, Please, but with an original fictional airport setting, original characters, original UI, and a lighter stylized caper tone.

The first playable version focuses on one core skill: quickly checking travel documents, spotting mismatches, deciding whether to approve, deny, or detain, and balancing speed against accuracy and optional inspection tools.

Target format:

- Unity C# mobile app.
- Portrait orientation.
- 3-minute shifts.
- One-hand friendly controls.
- Airport checkpoint as the main setting.
- Side operations appear as event waves: border train inspection, cruise ship raid, airport alert wave, and rare quarantine/zombie drill cases.

The first version should prioritize the core game loop over meta progression, story campaigns, monetization, or complex content tooling.

## 2. Design Pillars

1. Fast document deduction.
   - The player compares a small set of readable fields under time pressure.
   - Every case must be solvable from visible documents or tool-revealed evidence.

2. Strategy, not random tapping.
   - Inspection tools reveal hidden problems but cost time and score.
   - Detain cases are more valuable but riskier.
   - The best play is fast pattern recognition plus selective tool use.

3. Memory mindgame.
   - Add a dual-n-back-like layer where the player tracks details from prior travelers.
   - This should feel like desk memory, not a separate minigame.

4. Funny, tense, store-friendly fiction.
   - Smugglers, terrorists, and zombies are fictional and stylized.
   - Avoid real-world groups, real countries, real ideologies, gore, or realistic security trauma.
   - Humor comes from bureaucratic absurdity, strange traveler excuses, and playful document details.

5. Sharp mobile presentation.
   - Crisp paper cards, strong icons, punchy stamps, readable typography.
   - Animations should reinforce game state and speed, not slow the player down.

## 3. IP And Inspiration Boundaries

The game may learn from Papers, Please at the level of genre mechanics:

- Documents with mismatched fields.
- Time pressure.
- Escalating rules.
- Optional inspection tools.
- Approval, rejection, and detainment decisions.
- Consequences for mistakes.

The game must not copy protected expression:

- Do not use Arstotzka, Kolechia, Grestin, the red eagle, Ministry wording, copied story beats, copied visual layout, copied documents, copied stamps, copied dialogue, copied names, or copied art.
- Do not recreate the exact desk composition, exact rulebook presentation, exact daily economy, or exact narrative structure.
- Use the original setting, terminology, characters, document designs, and art direction described here.

Working title: GateCheck.

Setting: Terminal K, a massive fictional international airport connected to rail platforms, harbor shuttles, and emergency quarantine corridors.

## 4. Core Player Loop

Each shift follows this sequence:

1. Briefing screen.
   - Shows shift duration, active starting rules, and upcoming risk themes.

2. Traveler enters.
   - Traveler card slides in with name, nationality, face descriptor, and one flavor line.

3. Documents arrive.
   - Passport is always present.
   - Boarding pass or ticket is usually present.
   - Optional documents appear depending on rules and scenario.

4. Player inspects.
   - Tap checks such as name, expiry, visa, gate, destination, luggage, watchlist, route, seat, manifest, cabin, or crew badge.
   - Use tools only when worth the time/score cost.

5. Player answers memory prompt.
   - Optional prompt asks whether a field matches the traveler from N cases back.
   - Prompt should be available while inspecting and scored when the case ends.

6. Player decides.
   - Approve: all required visible and hidden checks are valid.
   - Deny: invalid paperwork or rule mismatch, but no arrest-level threat.
   - Detain: watchlist hit, contraband, restricted cabin, fake crew badge, quarantine violation, zombie contamination, or other high-risk issue.

7. Feedback resolves.
   - Correct decisions give points, speed bonus, streak, and memory score.
   - Wrong decisions show a citation with the primary missed issue.

8. Next traveler.
   - Case state resets.
   - Timer continues until shift duration ends or queue is complete.

## 5. First Playable Shift Content

Default shift:

- Duration: 180 seconds.
- Queue length: 24 cases.
- Seeded deterministic generation.
- First seed default: 42107.
- Date inside game world: 2031-05-25.
- Start label: Terminal K, 06:40.

Scenarios:

- airport: normal checkpoint.
- train: border train ticket inspection side operation.
- cruise: cruise ship raid side operation.
- quarantine: rare zombie/quarantine drill, introduced after core loop works.

Case distribution for first playable:

- Mostly airport cases.
- Train cases start around case 7.
- Cruise cases start around case 11.
- Alert wave starts around case 15.
- Quarantine/zombie cases appear rarely after the player understands normal inspection.

The existing React Native prototype in `C:/Codex/PassportPlease` has tested logic that can be ported conceptually:

- `src/game/shift.ts`
- `src/game/validate.ts`
- `src/game/scoring.ts`
- `src/game/nback.ts`
- `src/game/types.ts`

Do not directly depend on that project at runtime. Port the concepts into Unity C#.

## 6. Rules And Violations

Base rules:

- Passport expiry must be after the current game date.
- Passport name must match boarding pass or ticket name.
- Boarding destination must match luggage tag destination.
- Boarding gate must be valid for the current rule set.
- Orba travelers require a visa matching passport name.

Airport alert rule:

- After the alert wave, North Mare flights must use Gate C12.

Train rules:

- Train travelers need a valid route stamp.
- Seat must be in the expected zone.
- Route, ticket, and stamp must agree.

Cruise rules:

- Passenger must match ship manifest.
- Cabin must not be restricted.
- Crew badge must pass scanner validation when crew data is present.

Quarantine/zombie rules:

- Quarantine travelers need a valid health stamp.
- A suspicious appearance alone is not proof.
- Bite permit mismatch, contaminated luggage scan, or expired quarantine clearance is a detain-level issue.
- Use comedic labels and mild visuals. No gore.

Violation severity:

- deny: paperwork is invalid but not dangerous.
- detain: threat, contraband, watchlist, restricted area breach, fake authority, or quarantine danger.

If a case has both deny and detain violations, the expected decision is detain.

## 7. Core Data Model

Use plain serializable C# models for core logic. Keep these independent from Unity UI classes so they can be unit tested.

Enums:

- `ScenarioType`: `Airport`, `Train`, `Cruise`, `Quarantine`
- `Decision`: `Approve`, `Deny`, `Detain`
- `ToolType`: `Search`, `Scanner`, `Interview`, `Watchlist`
- `CheckKey`: `Name`, `Expiry`, `Visa`, `Gate`, `Destination`, `Watchlist`, `Luggage`, `Route`, `Seat`, `Manifest`, `Cabin`, `Crew`, `Health`
- `ViolationSeverity`: `Deny`, `Detain`

Models:

- `Violation`
  - code
  - severity
  - check
  - label
  - detail
  - optional revealTool

- `PassengerProfile`
  - name
  - optional alias
  - nationality
  - age
  - faceCode
  - phrase

- `Documents`
  - passportName
  - passportNumber
  - passportIcon
  - expiry
  - optional visaName
  - optional visaCountry
  - boardingName
  - boardingFlight
  - boardingDestination
  - boardingGate
  - seat
  - optional route
  - optional trainStamp
  - optional manifestName
  - optional cabin
  - optional crewBadge
  - optional healthStamp

- `Luggage`
  - color
  - tagDestination
  - declaredItem
  - scannedItem

- `NBackCue`
  - destination
  - bagColor
  - phrase
  - seatZone
  - passportIcon

- `PassengerCase`
  - id
  - index
  - scenario
  - optional eventTitle
  - passenger
  - documents
  - luggage
  - violations
  - expectedDecision
  - nBackCue
  - flavor

- `ShiftRule`
  - id
  - label
  - detail
  - startsAtCase

- `Shift`
  - seed
  - startedAtLabel
  - durationSeconds
  - rules
  - queue

- `ValidationResult`
  - correct
  - expectedDecision
  - receivedDecision
  - primaryReason
  - citations
  - missedDetain

- `ScoreBreakdown`
  - totalDelta
  - base
  - speed
  - streak
  - nBack
  - toolPenalty
  - citationPenalty
  - riskBonus
  - nextStreak

- `RunResult`
  - id
  - seed
  - score
  - processed
  - correct
  - citations
  - bestStreak
  - nBackCorrect
  - nBackTotal
  - completedAt
  - correctDetains
  - solvedQuarantineCase
  - correctTrainCases
  - correctCruiseCases
  - correctAlertCases
  - correctQuarantineCases

- `GameProgress`
  - bestScore
  - totalRuns
  - totalProcessed
  - unlockedBadges
  - optional lastRun

## 8. Core Services

Implement core logic as testable C# services with no scene dependencies.

Required services:

- `SeededRng`
  - Deterministic pseudo-random generator.
  - Same seed must produce the same queue.

- `ShiftGenerator`
  - `CreateShift(int seed, int durationSeconds = 180): Shift`
  - Builds rules, queue, cases, violations, and expected decisions.

- `RuleService`
  - `GetActiveRules(IReadOnlyList<ShiftRule> rules, int caseIndex)`

- `DecisionService`
  - `DecideExpectedAction(IReadOnlyList<Violation> violations): Decision`

- `ValidationService`
  - `ValidateDecision(PassengerCase case, Decision decision, IReadOnlyList<ToolType> usedTools): ValidationResult`
  - `GetCheckFeedback(PassengerCase case, CheckKey check, IReadOnlyList<ToolType> usedTools)`

- `ScoringService`
  - `ScoreDecision(ScoreInput input): ScoreBreakdown`

- `NBackService`
  - `CreatePrompt(history, currentCue, level)`
  - `ScoreAnswer(prompt, answeredMatch)`
  - `NextLevel(level, recentCorrect, recentTotal)`

- `ProgressStore`
  - Save/load progress in `Application.persistentDataPath`.
  - Use JSON for early versions.
  - Handle corrupt save files by returning empty progress and logging the error.

- `GameFileLogger`
  - Writes structured debug logs to disk. See section 15.

## 9. Scoring Defaults

Base score:

- approve: 80
- deny: 105
- detain: 140

Bonuses and penalties:

- Speed bonus: correct decisions get up to 80 points.
- Suggested formula: `Clamp(Round((22 - caseSeconds) * 4), 0, 80)`.
- Streak bonus: `Min(70, streakBefore * 9)`.
- Detain risk bonus: 55 when correctly detaining.
- Tool penalty: -8 per used tool.
- Normal citation: -75.
- Missed detain citation: -110.
- N-back correct: `level * 25`.
- N-back wrong: -35.

Score should never display below 0 after applying a decision.

## 10. N-Back Memory Layer

Prompt fields:

- destination
- bag color
- spoken phrase
- seat zone
- passport icon

Behavior:

- Start at level 1.
- No prompt appears until enough history exists.
- Prompt asks: "Match the [field] from [level] traveler(s) back?"
- Player chooses Match or New.
- Answer is scored only when the case decision is submitted.
- Track recent 5 answers.
- If recent accuracy is at least 80 percent and there are at least 4 answers, increase level up to 3.
- If recent accuracy is 45 percent or lower and there are at least 4 answers, decrease level down to 1.

The memory prompt must be optional enough that players can focus on documents, but valuable enough that skilled players care.

## 11. UI And Controls

Use portrait layout with a fixed bottom action dock.

Main shift screen zones:

- Top status bar:
  - time remaining
  - case number
  - score
  - streak

- Traveler header:
  - stylized avatar
  - name
  - nationality
  - face descriptor
  - flavor line

- Event/rule strip:
  - most recent active rules
  - event banner when train, cruise, alert, or quarantine is active

- Memory panel:
  - current n-back prompt
  - Match/New toggle

- Document area:
  - stacked paper cards
  - each card has title, icon, and rows
  - row values must be readable on small screens

- Check chips:
  - horizontal list of check categories
  - tapping gives feedback on match/mismatch/hidden proof

- Tool buttons:
  - Scanner
  - Talk
  - Watchlist
  - Search

- Decision buttons:
  - Approve
  - Deny
  - Detain

Touch requirements:

- Buttons should be at least 48 px high in Unity reference units.
- Decision buttons must remain reachable at the bottom.
- No critical text should be hidden behind phone safe areas.
- No text may overflow its button/card.

## 12. Visual Direction

Style:

- Sharp, clean, high contrast.
- Dark airport console background.
- Warm cream paper documents.
- Mint for approve/success.
- Amber for deny/warning.
- Red for detain/danger.
- Blue for tools.
- Violet for memory.

Avoid:

- One-note purple/blue gradient UI.
- Blurry stock-image backgrounds.
- Decorative orbs or bokeh.
- Excessive rounded cards.
- UI cards inside UI cards.
- Long tutorial text on the main gameplay screen.

Art assets for early version may be simple:

- Flat vector-like avatars built from shapes or sprites.
- Icon-based passport symbols.
- Paper card sprites or UI images.
- Stamp overlays for approve, deny, detain.

## 13. Animation And Juice

Animations should be fast and readable:

- Traveler slides in from upper area.
- Documents fan or snap into desk.
- Selected check pulses subtly.
- Scanner shows a quick sweep line.
- Search flips luggage/card layer.
- Watchlist opens a compact overlay.
- Correct decision gives crisp stamp and score pop.
- Citation shakes the document stack and flashes the missed row.
- Detain triggers red pulse, short siren flash, and traveler exit.
- Zombie/quarantine case gets greenish warning lights and a scanner glitch, but remains readable.

Animation rule:

- Never block rapid play for more than a short beat.
- Player should be able to process cases quickly.

## 14. Audio And Haptics

Early audio can be minimal:

- Button click.
- Stamp thump.
- Scanner beep.
- Citation buzz.
- Detain alert.
- Shift-end chime.

Haptics:

- Light haptic for approve.
- Medium haptic for deny/detain.
- Warning haptic for missed detain or citation.

All audio/haptics must be optional and easy to disable later.

## 15. Logging Requirement

Add file logging from the start for easy debugging.

Required behavior:

- Create a `Logs` folder under `Application.persistentDataPath`.
- Write one log file per app run, for example `gatecheck_YYYYMMDD_HHMMSS.log`.
- Include Unity console messages and game-specific structured events.
- Also keep a latest log alias or easy-to-find latest file if practical.
- Log files should be plain text or JSONL. Prefer JSONL for game events.
- Rotate or cap old logs so the app does not grow storage forever. For v1, keep the newest 10 logs.

Required logged events:

- App start, Unity version, platform, app version.
- Shift start: seed, duration, queue length.
- Case start: case id, index, scenario, event title, expected decision only in debug builds.
- Tool use: case id, tool, time cost.
- Check feedback: case id, check key, status.
- N-back prompt and result.
- Decision submitted: case id, decision, expected decision in debug builds, case seconds, used tools.
- Score breakdown.
- Citation or missed detain.
- Shift end and run result.
- Save/load success and failure.
- Exceptions and unhandled errors.

Logging constraints:

- Logging must not noticeably slow gameplay.
- Do not spam every frame.
- Log only fictional game data. If real user identifiers are added later, do not log them.
- In release builds, hide expected decisions unless an explicit debug flag is enabled.

## 16. Unit Test Requirement

Add unit tests for every major feature.

Minimum EditMode unit tests:

- Seeded shift generation is deterministic.
- Generated queue has expected length.
- Expected decision equals violation severity priority.
- Expired passport requires deny.
- Detain overrides deny when both violations exist.
- Hidden violations are revealed only after the correct tool.
- Tool use affects scoring.
- Fast correct decisions score more than slow correct decisions.
- Missed detain penalizes harder than normal citation.
- N-back waits for enough history.
- N-back scores match and mismatch answers correctly.
- N-back difficulty adapts up and down.
- Progress loading handles missing or corrupt files.
- File logger creates a log file and writes an event.

Minimum PlayMode tests after UI exists:

- Shift scene loads.
- First case is displayed.
- Tool button changes used-tool state.
- Decision advances to next case.
- Timer ending routes to results.
- Result screen displays processed count and score.

Policy:

- A phase is not complete if a major feature was added without relevant tests.
- Prefer testing pure C# services in EditMode.
- Keep UI PlayMode tests focused and stable.

## 17. Save Data And Progression

For v1, keep progression lightweight:

- bestScore
- totalRuns
- totalProcessed
- unlockedBadges
- lastRun

Initial badges:

- Fast Stamp Club: score >= 1000.
- Memory Lane: all answered n-back prompts correct.
- Clean Desk: no citations and at least 8 processed cases.
- Red Button Responsible: correctly detain at least 3 risky cases in one shift.
- Quarantine Clerk: correctly solve a zombie/quarantine case.
- Rail Stamp Ace: correctly solve at least 4 train side-operation cases in one shift.
- Deck Manifest Pro: correctly solve at least 4 cruise side-operation cases in one shift.
- Alert Desk Captain: correctly solve at least 3 airport alert cases in one shift.
- Green Stamp Specialist: correctly solve both quarantine drill cases in one shift.

Save file:

- Store under `Application.persistentDataPath`.
- JSON format is acceptable.
- Corrupt save should not crash the app.

## 18. Content Voice

Names and countries are fictional:

- Nations: North Mare, Lydora, Bastion, Selki, Orba, Kestrel.
- Destinations: Cloud Pier, Metro Gate, Harbor Nine, Sun Loop, Old Terminal.
- Airlines/operators: Skyglass, AeroMoth, Blue Tern, Nimbus Rail, Pearl Deck.

Traveler flavor should be short and funny:

- "My suitcase is mostly socks."
- "The coffee here tastes official."
- "No one told me about the tiny stamps."
- "My aunt invented layovers."
- "I am allergic to paperwork."

Contraband should be fictional and slightly absurd:

- signal beads
- false-bottom watch
- silent drill
- cargo dye
- coded walnuts
- unauthorized fog machine

Avoid realistic explosives, real terror organizations, real illegal substances, gore, or hateful stereotypes.

## 19. Technical Architecture

Suggested folder structure:

- `Assets/GateCheck/Scripts/Core`
- `Assets/GateCheck/Scripts/Services`
- `Assets/GateCheck/Scripts/UI`
- `Assets/GateCheck/Scripts/Logging`
- `Assets/GateCheck/Scripts/Save`
- `Assets/GateCheck/Scenes`
- `Assets/GateCheck/Prefabs`
- `Assets/GateCheck/Art`
- `Assets/GateCheck/Audio`
- `Assets/GateCheck/Tests/EditMode`
- `Assets/GateCheck/Tests/PlayMode`

Use assembly definitions:

- `GateCheck.Core`
- `GateCheck.Runtime`
- `GateCheck.Tests.EditMode`
- `GateCheck.Tests.PlayMode`

Architecture rules:

- Core models and services must not depend on MonoBehaviour.
- UI controllers may depend on core services.
- Keep scene wiring simple for v1.
- Prefer ScriptableObjects only for content tables once the core loop is stable.
- Avoid premature complex dependency injection.

## 20. Definition Of Done For First Playable

The first playable is done when:

- A player can launch the app and start a 3-minute shift.
- 24 seeded cases can appear.
- Player can inspect documents, use tools, answer memory prompt, and choose approve/deny/detain.
- Score, timer, streak, citations, n-back, and results work.
- Train, cruise, alert, and quarantine/zombie cases exist at least in simple form.
- Logs are written to disk and useful for debugging.
- Major features have EditMode or PlayMode tests.
- Android portrait build succeeds.
- UI is readable on common phone aspect ratios.
