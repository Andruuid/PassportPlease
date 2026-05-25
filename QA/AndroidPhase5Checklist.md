# GateCheck Android Phase 5 QA Checklist

Build target:

- Unity 6000.4.8f1.
- Android development APK.
- Portrait only.
- Package id: `com.codex.gatecheck`.

Manual smoke:

- Launch the app from a fresh install.
- Confirm the app opens in portrait and critical UI is clear of cutouts/status/navigation safe areas.
- Start a shift from Briefing.
- Process at least 5 cases.
- Use Scanner, Talk, Watchlist, and Search once each.
- Answer at least one n-back prompt.
- Confirm approve/deny/detain haptic hooks trigger on hardware when haptics are enabled.
- Confirm button click, stamp, scanner, citation, detain, and shift-end audio hooks do not throw or stall.
- Finish or force-end the shift and confirm Results shows processed count and score.
- Relaunch the app and confirm progress persists.
- Pull the latest file from `Application.persistentDataPath/Logs` and verify `app_start`, `shift_start`, `case_start`, `tool_use`, `decision_submitted`, `score_breakdown`, `shift_end`, and progress save/load events.
- Watch for sustained frame drops or input lag during rapid case decisions.

Known environment checks:

- `adb devices -l` should list the target device or emulator.
- Latest Unity player log should not contain runtime exceptions.
- Latest game log should include Unity version, platform, app version, build GUID, screen size, and safe area.
