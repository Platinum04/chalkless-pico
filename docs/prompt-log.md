# Prompt log

The owner's prompts to the AI agents, word for word (typos kept), with a one-line note of what each one led to. It complements [ai-log.md](ai-log.md), which records the outcome of each phase. Append only.

Format: time (GMT+1) · agent (model) · **prompt** → result.

---

## 2026-12-03 · Claude Code (Claude Opus 5.5) · P1 black view → content renders

| # | Owner prompt (verbatim) | What the agent did |
| --- | --- | --- |
| 1 | `continue P1: fix the black view` | Read the emulator logcat and the installed PICO 6.3 docs (the knowledge MCP timed out). Found that the missing `HAND_TRACKING` permission let the system take focus and stopped the XR session. Tested with an adb grant: the session became Visible. Proposed three fixes and waited for approval. |
| 2 | `Yes, go ahead` | Added a runtime permission request, the `pvr.display.orientation=180` manifest hook, and a fix for the workspace disabling its own GameObject. 158/158 tests passed; built p1b. |
| 3 | `okay ,  what next to do ?? perfect it  , or is there anything complex codex should quickly run since you are running out of usage limit soon` | Recommended verifying before polishing. Wrote a self-contained Codex handoff prompt; logged state in ai-log and agent memory. |
| 4 | `now continue with you task` | Checked the build progress (still running). |
| 5 | `so should codex start with the prompt you gave ??` | Advised against it: two agents would clash in one emulator. The prompt is only a fallback. |
| 6 | `okay` | Waited for the build. |
| 7 | *(build finished)* | Installed p1b. Found that the emulator SystemUI had hung (an ANR dialog held focus), so restarted the emulator. Confirmed the in-app permission prompt appears. |
| 8 | `i cant see allow on emulator , its blank` | Confirmed the emulator does not draw the prompt over the immersive app; simulated Allow with an adb grant. The session reached **Focused**, but the app content was still not visible. |
| 9 | `Yes, add cube` | Added two temporary debug cubes and position logging. Found that `--spatial` screenshots hide the app layer, and that the XRI rig's gravity made the head fall to y = −54 m. Disabled gravity on headsets (API checked in the installed XRI). The garment panel, table and fabric now render. Removed the debug code; 158/158 tests passed. |
| 10 | `how is it going ??` | Reported build progress. |
| 11 | `Yes, commit` | Committed `a50aa0d` (P1 fixes, ai-log, evidence), with an AI co-author trailer. |
| 12 | `okay , lets continue and mak eit perfect , and yeah , remmeber they said tehy will likely see oprompt log and how i prompt , kinldy make it perfect okay ,..and  yeah , whereis unity ?? its still not open yet` | Started a clean build without debug code. Created this prompt log. Next: input test, performance check, then open the Unity Editor (it must stay closed during CLI builds). |
| 13 | `alright , now continue with your task` | Installed the clean build p1e: Focused, panel, table and fabric visible (`p1e-clean.png`). Ran `pico-app-performance-check`: SKIPPED, because the runner measures only real PICO hardware. Opened the Unity Editor for the owner. |
| 14 | `the mearsuement scren open` | The owner selected Buba in the emulator; the agent confirmed with a screenshot (`p1e-measurements.png`). P1 input path verified. Committed. |
| 15 | `Yes, start P2` | Recorded the owner's P1 sign-off. Started P2 by reading the approved plan; proposed the first slice for approval before writing code. |

## 2026-12-03 · Claude Code (Claude Opus 5.5) · P2 slice 1: alignment maths

| # | Owner prompt (verbatim) | What the agent did |
| --- | --- | --- |
| 16 | `Yes, go ahead` | Wrote `Core/Units.cs`, `Core/FabricAlignment.cs` and `Tests/Editor/FabricAlignmentTests.cs` (engine-free, mm). The CLI test run was blocked because the owner's Unity Editor had the project open; asked the owner to close it or run the tests in the Editor. |
| 17 | `Closed Unity` | Ran the full EditMode suite with the Unity CLI: 183/183 passed (158 existing including the golden draft tests, plus 25 new alignment tests). |
| 18 | `Yes, commit` | Committed P2 slice 1. |
| 19 | `Yes, commit docs` | Checked docs for secrets (none) and committed the plans, design notes, judging notes, proposals, Devpost draft and remaining evidence. |
