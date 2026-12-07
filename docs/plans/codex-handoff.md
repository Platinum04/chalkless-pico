# Codex handoff: P2 slice 2 → P6

Assigned by the owner on 2026-12-07. Deadline: 2027-02-01 21:00 GMT+1.
Codex: read `AGENTS.md` first. Its rules win over this brief.

## Rules that still apply
- One phase or slice per task. Write the plan (files, approach, risks), then **wait for the owner's approval** before you edit anything.
- Never change drafting formulas or pattern data. The golden tests (`DefaultDraftSnapshotTests`) must stay green.
- Ask before adding packages, upgrading the SDK or changing project settings.
- Verify every change: compile, EditMode tests, and a run in the PICO Emulator (`pico-cli` install/launch, logs, plain `capture screenshot`, not `--spatial`).
- Add a `Co-Authored-By: Codex <noreply@openai.com>` line to each commit. Commit only when the owner asks.
- After each task, append an entry to `docs/ai-log.md`, and log the owner's prompts word for word in `docs/prompt-log.md`.

## State on 2026-12-07
- P1 is signed off: the clean APK reaches Focused in the emulator, and the table, fabric and panels render.
- P2 slice 1 is committed: `Core/Units.cs`, `Core/FabricAlignment.cs` and their tests (183/183 pass). It is not wired into the app yet.
- The working tree has uncommitted settings, manifest and XR changes, plus untracked `PXR_Loader`/`PXR_Settings` assets. **Task 0:** list them, explain each one, and ask the owner whether to commit or discard it.
- Emulator notes:
  - HAND_TRACKING is granted with adb (`adb shell pm grant ...`).
  - The XRI `GravityProvider` is turned off on the headset.
  - The performance check skips in the emulator.

## Queue (in order)
1. **P2 slice 2:** wire `FabricAlignment` into the setup panel, add the keyboard corner cursor, replace the inline cm→m conversions in `ChalkLessWorkspace` with `Units`, and show the 10 cm test square, Re-align, Lock and the drift warning. See `docs/plans/P2-placement-alignment.md`.
2. **P3 input and commands:** one command system (Next, Back, Repeat, ToggleStitchLines, ToggleLabels, ReAlign, Menu, HideAll).
   - Inputs: keyboard (foot pedal), hand pinch/poke, wrist menu, head dwell.
   - Pause gesture recognition while the tailor is cutting.
   - Run the full flow (Overview → Lay out → Highlight/Cut/Confirm per piece → Done) in the emulator.
3. **P4 AI assistant:**
   - Text (and voice where supported) measurement entry, parsed into the form for the tailor to confirm.
   - Step help answered only from the current cutting plan.
   - **No API key in the APK.** Ask the owner which proxy to use before writing any network code.
4. **P5 polish:**
   - Cloud Crystal panels: get the tokens from the PICO knowledge server; never guess them.
   - Sounds and first-run onboarding with the "guidance only" notice.
   - Plane detection with the virtual table as fallback.
   - A fixed demo path.
5. **P6 submission:**
   - README with testing instructions, and a LICENSE (the owner picks it).
   - The APK as a GitHub release (owner approval needed).
   - A video script under 3 minutes, recorded in the emulator only, that explains how the agents were used.
   - Finish `docs/devpost-description.md`.
   - Work through the checklist in `docs/hackathon/judging.md`.

## Fallback if time is short
- P4: text-only entry.
- P5: styling and the demo path only.
- Keep at least the last 10 days for P6.
