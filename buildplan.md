# GateCheck Unity Build Plan

READ `specification.md` FIRST before using this build plan.

This file is designed for phase-by-phase handoff to fresh contexts. Each phase should be small enough to fit comfortably below about 150k context tokens. If a phase starts growing too large, split it and write a handoff before continuing.

Last updated: 2026-05-25

## Fresh Context Protocol

Every fresh context should do this before making changes:

1. Read `specification.md`.
2. Read this `buildplan.md`.
3. Inspect the current project state with non-destructive commands.
4. Check which phase is marked active or completed.
5. Run the relevant existing tests before editing if practical.
6. Implement only the current phase unless the user explicitly expands scope.
7. Add or update tests for major features in the phase.
8. Verify with tests/builds.
9. Update the phase status and append a handoff note at the end of this file.

Status labels:

- `Not Started`
- `In Progress`
- `Complete`
- `Blocked`

Current overall status: `Complete`

## Phase 0: Unity Project Foundation

Status: `Complete`

Goal:

- Create a clean Unity C# mobile project foundation in `C:/Codex/PassportPleaseUnity`.

Implementation tasks:

- Create or initialize the Unity project if it does not exist.
- Set portrait mobile orientation.
- Create baseline folder structure under `Assets/GateCheck`.
- Add assembly definitions for core, runtime, and tests.
- Add initial scenes:
  - `Boot`
  - `Briefing`
  - `Shift`
  - `Results`
- Add TextMeshPro setup.
- Add a minimal boot flow that opens a placeholder menu or briefing scene.
- Add a placeholder file logger that can write a startup log to `Application.persistentDataPath/Logs`.

Tests:

- Add first EditMode test assembly.
- Add a logger smoke test if possible.
- Confirm the Unity Test Runner can discover tests.

Acceptance:

- Project opens in Unity.
- App enters a placeholder scene without errors.
- Log file is created on startup or by logger test.
- Test assemblies compile.

Handoff output:

- Unity version used.
- Any generated project files worth noting.
- How to open the project and run tests.
- Current warnings or setup issues.

## Phase 1: Pure Core Logic

Status: `Complete`

Goal:

- Implement the full testable gameplay logic without depending on UI scenes.

Implementation tasks:

- Add core enums and models from `specification.md`.
- Implement deterministic `SeededRng`.
- Implement `ShiftGenerator` with a 24-case default queue.
- Implement base airport violations:
  - expired passport
  - name mismatch
  - missing visa
  - wrong gate
  - luggage mismatch
  - watchlist hit
  - smuggler/contraband
- Implement train violations:
  - route mismatch
  - seat mismatch
- Implement cruise violations:
  - manifest mismatch
  - invalid cabin
  - crew badge mismatch
- Implement alert rule violation:
  - North Mare flights must use Gate C12 after alert.
- Implement simple quarantine/zombie violations:
  - invalid health stamp
  - contaminated scan
- Implement validation, check feedback, scoring, n-back, progress models, and JSON progress save/load.
- Implement structured file logging service.

Tests:

- Deterministic shift generation.
- Queue length and case ids.
- Expected decision priority.
- Each violation category validates correctly.
- Hidden reveal tools.
- Scoring math.
- N-back prompt, scoring, and adaptation.
- Progress missing/corrupt file handling.
- Logger file creation and event write.

Acceptance:

- Core logic tests pass.
- No MonoBehaviour dependency in core logic.
- A debug method or test can simulate an entire shift through decisions.

Handoff output:

- List core service entry points.
- Test command or Unity Test Runner steps.
- Any balance values changed from spec.

## Phase 2: Playable Core Loop With Placeholder UI

Status: `Complete`

Goal:

- Make a complete playable 3-minute shift using placeholder visuals.

Implementation tasks:

- Implement scene navigation:
  - Boot -> Briefing -> Shift -> Results.
- Implement `BriefingController`.
- Implement `ShiftController`.
- Display top bar:
  - timer
  - case count
  - score
  - streak
- Display traveler header.
- Display active event and recent rules.
- Display n-back panel with Match/New controls.
- Display document cards for passport, boarding pass/ticket, luggage, visa, train stamp, cruise manifest, and quarantine health card as needed.
- Display check chips and feedback readout.
- Display tool buttons:
  - Scanner
  - Talk
  - Watchlist
  - Search
- Display decision buttons:
  - Approve
  - Deny
  - Detain
- Wire decision submission to validation, scoring, logging, and case advance.
- Implement result screen with run summary and saved progress.

Tests:

- PlayMode test for shift scene loading.
- PlayMode test for first case display.
- PlayMode test for decision advancing case.
- PlayMode test for tool use changing feedback/reveal state.
- PlayMode test for timer ending shift or direct shift completion.
- Keep all Phase 1 tests passing.

Acceptance:

- A full shift can be played end to end in the editor.
- Wrong decisions show citation feedback.
- Correct decisions update score and streak.
- Results screen shows processed count and score.
- Logs contain shift/case/decision events.

Handoff output:

- Scene names and how to start the game.
- Known placeholder UI limitations.
- Screenshots if useful.

## Phase 3: Mobile UI, Animation, And Feel

Status: `Complete`

Goal:

- Turn the placeholder loop into a sharp mobile prototype.

Implementation tasks:

- Apply the visual direction from `specification.md`.
- Build portrait-safe layout for common phone aspect ratios.
- Add TextMeshPro styles.
- Add crisp paper card visuals.
- Add icons or simple sprite symbols for tools, passports, documents, and decisions.
- Add fast animations:
  - traveler enter/exit
  - document fan-in
  - scanner sweep
  - score pop
  - stamp feedback
  - citation shake
  - detain alert pulse
  - quarantine/zombie glitch effect
- Add haptic hooks where supported.
- Add simple sound effect hooks or placeholders.
- Add settings toggles internally or in a simple settings panel if time permits:
  - audio on/off
  - haptics on/off
  - logging debug mode if needed

Tests:

- Existing EditMode and PlayMode tests still pass.
- Add PlayMode smoke test for main UI hierarchy.
- Manual layout checks on at least two portrait resolutions.

Acceptance:

- UI is readable and touch-friendly.
- No button/card text overflow on target phone sizes.
- Animations do not block fast play.
- Main shift feels polished enough for repeated testing.

Handoff output:

- Target resolutions tested.
- Any assets created and their locations.
- Any performance concerns.

## Phase 4: Sidequest Content And Balance

Status: `Complete`

Goal:

- Make the sidequests feel like meaningful variations while preserving the main passport-checking loop.

Implementation tasks:

- Expand train cases with more route/stamp/seat combinations.
- Expand cruise cases with manifest/cabin/crew badge combinations.
- Expand airport alert cases with gate and watchlist pressure.
- Expand quarantine/zombie cases with health stamp, scanner, and contaminated luggage variants.
- Add more traveler flavor lines and fictional contraband.
- Tune queue order so players learn rules before mixed pressure appears.
- Tune scoring and tool penalties after playtesting.
- Add badges related to sidequest mastery.

Tests:

- Generator tests for sidequest case coverage.
- Validation tests for quarantine/zombie cases.
- Balance smoke test that generated shifts include solvable cases.
- Existing tests still pass.

Acceptance:

- Sidequest cases are understandable and do not feel like separate games.
- At least one case of each scenario appears in default shift.
- Zombie/quarantine cases are funny, readable, and non-gory.
- Score incentives still reward speed and accuracy.

Handoff output:

- New cases/rules added.
- Balance values changed.
- Known confusing cases from playtest.

## Phase 5: Build QA And Release Candidate

Status: `Complete`

Goal:

- Produce a stable Android-first test build and a clear next-step list.

Implementation tasks:

- Configure Android build settings.
- Verify portrait orientation.
- Verify persistent save and logs on device or emulator.
- Run EditMode and PlayMode tests.
- Run a full manual shift.
- Fix critical UI overflow, scene, save, and crash issues.
- Add build/version info to logs.
- Prepare a simple QA checklist.

Tests:

- All automated tests pass.
- Android build succeeds.
- Manual smoke test:
  - launch app
  - start shift
  - process at least 5 cases
  - use every tool once
  - answer n-back prompt
  - finish shift
  - reopen app and confirm progress persists
  - inspect latest log file

Acceptance:

- Android APK/AAB or development build is produced.
- First playable loop is stable.
- Logs and saves work.
- Known issues are documented.

Handoff output:

- Build location.
- Unity version and platform settings.
- Test results.
- Known issues.
- Recommended next phase after v1.

## Phase Completion Handoff Template

Append a note like this after completing or blocking a phase:

```text
## Handoff YYYY-MM-DD HH:MM - Phase X

Status:

Completed:

Files changed:

Tests run:

Verification:

Known issues:

Next recommended step:
```

## Phase Status Log

## Handoff 2026-05-25 16:35 +02:00 - Phase 0

Status:

Complete, with Unity editor verification pending because no Unity executable is installed or available on PATH in this environment.

Completed:

- Created Unity project skeleton: `Assets`, `Packages`, `ProjectSettings`, and GateCheck folder structure.
- Added package manifest with TextMeshPro, uGUI, 2D Sprite, and Unity Test Framework dependencies.
- Added Unity project/build settings for GateCheck, Android package id, portrait orientation, and four build scenes.
- Added `GateCheck.Core`, `GateCheck.Runtime`, EditMode test, and PlayMode test assembly definitions.
- Added placeholder scenes: `Boot`, `Briefing`, `Shift`, `Results`.
- Added Boot flow that initializes logging, sets portrait mode, targets 60 FPS, and opens Briefing.
- Added placeholder OnGUI scene controller for phase navigation until real UI exists.
- Added structured JSONL file logger with persistent logs, latest path file, Unity console capture, and log pruning.
- Added EditMode logger tests.

Files changed:

- `Packages/manifest.json`
- `ProjectSettings/ProjectVersion.txt`
- `ProjectSettings/ProjectSettings.asset`
- `ProjectSettings/EditorBuildSettings.asset`
- `Assets/GateCheck/Scenes/*`
- `Assets/GateCheck/Scripts/Core/*`
- `Assets/GateCheck/Scripts/Logging/*`
- `Assets/GateCheck/Scripts/UI/*`
- `Assets/GateCheck/Tests/EditMode/*`
- `Assets/GateCheck/Tests/PlayMode/*`
- `.gitignore`

Tests run:

- Parsed `Packages/manifest.json` with PowerShell JSON conversion.
- Verified scene GUID references match `EditorBuildSettings.asset`.
- Verified no protected Papers Please terms appear in `Assets`, `Packages`, or `ProjectSettings`.
- Compiled and ran `GameFileLogger.cs` in a temporary .NET console harness; result: `logger verify ok`.

Verification:

- Unity editor search found no Unity executable in PATH, `C:\Program Files`, `C:\Program Files (x86)`, `%LOCALAPPDATA%`, or `%PROGRAMDATA%`.
- Unity Test Runner could not be run in this environment.
- Unity scene serialization has not been editor-imported yet.

Known issues:

- `ProjectVersion.txt` is set to `6000.0.0f1` as a Unity 6 placeholder. Open the project with the installed Unity 6 editor and allow Unity to upgrade metadata if needed.
- The four scenes are hand-authored minimal YAML placeholders. First Unity-open pass should confirm they import cleanly.
- TextMeshPro is included in the package manifest, but TMP essentials have not been imported through the Unity editor yet.

Next recommended step:

- Start Phase 1: implement pure C# models and game logic, keeping them independent from MonoBehaviour and covered by EditMode tests.

## Handoff 2026-05-25 16:53 +02:00 - Phase 1

Status:

Complete, with Unity editor verification still pending because no Unity executable is installed or available on PATH in this environment.

Completed:

- Added Unity-free core models and enums under `GateCheck.Core`.
- Added deterministic `SeededRng`.
- Added `ShiftGenerator` with a 24-case default queue, active rules, airport/train/cruise/quarantine scenarios, and coverage for Phase 1 violation types.
- Added `DecisionService`, `RuleService`, `ValidationService`, `ScoringService`, `NBackService`, `ProgressStore`, and `ShiftSimulation`.
- Added JSON progress save/load using `DataContractJsonSerializer`, including corrupt/missing save fallback.
- Extended `RunResult` with `CorrectDetains` and `SolvedQuarantineCase` so the initial badge set can be awarded from saved run data.
- Updated the file logger to allow shared live reads while the app is running.
- Added Phase 1 EditMode tests for generation, validation, scoring, n-back, progress, simulation, and logging.
- Updated `specification.md` to include the two `RunResult` fields needed for detain/quarantine badges.

Files changed:

- `Assets/GateCheck/Scripts/Core/*`
- `Assets/GateCheck/Scripts/Logging/GameFileLogger.cs`
- `Assets/GateCheck/Tests/EditMode/*`
- `specification.md`
- `buildplan.md`

Core service entry points:

- `ShiftGenerator.CreateShift(int seed, int durationSeconds = 180)`
- `RuleService.GetActiveRules(...)`
- `DecisionService.DecideExpectedAction(...)`
- `ValidationService.ValidateDecision(...)`
- `ValidationService.GetCheckFeedback(...)`
- `ScoringService.ScoreDecision(...)`
- `NBackService.CreatePrompt(...)`
- `NBackService.ScoreAnswer(...)`
- `NBackService.NextLevel(...)`
- `ProgressStore.LoadProgress()`
- `ProgressStore.SaveRunResult(...)`
- `ShiftSimulation.SimulatePerfectRun(...)`

Tests run:

- Copied Unity-free core, logger, and EditMode tests into a temporary .NET NUnit project.
- Ran `dotnet test` against that temporary project.
- Result: 24 passed, 0 failed.
- Parsed `Packages/manifest.json`.
- Verified no `UnityEngine`, `MonoBehaviour`, or scene references appear in `Assets/GateCheck/Scripts/Core`.
- Verified no protected Papers Please setting terms appear in `Assets`, `Packages`, or `ProjectSettings`.

Verification:

- The default generated shift has 24 cases.
- Perfect simulation processes all 24 cases with 0 citations.
- Quarantine/zombie cases are present in the default queue.
- Progress save/load persists badges and survives corrupt save files.

Known issues:

- Unity Test Runner could not be run because Unity is still unavailable on this machine.
- The temporary .NET verification reports nullable-analysis warnings because the Unity-style serializable field models intentionally use null defaults; Unity compilation should not treat these as errors.
- `DataContractJsonSerializer` should be validated inside Unity on first editor import.

Next recommended step:

- Start Phase 2: build the placeholder playable loop scenes around these core services, wiring briefing, shift, decisions, tools, timer, scoring, logging, progress, and results.

## Handoff 2026-05-25 17:11 +02:00 - Phase 2

Status:

Complete, with Unity editor import and Unity Test Runner verification still pending because no Unity executable is installed or available on PATH in this environment.

Completed:

- Replaced the placeholder Briefing, Shift, and Results scene controllers with a playable OnGUI loop.
- Added `GateCheckSession` for scene-to-scene shift/run/progress handoff.
- Added `ShiftRunState`, a testable runtime state machine for timer, case progression, tools, checks, n-back answers, validation, scoring, citations, streaks, and run results.
- Implemented Briefing -> Shift -> Results navigation.
- Briefing displays seed, duration, queue length, rules, and risk themes.
- Shift displays timer, case count, score, streak, traveler header, event/rule strip, n-back panel, document cards, check chips, tool buttons, feedback, and approve/deny/detain decisions.
- Tool use now records used-tool state, applies a small time cost, refreshes hidden feedback, affects scoring through existing core scoring, and logs tool events.
- Decisions validate through `ValidationService`, score through `ScoringService`, update run counters, log decision/score/citation/n-back events, and advance the queue.
- Results displays run summary, saved progress, badges, and a return-to-briefing action.
- Progress is saved with `ProgressStore` at shift completion.
- Added focused PlayMode tests for Shift scene load, first case display, tool reveal state, decision advance, and routing to Results.
- Added EditMode tests for the Phase 2 shift state machine.

Files changed:

- `Assets/GateCheck/Scenes/Briefing.unity`
- `Assets/GateCheck/Scenes/Shift.unity`
- `Assets/GateCheck/Scenes/Results.unity`
- `Assets/GateCheck/Scripts/UI/BriefingController.cs`
- `Assets/GateCheck/Scripts/UI/GateCheckSession.cs`
- `Assets/GateCheck/Scripts/UI/ResultsController.cs`
- `Assets/GateCheck/Scripts/UI/ShiftController.cs`
- `Assets/GateCheck/Scripts/UI/ShiftRunState.cs`
- `Assets/GateCheck/Tests/EditMode/ShiftRunStateTests.cs`
- `Assets/GateCheck/Tests/PlayMode/ShiftFlowPlayModeTests.cs`
- `Assets/GateCheck/Tests/PlayMode/GateCheck.Tests.PlayMode.asmdef`
- Associated `.meta` files for new scripts/tests
- `buildplan.md`

Tests run:

- Pre-change fallback .NET NUnit harness for Phase 1 core/EditMode tests: 24 passed, 0 failed.
- Post-change fallback .NET NUnit harness including `ShiftRunStateTests`: 27 passed, 0 failed.
- Stubbed runtime compile with Unity API shims: 0 errors.
- Stubbed PlayMode test compile with Unity/Test Framework shims: 0 errors.
- Parsed `Packages/manifest.json`.
- Verified no protected Papers Please setting terms appear in `Assets`, `Packages`, or `ProjectSettings`.

Verification:

- Default shift still produces 24 seeded cases.
- Decisions advance the case queue and update score/streak.
- Scanner tool reveals hidden luggage feedback on scanner-gated cases.
- Forced timer/shift end routes to Results and creates a saved run result.
- Results screen has processed count and score available for PlayMode assertions.
- Logging calls now cover shift start, case start, tool use, check feedback, n-back prompt/result, decision, score breakdown, citation/missed detain, shift end, run result, and progress save/load events.

Known issues:

- Unity editor import and real Unity Test Runner execution could not be run because Unity is unavailable on this machine.
- The UI is intentionally placeholder OnGUI. It is playable, but Phase 3 should replace it with polished, portrait-safe mobile UI and verify layout on device-like resolutions.
- Scenes are still hand-authored YAML and should be opened/imported in Unity before considering editor verification complete.
- TextMeshPro essentials are still not imported because editor setup is pending.

Next recommended step:

- Start Phase 3: replace the placeholder OnGUI loop with a sharp mobile UI, add visual polish/animation/audio hooks, and run real Unity EditMode/PlayMode tests after editor import.

## Handoff 2026-05-25 17:34 +02:00 - Phase 3

Status:

Complete, with Unity editor import and Unity Test Runner verification still pending because no Unity executable is installed or available on PATH/common install locations in this environment.

Completed:

- Replaced the Briefing, Shift, Results, and Boot placeholder fallback `OnGUI` views with runtime-built uGUI/TextMeshPro mobile UI.
- Added a portrait-safe Canvas shell with `CanvasScaler`, safe-area fitting, fixed top status bar, scrollable content area, and fixed bottom action dock.
- Added readable cream paper document cards with compact icon labels, title rows, wrapped field rows, and scenario accent colors.
- Added traveler header, active rule/event strip, n-back answer controls, horizontal check chips, tool buttons, approve/deny/detain buttons, and desk feedback notes on the new UI path.
- Kept `ShiftRunState` as the gameplay/state authority; UI controllers still call the existing tool/check/decision/progress methods.
- Added fast non-blocking visual feedback: traveler/card intro, document snap-in, scanner sweep, stamp overlay, score pop, citation shake, detain/missed-detain alert pulse, and quarantine glitch wash.
- Added internal audio and haptic hook toggles with structured log events; haptics call platform vibration only on mobile builds.
- Added `MobileLayoutProfile` and `MobileSafeAreaFitter` for common phone aspect ratios and safe-area margins.
- Added PlayMode UI hierarchy smoke coverage and EditMode portrait layout metric coverage.

Files changed:

- `Assets/GateCheck/Scripts/GateCheck.Runtime.asmdef`
- `Assets/GateCheck/Scripts/UI/BriefingController.cs`
- `Assets/GateCheck/Scripts/UI/ResultsController.cs`
- `Assets/GateCheck/Scripts/UI/ShiftController.cs`
- `Assets/GateCheck/Scripts/UI/PlaceholderSceneController.cs`
- `Assets/GateCheck/Scripts/UI/GateCheckTheme.cs`
- `Assets/GateCheck/Scripts/UI/GateCheckUiFactory.cs`
- `Assets/GateCheck/Scripts/UI/MobileLayoutProfile.cs`
- `Assets/GateCheck/Scripts/UI/MobileSafeAreaFitter.cs`
- `Assets/GateCheck/Tests/EditMode/MobileLayoutProfileTests.cs`
- `Assets/GateCheck/Tests/PlayMode/ShiftFlowPlayModeTests.cs`
- `Assets/GateCheck/Tests/PlayMode/GateCheck.Tests.PlayMode.asmdef`
- Associated `.meta` files for new scripts/tests
- `buildplan.md`

Tests run:

- Fallback .NET NUnit EditMode harness including core, logger, `ShiftRunState`, and `MobileLayoutProfileTests`: 29 passed, 0 failed.
- Runtime source compile against Unity API stubs including core, logging, and all UI scripts: 0 errors.
- Verified no `OnGUI`, `GUILayout`, or `GUIStyle` references remain under `Assets/GateCheck/Scripts/UI`.
- Checked Unity availability on PATH and common install locations; Unity was not found.

Verification:

- Source-level layout checks cover 390x844 and 360x640 portrait profiles, including safe-area top/bottom margins.
- Bottom action dock buttons declare at least 48 px touch heights in the PlayMode hierarchy test.
- Main shift UI hierarchy exposes `TopStatusBar`, `DocumentStack`, and `BottomActionDock` for PlayMode smoke assertions.
- Core services and `ShiftRunState` were not redesigned; the Phase 2 decision/tool/check flow remains the backing behavior.

Known issues:

- Real Unity import, TextMeshPro essentials setup, PlayMode execution, and visual screenshot checks remain unverified until a Unity editor is installed.
- The UI uses runtime-generated shapes and text/icon labels, not final authored sprites or sound clips.
- Haptic/audio integration is hook-level only; final platform-specific haptic intensity and actual audio clips should be added during device QA.

Next recommended step:

- Start Phase 4 after opening the project in Unity: import/verify TMP essentials, run EditMode and PlayMode tests, visually inspect 390x844 and 360x640 portrait layouts, then expand sidequest content and balance.

## Handoff 2026-05-25 19:25 +02:00 - Phase 4

Status:

Complete for source/content work, with real Unity editor import, Test Runner execution, and screenshot-based 390x844 / 360x640 visual verification still pending because no Unity executable or Unity Hub is available on this machine.

Completed:

- Re-checked the project against `specification.md` and attempted to locate/open Unity before editing.
- Added a TextMeshPro essentials bootstrap under `Assets/GateCheck/Editor` plus a runtime TMP fallback font path to reduce blank-text risk when TMP essentials have not been imported yet.
- Tightened fixed-row and traveler-header text sizing/overflow behavior for small portrait layouts.
- Expanded default sidequest content while keeping the 24-case seeded shift:
  - Train cases now vary routes, stamps, expected seat zones, and visible route/seat comparison data.
  - Cruise cases now vary manifest, cabin, and crew badge combinations.
  - Airport alert cases now include both North Mare gate pressure and watchlist pressure.
  - Quarantine cases now cover health-stamp and scanner/contaminated-luggage checks with mild fictional labels.
- Added more traveler flavor lines and fictional contraband.
- Added scenario mastery counts to `RunResult`, `ShiftRunState`, and `ShiftSimulation`.
- Added sidequest badges:
  - Rail Stamp Ace
  - Deck Manifest Pro
  - Alert Desk Captain
  - Green Stamp Specialist
- Updated Results UI to show sidequest correctness counts.
- Updated `specification.md` for the new run-result fields and badges.
- Added focused EditMode coverage for sidequest ordering, case coverage, readable comparison data, solvability, scenario mastery counters, and badge awarding.

Files changed:

- `Assets/GateCheck/Editor/TextMeshProEssentialsBootstrap.cs`
- `Assets/GateCheck/Scripts/Core/GameModels.cs`
- `Assets/GateCheck/Scripts/Core/ProgressStore.cs`
- `Assets/GateCheck/Scripts/Core/ShiftGenerator.cs`
- `Assets/GateCheck/Scripts/Core/ShiftSimulation.cs`
- `Assets/GateCheck/Scripts/UI/GateCheckUiFactory.cs`
- `Assets/GateCheck/Scripts/UI/ResultsController.cs`
- `Assets/GateCheck/Scripts/UI/ShiftController.cs`
- `Assets/GateCheck/Scripts/UI/ShiftRunState.cs`
- `Assets/GateCheck/Tests/EditMode/ProgressStoreTests.cs`
- `Assets/GateCheck/Tests/EditMode/ShiftGeneratorTests.cs`
- `Assets/GateCheck/Tests/EditMode/ShiftRunStateTests.cs`
- `specification.md`
- `buildplan.md`

Tests run:

- Unity/Unity Hub availability check: not found on PATH or common install locations.
- Fallback .NET NUnit EditMode harness including core, logger, `ShiftRunState`, `MobileLayoutProfile`, and Phase 4 tests: 33 passed, 0 failed.
- Runtime source compile against Unity API/TextMeshPro/uGUI shims: passed.
- Parsed `Packages/manifest.json`.
- Verified no `OnGUI`, `GUILayout`, or `GUIStyle` references remain under `Assets/GateCheck/Scripts/UI`.
- Verified no protected Papers Please setting terms appear in `Assets`, `Packages`, or `ProjectSettings`.

Verification:

- Default shift remains 24 cases.
- Train begins at case index 6, cruise at 10, alert at 14, and quarantine at 22.
- Default shift includes at least 4 train cases, at least 4 cruise cases, 3 alert cases, and 2 quarantine cases.
- Perfect simulation processes all 24 cases with 0 citations and records train/cruise/alert/quarantine mastery counts.
- Generated cases validate as solvable when submitted with the expected decision and required reveal tools.

Known issues:

- Real Unity import, real TMP essentials import, real EditMode/PlayMode Test Runner execution, and visual screenshots remain unverified until Unity is installed or made available.
- The TMP bootstrap uses reflection to support package API differences; if Unity cannot auto-import essentials, use `GateCheck > Import TextMeshPro Essentials` or Unity's `Window > TextMeshPro > Import TMP Essential Resources`.
- UI still uses runtime-generated shapes/text rather than authored final sprites/audio.

Next recommended step:

- Start Phase 5 once Unity is available: import the project, verify TMP essentials, run Unity EditMode and PlayMode tests, take portrait screenshots at 390x844 and 360x640, then configure and test the Android build.

## Handoff 2026-05-25 20:55 +02:00 - Unity Verification

Status:

Complete for Unity editor import, TMP essentials, real Unity Test Runner coverage, and portrait runtime layout verification. Phase 5 can start from a verified Unity 6000 project.

Completed:

- Installed Unity Editor 6000.4.8f1 directly after Unity Hub failed its editor install with `Instance for interface 'ITranslate' is not in the container.`
- Opened/imported the project in Unity 6000.4.8f1.
- Imported TextMeshPro Essential Resources into `Assets/TextMesh Pro`, including `TMP Settings.asset` and the LiberationSans SDF assets.
- Updated the TMP bootstrap so batchmode imports the essentials package reliably under Unity 6.4 / `com.unity.ugui`.
- Added a gated runtime layout capture helper for Windows player verification; it only runs with `-gateCheckCaptureLayout`.
- Fixed portrait layout issues found by real captures:
  - Reserved vertical spacing in `MobileLayoutProfile` so top/content/dock rows do not overrun tight portrait heights.
  - Switched scroll viewport clipping from transparent `Mask` to `RectMask2D`, fixing blank scroll content in player builds.
  - Added a player-side nonblank content pixel check so future portrait captures fail if the scroll content disappears.
- Cleaned Unity 6 API warnings in touched runtime UI paths (`textWrappingMode`, `FindAnyObjectByType`).

Files changed:

- `Assets/GateCheck/Editor/TextMeshProEssentialsBootstrap.cs`
- `Assets/GateCheck/Scripts/Diagnostics/LayoutCaptureController.cs`
- `Assets/GateCheck/Scripts/Diagnostics.meta`
- `Assets/GateCheck/Scripts/Diagnostics/LayoutCaptureController.cs.meta`
- `Assets/GateCheck/Scripts/UI/GateCheckUiFactory.cs`
- `Assets/GateCheck/Scripts/UI/MobileLayoutProfile.cs`
- `Assets/GateCheck/Scripts/UI/ShiftController.cs`
- `Assets/GateCheck/Tests/PlayMode/ShiftFlowPlayModeTests.cs`
- `Assets/TextMesh Pro/**`
- Unity 6000 package/project import files under `Packages` and `ProjectSettings`
- Verification artifacts: `TestResults-EditMode.xml`, `TestResults-PlayMode.xml`, Unity/player logs, `LayoutScreenshots/shift-390x844.png`, and `LayoutScreenshots/shift-360x640.png`

Tests and verification run:

- Unity EditMode Test Runner: 33 passed, 0 failed.
- Unity PlayMode Test Runner: 5 passed, 0 failed.
- Windows player build for layout capture: Build Successful.
- Runtime portrait capture at 390x844: PASS, screenshot written to `LayoutScreenshots/shift-390x844.png`.
- Runtime portrait capture at 360x640: PASS, screenshot written to `LayoutScreenshots/shift-360x640.png`.
- Player capture logs show no runtime exceptions for the final captures.
- Visual inspection confirmed top status, traveler header, rules, memory panel, document content, fixed tool row, and fixed decision row render in portrait. The 360x640 viewport correctly clips the scroll content above the fixed bottom dock.

Known issues:

- Unity build logs still include startup licensing handshake noise before Unity resolves the Personal license; builds and tests complete successfully.
- The direct editor install verified Windows editor/player workflows only. Android build support/device deployment has not been configured or tested yet.
- UI still uses runtime-generated shapes/text rather than final authored sprites/audio.

Next recommended step:

- Start Phase 5: install/configure Android build support if needed, set Android player/build settings, make an Android build, and run device/emulator QA for portrait safe areas, haptics, audio hooks, persistence, and performance.

## Handoff 2026-05-25 21:38 +02:00 - Phase 5

Status:

Complete for Android release-candidate build and emulator QA.

Completed:

- Installed Unity Android Build Support for Unity 6000.4.8f1 through the official target support installer after Unity Hub module install was unavailable for the direct editor install.
- Configured external Android tools:
  - Android SDK: `C:\Users\adsch\AppData\Local\Android\Sdk`
  - Android NDK: `C:\Users\adsch\AppData\Local\Android\Sdk\ndk\27.2.12479018`
  - JDK: `C:\Codex\Tools\jdk-17.0.18+8`
- Added an Android editor build helper that configures portrait Android player settings and produces a development APK.
- Set Android package id/version for the QA build: `com.codex.gatecheck`, version `0.1.0`.
- Added build/version/device/screen/safe-area metadata to `app_start` logs.
- Fixed emulator portrait layout overflow by converting raw `Screen.width`/`Screen.height` pixels into CanvasScaler reference units before applying mobile layout metrics.
- Added an EditMode test covering 1080x2400 screen-pixel conversion with a top cutout.
- Added a Phase 5 Android QA checklist and pulled Android smoke artifacts.
- Built the Android development APK at `Build\Android\GateCheck-0.1.0-dev.apk`.
- Installed and smoke-tested the APK on an Android 15 x86_64 emulator in portrait.
- Completed a full 24-case shift on emulator, including all four tools, n-back answers, Results, progress save, and relaunch persistence.

Files changed:

- `Assets/GateCheck/Editor/AndroidBuildQa.cs`
- `Assets/GateCheck/Editor/AndroidBuildQa.cs.meta`
- `Assets/GateCheck/Scripts/Logging/UnityGameLog.cs`
- `Assets/GateCheck/Scripts/UI/MobileLayoutProfile.cs`
- `Assets/GateCheck/Scripts/UI/BriefingController.cs`
- `Assets/GateCheck/Scripts/UI/ShiftController.cs`
- `Assets/GateCheck/Scripts/UI/ResultsController.cs`
- `Assets/GateCheck/Scripts/UI/PlaceholderSceneController.cs`
- `Assets/GateCheck/Tests/EditMode/MobileLayoutProfileTests.cs`
- `ProjectSettings/ProjectSettings.asset`
- `QA/AndroidPhase5Checklist.md`
- `QA/AndroidArtifacts/gatecheck_20260525_193442.log`
- `QA/AndroidArtifacts/gatecheck.progress.v1.json`
- `LayoutScreenshots/android-emulator-briefing-fixed.png`
- `LayoutScreenshots/android-emulator-shift-fixed.png`
- `LayoutScreenshots/android-emulator-after-five.png`
- `LayoutScreenshots/android-emulator-results-fixed.png`
- `LayoutScreenshots/android-emulator-relaunch.png`
- `buildplan.md`

Tests run:

- Unity EditMode Test Runner: 34 passed, 0 failed (`TestResults-EditMode-Phase5.xml`).
- Unity PlayMode Test Runner: 5 passed, 0 failed (`TestResults-PlayMode-Phase5.xml`).
- Android build: succeeded with Unity 6000.4.8f1, Android SDK 36, NDK r27c, JDK 17.
- `aapt dump badging` verified package `com.codex.gatecheck`, min SDK 25, target SDK 36, portrait feature, and native code for `arm64-v8a`, `armeabi-v7a`, and `x86_64`.

Verification:

- Emulator: `sdk_gphone64_x86_64`, Android 15 / API 35, 1080x2400, density 420, rotation 0, display cutout top inset 136 px.
- App launched cold without current fatal crash; earlier ARM translation crash was avoided by adding x86_64 and disabling optimized frame pacing for the QA build.
- Portrait screenshots verified Briefing, Shift, five-plus-case progress, Results, and relaunch screens.
- Game log verified `app_start`, `shift_start`, all four `tool_use` events, `nback_result`, `decision_submitted`, `haptic_hook`, `audio_hook`, `shift_end`, and `progress_save_success`.
- Progress file persisted across force-stop/relaunch at `/sdcard/Android/data/com.codex.gatecheck/files/gatecheck.progress.v1.json`.
- Relaunch generated a new log and the app returned to a portrait-safe Briefing screen.
- Memory sample after relaunch: `TOTAL PSS` about 218 MB on the emulator.

Known issues:

- Unity logs still include licensing handshake noise before resolving the Personal license; tests and builds pass.
- The Android QA build includes x86_64 for emulator coverage. Before store/release packaging, remove x86_64 if not needed and produce a non-development ARM64-focused build or AAB.
- `PlayerSettings.Android.optimizedFramePacing` is disabled for this QA build because the ARM-only emulator run crashed in `libswappywrapper.so`; revisit Swappy/frame pacing on a physical ARM device.
- Haptic/audio hooks are logged and do not throw, but actual haptic feel and audible mix still need physical-device validation with final authored assets.
- UI still uses runtime-generated shapes/text rather than final authored sprites/audio.

Next recommended step:

- Start a v1 polish/release phase: physical Android device QA, final sprite/audio pass, ARM64 release/AAB packaging, icon/splash metadata, and a short public test build checklist.
