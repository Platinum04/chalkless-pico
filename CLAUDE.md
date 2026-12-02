ChalkLess is already built and working. This brief describes the target standard we are upgrading to: multi-device support, hands-free cutting, better alignment and accuracy, and cleaner architecture.
- Do not rebuild from scratch. Keep what works.
- Do not refactor working code just to match the folder layout in this brief. Move things gradually, only when a feature you are working on needs it.
- Before changing anything, find out how the current app does each part (measurements, pattern generation, placement, rendering, steps). Treat the existing drafting formulas and pattern data as correct and owned by the project owner. Never change them unless asked.
- Every upgrade must leave the current Quest build working. If a change would break existing behaviour, stop and ask.
- Sections 4–7 are the target. Section 10 is the upgrade path to get there.
ChalkLess is a mixed-reality tailoring app. A tailor enters a client's measurements, chooses a garment style, and sees the full-size pattern overlaid on real fabric on their own cutting table. They line the virtual pattern up with the fabric and follow step-by-step cutting guidance. Piece labels, fold marks, cut lines and stitch lines show what to cut, where to fold and which pieces go together.

Goal: less time drafting on paper or chalking fabric. The tailor stays in control of every cut. The app guides and never decides on its own.

Core reality of use: the tailor's eyes are on the fabric and their hands are on scissors, pins or a tape measure. Every interaction design decision follows from this.
Rules that follow:
- Eye gaze is an optional enhancement, never required. Head direction is the baseline "gaze".
- Every feature must have a path that works on all three devices, or must be clearly marked as device-specific with a fallback.
- Colours must work on optical see-through (bright, never rely on dark or black lines).
- Unity 6 (LTS), URP, Unity Build Profiles
- OpenXR with XR Plug-in Management
- Shared layer: AR Foundation, XR Interaction Toolkit (XRI), XR Hands, Input System
- Quest / Meta: Meta XR Core SDK, MR Utility Kit (MRUK), Depth API, EnvironmentRaycastManager, Spatial Anchors
- Android XR / Aura: Android XR Extensions for Unity, AR Foundation plane and anchor managers
- Tooling: Unity CLI (editor, play mode, builds), Meta VR CLI metavr (device, simulator, docs, skills, MCP server)
Never guess an API. Before using any Meta or Android XR API, check it: metavr docs search "<topic>" or the official Android XR / Unity docs. If unsure, say so and ask.
One shared app, small per-device rigs. Never duplicate the main scene per device.
```
Assets/ChalkLess/
  Core/                    # Pure C#, NO UnityEngine.XR / Meta / Android XR references
    Measurements/          # Client, measurement set, units, validation
    Patterns/              # Style templates, drafting rules, pattern pieces (polylines in mm)
    Cutting/               # Cutting plan, steps, piece order, fold/notch/grain data
    Persistence/           # Save/load clients, projects (JSON)
  App/                     # Unity-side shared logic (MonoBehaviours, UI, rendering)
    Rendering/             # Line renderer for cut/stitch/fold, labels, themes
    Alignment/             # Placement + alignment flow (uses interfaces only)
    Steps/                 # Step-by-step cutting flow UI/state machine
    Input/                 # Command system (Next, Back, Repeat, ToggleLayer...)
    UI/
  Platform/
    Abstractions/          # ISurfaceFinder, IAnchorStore, IInputProvider, IOcclusionProvider, IDeviceCapabilities, IDisplayProfile
    Quest/                 # Meta implementations + Rig_Quest prefab
    AndroidXR/             # Aura implementations + Rig_AndroidXR prefab
    MetaGlasses/           # Glasses implementations + Rig_Glasses prefab
    Editor/                # Simulated implementations for editor / XR Simulator
  Scenes/
    Bootstrap.unity        # Detects/selects platform, loads rig, loads Main additively
    Main.unity             # Shared content scene
  Tests/
    EditMode/              # Core tests (pattern math, measurements, steps)
    PlayMode/
```
- Separate assembly definitions for Core, App, Platform.Abstractions and each Platform folder. Core must compile with no XR packages.
- Platform-specific code is selected by Build Profiles + scripting define symbols: CHALKLESS_QUEST, CHALKLESS_ANDROIDXR, CHALKLESS_METAGLASSES.
- IDeviceCapabilities exposes: HasEyeTracking, HasHandTracking, HasDepthOcclusion, IsOpticalSeeThrough, HasTrackpad, SupportsPersistentAnchors. App code checks capabilities and never checks device names.
- Editor: a "Simulate device" dropdown on Bootstrap loads the matching rig with simulated providers.
- Measurements are entered in cm (inches optional) and stored internally in millimetres (float/double).
- Pattern geometry lives in mm in a 2D "fabric space". Convert to Unity metres only at render time.
- One conversion utility only. Unit-test it.
- Assume tracking can drift by several mm. Always provide: 
  - a 10 cm × 10 cm test square the tailor can check with a tape measure,
  - a one-tap Re-align,
  - a drift warning if the anchor/pose moves beyond a threshold.
- Create/edit a client and a measurement set (bust/chest, waist, hip, shoulder, sleeve length, back length, inseam, etc. Required fields depend on the style).
- Validate ranges and flag impossible combinations. Never silently "fix" a measurement.
- Data entry happens before cutting (flat panel UI, keyboard-friendly, optional phone/tablet entry later).
- Keep the existing styles and drafting logic. If they are hard-coded, they may later move into data-driven templates (JSON/ScriptableObject), but only with tests proving the output pattern is identical before and after.
- Do not invent tailoring formulas. Any new formula goes in data, marked needsTailorReview: true until the project owner confirms it.
- Output per piece: cut line (with seam allowance), stitch line, fold line(s), grainline, notches, label (piece name, "Cut 2", "On fold", size/client).
1. Find the table: Quest uses EnvironmentRaycastManager (no room scan needed); Android XR uses AR Foundation plane detection. Both go behind ISurfaceFinder.
2. Place a fabric rectangle (the tailor enters fabric width/length) on the table.
3. Two-corner alignment: the tailor pinches (or points and confirms) two fabric corners. The rectangle snaps to them.
4. Fine nudge (mm steps) for move/rotate, then Lock.
5. Save with IAnchorStore (Quest: Spatial Anchors SaveAnchorAsync, store the UUID; Android XR: AR anchors / persistence where supported). Restore on next launch.
6. Show the 10 cm test square, Re-align and the drift warning (section 5).
- Thin, crisp world-space lines lying flat on the fabric (no z-fighting; small offset above the surface).
- Line types must differ by pattern AND colour: cut = solid, stitch = dashed, fold = dash-dot plus a fold icon, grainline = arrow, notches = small ticks.
- Colour themes the tailor can switch to contrast with the fabric (light fabric / dark fabric / patterned).
- IDisplayProfile: on optical see-through (Aura), use bright colours only and expose dimming; on passthrough, normal palette.
- Hand occlusion: where supported (Quest Depth API), lines render behind the tailor's hands. Elsewhere, fade lines near tracked hand joints.
- Labels lie flat on the piece and stay readable from a standing position. Billboard only when the tailor looks at them.
- State machine: Overview → Lay out pieces → For each piece: Highlight → Cut → Confirm → Next → Done.
- Show only the current piece/line highlighted. Everything else is dimmed.
- Show the step text: what to cut, fold info, how many ("Cut 2 on fold"), what it joins with.
- Progress indicator (e.g. "Piece 3 of 7"). Back/Repeat are always available.
- Nothing advances automatically while the tailor is cutting. The tailor confirms each step.
Everything goes through one command system (Next, Back, Repeat, ToggleStitchLines, ToggleLabels, ReAlign, Menu), so every input method triggers the same commands:
1. Voice commands: "next", "back", "repeat", "show stitch", "re-align".
2. Keyboard / Bluetooth foot pedal (it appears as a keyboard): e.g. Space = Next, B = Back.
3. Free-hand wrist menu (XR Hands): opens with a palm-up gesture plus a pinch on the non-dominant hand.
4. Head direction + dwell to select large buttons.
5. Puck trackpad on Aura.
6. Eye gaze only if HasEyeTracking.
- Never require the scissor hand. The tailor sets their dominant hand in settings.
- Pause gesture recognition while cutting (a hand holding a tool tracks badly). Only explicit commands advance steps.
- The tailor looks down at a table for a long time: put the UI near the table edge or on the wrist, never head-locked in the centre of view.
- Large text, high contrast, minimal panels during cutting.
- A clear "app is guidance only — check before cutting" notice in the first-run flow.
- Recentre and "hide everything" commands for when the tailor needs a clear view.
- Local JSON save for clients, measurements, projects, the last alignment and progress through the steps.
- Export the pattern as SVG/PDF at 1:1 scale (a fallback for printing, and a way to verify the geometry).
- Quest: steady 72 fps minimum (90 preferred). Android XR: hit the device target frame rate.
- No allocations per frame in the render/step loops. Batch line meshes per piece.
- EditMode tests for all Core math (unit conversion, drafting engine, seam allowance offset, step generation).
- PlayMode smoke test: Bootstrap → simulated rig → place → align → step through one piece.
1. Plan first. For any task, write a short plan (files, approach, risks) and wait for approval before writing code.
2. One feature, bug or refactor per task. No "build the whole app" changes.
3. Stay in scope. When working on one platform folder, do not touch other platform folders. Do not edit Core for a platform-specific fix.
4. No new packages, SDK upgrades or project-settings changes without asking.
5. Verify your own work every time: 
   - Compile, and run EditMode tests through Unity CLI.
   - Run play mode in the editor with the simulated rig, or the XR Simulator (metavr xrsim runtime activate).
   - On Quest: metavr device health-check, then build and metavr app launch <package> --verify. Read the logs and take a headset screenshot through the metavr MCP server when useful.
6. Look up docs, don't guess: metavr docs search "..." for Meta, and the official Android XR docs for Aura.
7. Report at the end of every task: what changed (files), how it was verified, what is untested (e.g. "not tested on Aura hardware"), and the suggested next small task.
8. Ask, don't assume, about tailoring rules, measurements, style details or anything that affects real cuts.
```
unity setup claude        # or: unity setup codex
metavr init               # Meta VR agent skills + metavr MCP server
metavr doctor             # check Unity, Java, Android SDK
metavr device health-check
```
- U0 – Audit + gap report (no code changes): map how the existing app works today: scenes, scripts, packages, XR settings, how measurements become a pattern, how the pattern is placed, rendered and stepped through. Then produce a table: Feature in this brief → Exists / Partial / Missing → Risk → Effort. Propose the order of the upgrades below based on that table. Ask the owner's questions.
- U1 – Safety net: add EditMode tests that capture the current pattern output for each existing style (golden tests), so later changes can't silently alter the patterns. Add a PlayMode smoke test of the current flow.
- U2 – Accuracy and alignment upgrade: two-corner alignment, mm nudge, lock, 10 cm test square, Re-align, drift warning, anchor persistence (Quest first).
- U3 – Hands-free input: wrap the existing actions in the command system, then add keyboard/foot pedal, voice, a free-hand wrist menu, head dwell and the cutting-mode gesture pause. Keep the existing inputs working.
- U4 – Rendering upgrade: distinct line styles (pattern + colour), fabric-contrast themes, hand occlusion/fade, flat readable labels, current-step highlighting.
- U5 – Step flow upgrade: "only the current piece is highlighted", progress, Back/Repeat, explicit confirm, piece-joining info.
- U6 – Multi-device architecture: introduce Platform/Abstractions interfaces and IDeviceCapabilities by wrapping the existing Meta code (no behaviour change), add Bootstrap + rig prefabs, Build Profiles and define symbols, and the simulated editor rig.
- U7 – Android XR / XREAL Aura port: Android XR implementations, optical see-through palette + dimming, trackpad, FOV check.
- U8 – Meta Glasses port: confirm capabilities from docs, then adapt.
- U9 – Polish and store readiness: persistence gaps, SVG/PDF 1:1 export, onboarding + safety notice, performance pass, store metadata.
The order may change after U0, but U0 and U1 always come first.