# ChalkLess: Cut right the first time

**Mixed-reality garment drafting and cutting guidance for tailors and dressmakers.**

Transferring a pattern to fabric takes time. It also leaves room for mistakes: a misplaced fold, a missed seam allowance, or a cut on the wrong line can cost a piece of cloth. ChalkLess aims to put the pattern at real size on the worktable and make the next action clear without taking the tailor’s eyes off the fabric.

This repository is the **PICO port** of ChalkLess, built for the PICO Space Program "Build with AI" competition (Unity track). It targets PICO OS 6 and runs in the official PICO Emulator 6.3. The port is in progress; see [Where the Unity build stands](#where-the-unity-build-stands).

**Latest:** a webcam-tracked right-hand pinch advanced the cutting guide in the PICO Emulator. Read the [devlog](docs/devlog/2026-12-14-first-pinch-on-pico.md).

| Fabric alignment, PICO Emulator | Guide after a hand pinch, PICO Emulator | Buba cutting guide, Unity Play Mode |
| --- | --- | --- |
| ![Align the fabric panel in the PICO Emulator](docs/media/05-pico-emulator-fabric-realignment.png) | ![Measure step after a right-hand pinch](docs/media/06-pico-emulator-guide-after-pinch.png) | ![Neckline cutting step for the Buba](docs/media/04-unity-play-mode-buba-cutting-guide.png) |

### Background

ChalkLess began as a Meta Quest app, developed before November 18, 2026. This repository carries that history forward and ports the app to PICO.

## The tailoring workflow

1. **Choose a garment.** Pick a style and enter the client's measurements manually. The headset does not measure the client.
2. **Prepare the fabric.** Find the worktable, fold the cloth as directed, and align the full-size pattern with the fold and grain. Manual positioning is planned as a fallback to detection.
3. **Follow the cutting sequence.** Focus on one edge at a time. The solid line is the cut; the dashed line is the stitch. The pattern accounts for allowances at neck, body and hem edges. Fold and measurement guides are not cuts.
4. **Review the pieces.** Check the pieces against a final summary. Any fabric-saving figure is an estimate until validated against real cuts.

This is the intended workflow for Unity; not all steps are implemented there yet.

## The 16-style collection

The table shows the full collection planned for Unity. The current Editor preview supports Buba; the other 15 styles are planned.

| Style | What the guide covers |
| --- | --- |
| Buba | Top with separate front and back folds, neckline, sleeves and hem |
| Agbada | Wide robe, sleeve openings and an embroidery-panel guide |
| Dashiki | V-neck, yoke guide, sleeves and side seams |
| Long-sleeve kaftan | Neck placket, long sleeves and side slit |
| Short-sleeve kaftan | Neck placket, short sleeves and side slit |
| Bubu | Loose gown with an integrated shoulder-and-sleeve outline |
| Suit | Jacket and trousers, including lapel, collar and waistband |
| Blazer | Lapel, front and back, and two-piece sleeves |
| Joggers | Front and back legs, waistband and cuffs |
| Palazzo trousers | Wide front and back legs and waistband |
| A-line dress | Armholes, flared sides and hem |
| Sheath dress | Fitted sides, waist dart marks and hem |
| Wrap dress | Back, overlapping front, sleeves and tie |
| Maxi gown | Bodice and full-length skirt |
| Corset | Six-panel draft with grainline guides |
| Wrap skirt | Waistband, wrap edges and hem |

## Where the Unity build stands

| Area | Status |
| --- | --- |
| Drafting and construction | Buba is implemented in pure C# with sleeve matching, separate cut and stitch paths, joined allowances and fold clipping. The other 15 recipes are not yet implemented. |
| Editor preview | A top-down stand-in shows the generated Buba lay at scale and lets you move through its seven steps. |
| PICO build | PICO OS 6 Unity SDK (`com.bytedance.pico.xr`) on OpenXR. The Android build installs, launches and renders in the official PICO Emulator 6.3. |
| Placement and alignment | Virtual table fallback in the emulator, two-corner fabric alignment, mm nudge, Lock, one-tap Re-align and a 10 cm test square. Live drift detection is not yet implemented. |
| Commands and input | One command system (Next, Back, Repeat, Toggle stitch lines, Toggle labels, Re-align, Menu, Hide all) shared by keyboard / foot pedal, hand pinch-and-hold, fingertip poke, a left-wrist menu and opt-in head dwell. Gestures pause during cut steps. A right-hand pinch advancing a step is verified in the emulator with webcam hand simulation; poke, wrist menu and dwell still need a tracked-input pass. |
| AI assistant | Planned: voice/text measurement entry for the tailor to confirm, and step help from the current cutting plan, through a proxy (no API key in the APK). |
| Tailor pilot | Fit, tracking, readability, comfort and fabric savings still need to be tested with real cloth and real cutting workflows. |

The overlay supports the tailor’s judgement; it does not replace checking measurements, fit, grain or alignment before cutting.

## Run the Editor preview

1. Open the project in **Unity 6000.6.9f1** and let Package Manager resolve dependencies.
2. Choose **ChalkLess → Buba Stand-In**. No headset or Play Mode is required.
3. Use **Back**, **Next**, or the arrow keys to walk through fold, measure, neckline, shoulder, sleeve, side seam and hem.

The stand-in uses a **180 × 90 cm** table and **150 × 80 cm** fabric. The default Buba draft is **105 × 70 cm** before seam allowances. For Android development, install **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK** for this Editor through Unity Hub.

## Test it in 5 minutes

For judges and testers. You need the official PICO Emulator 6.3 and [PICO CLI](https://www.npmjs.com/package/@picoxr/pico-cli). No Unity install and no headset.

1. Download `ChalkLess.apk` from the [latest release](https://github.com/Platinum04/chalkless-pico/releases/latest).
2. Start the emulator and install the app:
   ```powershell
   pico-cli emulator start
   pico-cli app install --replace ChalkLess.apk
   pico-cli app launch com.platinum04.chalkless
   ```
   Wait for the emulator to finish booting before you launch. The app opens on **Choose a garment** in front of a virtual table with fabric.
3. Walk the demo path with the keyboard (leave about a second between keys):
   - **Tab** moves the highlight on the panel. Tab to **Resume guide** and press **Enter**.
   - **Align the fabric:** press **C**, then **Enter** twice to mark the two near corners. Press **V** once you have checked the 10 cm square, then **L** to lock.
   - **Cutting guide:** the Buba pattern lies full size on the fabric. Look down to see it all. **Space** goes to the next step, **Backspace** goes back, **T** toggles stitch lines, **R** re-aligns.
4. Optional: try a hand pinch with the webcam hand simulation, as described below.

If keys do nothing, click the emulator window so ChalkLess has focus, or send them with adb as shown at the end of [Controls](#controls).

## Run in the PICO Emulator

Requires Unity 6000.6.9f1 with Android Build Support, and [PICO CLI](https://www.npmjs.com/package/@picoxr/pico-cli) with the official PICO Emulator 6.3.

```powershell
pico-cli emulator start
unity build --profile "Android™"
pico-cli app install --replace <path-to-apk>
pico-cli app launch com.platinum04.chalkless
```

There are no real tables in the emulator, so ChalkLess places a virtual table and fabric in front of you. Hands come from the emulator's webcam hand simulation; a controller is optional.

To use your hands in the emulator:
1. Switch the emulator to eye-hand input: `pico-cli emulator input mode eye_hand`.
2. Click the camera icon at the far right of the emulator's bottom toolbar to start webcam hand tracking.
3. Open **Hand Tracking Debug** from the emulator's settings and wait until your hand shows as **Normal** before you pinch. Good light and a hand well inside the webcam frame help; the emulator can lose a hand mid-test.

## Controls

Every command has a keyboard key, so a USB foot pedal that sends keys works too.

| Command | Keyboard / pedal | Hands |
| --- | --- | --- |
| Next step | Space or → | Pinch and hold, right hand; or poke Next |
| Back | Backspace or ← | Pinch and hold, left hand; or poke Back |
| Repeat step | P | Wrist menu |
| Toggle stitch lines | T | Wrist menu |
| Toggle labels | L | Wrist menu |
| Re-align fabric | R | Re-align button on the panel |
| Menu (pause) | M | Wrist menu |
| Hide all guidance | H | — |

**Hands-free options:**
- **Wrist menu:** turn your left palm up in front of you and a small menu appears above the wrist (Back, Repeat, Next, Stitches, Labels, Pause). Poke a button with your right index finger.
- **Poke:** press Back or Next on the guide panel with a fingertip.
- **Head dwell (opt-in):** switch on **Dwell** on the guide panel, then look at a button for 1.25 s.

During a cut step, every hand gesture (pinch, poke, wrist menu and dwell) is paused so the scissor hand never triggers a command. Use the keyboard or pedal there. In the emulator only the right-hand pinch is verified so far; the other hand inputs still need a tracked-hand test.

To send keys to ChalkLess in the emulator, close any PICO system panel first and check that ChalkLess has focus on display 0 (`adb shell dumpsys input` lists it under `FocusedWindows: displayId=0`). Then send one key at a time to that display, for example `adb shell input keyboard -d 0 keyevent KEYCODE_SPACE`. ChalkLess handles one command per frame, so leave about a second between keys.

## Run the tests

```powershell
unity test --mode EditMode
unity test --mode PlayMode
```

- **EditMode (183 tests):** drafting recipes, pattern marks, layout, fabric alignment and the garment catalogue. The 17 golden `DefaultDraftSnapshotTests` lock the owner's drafting formulas, so no change can silently alter a pattern.
- **PlayMode:** a Buba session regression covering the 10 cm test square, Lock gating, nudge invalidation and returning to the same step.

Emulator runs are recorded with logs and screenshots in [docs/ai-log.md](docs/ai-log.md).

## Project layout

| Path | What it holds |
| --- | --- |
| [Assets/ChalkLess/Core](Assets/ChalkLess/Core/) | Drafting, construction, layout and alignment maths, independent of Unity and XR |
| [Assets/ChalkLess/Scripts](Assets/ChalkLess/Scripts/) | The workspace, cutting guide panel, command input (keyboard, pinch, controller) and the hands-free wrist menu, poke and dwell in `UI/GuideHandsFree.cs` |
| [Assets/ChalkLess/View](Assets/ChalkLess/View/) | The Unity Editor stand-in |
| [Assets/ChalkLess/Scenes](Assets/ChalkLess/Scenes/) | `ChalkLess.unity`, the scene built for PICO |
| [Assets/ChalkLess/Tests](Assets/ChalkLess/Tests/) | EditMode tests, including the golden draft snapshots, and the Buba PlayMode regression |
| [Packages/manifest.json](Packages/manifest.json) | URP, OpenXR, the PICO OS 6 Unity SDK, AR Foundation, XR Interaction Toolkit and XR Hands |
| [docs](docs/) | The [AI log](docs/ai-log.md), [prompt log](docs/prompt-log.md), [devlog](docs/devlog/), phase plans and design notes |
| [PROGRESS.md](PROGRESS.md) | Implementation progress and remaining work |

## Roadmap

| Phase | Scope | State |
| --- | --- | --- |
| P0 | Audit of the Quest app | Done |
| P1 | PICO build running in the emulator | Done |
| P2 | Placement and alignment | Done |
| P3 | One command system with keyboard, pedal and hand input | Done; tracked-hand retest in progress |
| P4 | AI assistant: measurement entry for the tailor to confirm, and step help from the cutting plan, through a proxy | Next |
| P5 | Cloud Crystal panel styling, focus highlights, demo path | Planned |
| P6 | Release APK, demo video and submission | Planned |

Submissions close on 1 February 2027.

## Built with AI agents

The owner decides; the agents propose, implement and verify.

- **Claude Code** (Anthropic) and **OpenAI Codex**: planning, implementation, tests and emulator verification. Every commit an agent helped write carries a `Co-Authored-By` trailer.
- **PICO CLI** with its agent skills and the PICO Unity MCP tools: setup, builds, install, launch, logs, screenshots and emulator control.
- Shared rules for both agents are in [CLAUDE.md](CLAUDE.md) and [AGENTS.md](AGENTS.md). Each phase is logged in [docs/ai-log.md](docs/ai-log.md), and owner prompts in [docs/prompt-log.md](docs/prompt-log.md).
- Drafting formulas and pattern data belong to the owner. Golden snapshot tests keep the agents from changing them.

## License

ChalkLess Unity is licensed under the [MIT License](LICENSE). Copyright © 2026 Awodi Abdulmujeeb.
