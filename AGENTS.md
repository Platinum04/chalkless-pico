# AGENTS.md — ChalkLess PICO port (shared rules for Codex, Claude Code and other agents)
ChalkLess is already built and working. This repo is the **PICO port** of the original Quest app (history before 2026-11-18 is the Quest app; keep it intact). Target: PICO OS 6, running in the **official PICO Emulator** for the "Build with AI – PICO Space Program" hackathon (deadline 2027-02-01 21:00 GMT+1).

## What ChalkLess is
A mixed-reality tailoring app. The tailor enters measurements, picks a style, and sees the full-size pattern on real fabric on their cutting table, with step-by-step cutting guidance. The app guides; the tailor decides every cut. Eyes on fabric, hands on tools: every interaction design decision follows from this.

## Ownership rules (unchanged)
- Do not rebuild from scratch. Keep what works; move code only when a feature needs it.
- Drafting formulas and pattern data belong to the project owner. Never change them. Golden tests (`Assets/ChalkLess/Tests/Editor/DefaultDraftSnapshotTests.cs`) must stay green.
- Do not invent tailoring formulas. Any new formula goes in data, marked `needsTailorReview: true`.
- Validate measurements and flag impossible combinations. Never silently "fix" a value.
- Measurements in cm (inches optional), stored in mm. Pattern geometry in mm fabric space; convert to metres only at render time through the one tested conversion utility.

## Target platform
- PICO-only build. No Meta SDK code or packages (`com.unity.xr.meta-openxr`, Meta OpenXR features, Quest controller profiles, Quest build menus are removed in P1).
- Unity 6000.6.\*, URP, Android, OpenXR, **PICO OS 6 Unity SDK** from `Pico-Developer/PICO-Unity-SDK` (`com.bytedance.pico.xr`, namespace `ByteDance.PICO.XR`). XR Mode (immersive app with passthrough).
- Never use the legacy PICO Unity Integration SDK, `Unity.XR.PXR`, or `com.unity.xr.picoxr`.
- Shared layer stays: AR Foundation, XR Interaction Toolkit, XR Hands, Input System.
- Only public PICO tools and features (hackathon rule).

## Emulator reality
- The demo runs in the PICO Emulator only. Passthrough there is simulated; hands come from webcam hand simulation. Never claim real-device validation.
- Every feature needs an emulator-friendly path: a virtual table/fabric when no plane/mesh is available, keyboard fallback for every command, hands-first interaction (controller optional, never required).
- Capability checks at runtime (hands, planes, anchors, mic). App code checks capabilities, never device names.

## Tooling
- `pico-cli` (setup, build, install, launch, logs, emulator control) and the PICO knowledge server (`query_graph`).
- Unity CLI (`unity`) for editor, tests and builds.
- **Never guess an API.** Check PICO knowledge/docs first; if unsure, say so and ask.

## Accuracy and alignment
Assume drift. Always provide a 10 cm × 10 cm test square, one-tap Re-align, a drift warning, two-corner alignment, mm nudge and Lock.

## UI design direction
- Panels follow **PICO's Cloud Crystal spatial design language** (PICO OS 6): translucent glass-like surfaces that adapt to the room, depth, soft light, rounded shapes, clear hierarchy (similar in spirit to visionOS glass). Look up the official Cloud Crystal guidelines through the PICO knowledge server or developer docs before building UI; never guess tokens or values.
- Replace the old Meta Horizon styling (`ChalkLessTheme`, `SpatialUI`) gradually, keeping one token set.
- Pattern lines stay bright and high-contrast on fabric; glass styling is for panels, not for cut/stitch lines.

## Rendering
Cut = solid, stitch = dashed, fold = dash-dot + icon, grainline = arrow, notches = ticks. Bright colours, switchable fabric-contrast themes. Labels flat on the piece.

## Steps and input
- Overview → Lay out → per piece: Highlight → Cut → Confirm → Next → Done. Only the current piece highlighted. Nothing advances automatically.
- One command system (Next, Back, Repeat, ToggleStitchLines, ToggleLabels, ReAlign, Menu, HideAll). Inputs: keyboard/foot pedal, hand pinch/poke, wrist menu, head dwell, voice where supported.
- Never require the scissor hand. Pause gesture recognition while cutting.

## AI assistant (Claude API)
- (a) Voice/text measurement entry parsed into the form for the tailor to confirm. Never auto-save or change values.
- (b) Step help answered only from the current cutting plan data.
- AI never invents or changes drafting formulas or pattern geometry.
- **No API key in the APK.** Calls go through an owner-approved proxy.

## Working rules
1. Plan first (files, approach, risks); wait for approval.
2. One phase/feature per task. Phases: P0 audit → P1 PICO build in emulator → P2 placement & alignment → P3 input/commands → P4 AI → P5 polish & demo path → P6 README, LICENSE, APK release, video script.
3. No new packages, SDK upgrades or project-settings changes without asking.
4. Verify every change: compile, EditMode tests, emulator run (pico-cli install/launch, logs, screenshot).
5. Report: files changed, how verified, what is untested, next small task.
6. Ask about tailoring rules, measurements or anything that affects real cuts.
7. Commit or push only when asked. Never touch the original Quest repo (chalkless-unity).

## AI agents and attribution (hackathon: "Build with AI")
- This project is built by the owner with two coding agents: **Claude Code** and **OpenAI Codex**, plus the **PICO CLI** (`pico-cli`, its agent skills and the PICO Unity MCP tools). The owner decides; agents propose, implement and verify.
- Shared rules live in this file and in `AGENTS.md` (same content). Keep them in sync.
- **Credit the agent in every commit it helped write**, with a trailer line: `Co-Authored-By: Claude <noreply@anthropic.com>` for Claude Code, `Co-Authored-By: Codex <noreply@openai.com>` for Codex. Never hide AI involvement.
- **Log every phase in `docs/ai-log.md`**: date, agent and model, what was asked, what it did (including PICO CLI commands and skills), how it was verified, and what the owner decided. Short entries; append, never rewrite history.
- The judging criteria are in `docs/hackathon/judging.md`. Weigh plans against them.

<!-- pico-cli:plugin-context:pico-unity-agentic-tools:start -->
## Plugin Context

Also read `./PICO-UNITY-AGENTIC-TOOLS.AGENTS.md` for PICO Unity plugin guidance.
<!-- pico-cli:plugin-context:pico-unity-agentic-tools:end -->
