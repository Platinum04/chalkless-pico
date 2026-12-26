# ChalkLess: Cut right the first time

**A mixed-reality cutting guide for tailors. See the full-size sewing pattern on your fabric, then cut, without paper or chalk.**

A lot of tailors still draw every pattern by hand, then chalk it onto the cloth. A misplaced fold or a missed seam allowance can ruin the piece. ChalkLess drafts the pattern from the client's measurements, puts it on the cutting table at real size, and guides the cut one step at a time. The app guides. The tailor decides every cut.

This is the **PICO port** of ChalkLess, built for the PICO Space Program "Build with AI" competition (Unity track). It runs on PICO OS 6 in the official PICO Emulator 6.3. It has not been tested on a headset or used to cut real fabric yet.

| Choose a garment | Check what the assistant read | Cut one edge at a time |
| --- | --- | --- |
| ![Garment panel with eight styles in the PICO Emulator](docs/media/07-pico-emulator-garments.png) | ![Measurement form beside the assistant, with Fill form highlighted](docs/media/08-pico-emulator-assistant.png) | ![Full-size Buba pattern on the virtual fabric, with the neckline highlighted](docs/media/09-pico-emulator-buba-on-fabric.png) |

All three pictures are cropped captures from the PICO Emulator.

## What it does

1. **Pick a style and enter measurements.** Values are in centimetres. ChalkLess flags values outside the expected range and never changes one for you.
2. **Type them instead, if you like.** Write "neck 41, shoulder 47, top length 72" and the assistant suggests values. Nothing goes into the form until you press **Fill form**.
3. **Review the layout.** See the pieces on your fabric size. Turn, mirror or move them before you start.
4. **Line it up.** Mark two corners of the fabric, nudge by the millimetre, check the 10 cm square with your own tape, then lock.
5. **Follow the guide.** One step is highlighted at a time. Solid lines are cuts, dashed lines are stitches. Nothing moves on until you say so.
6. **Finish.** See the list of pieces and a suggested sewing order.

You can also ask the assistant about the step you are on. It answers from the current cutting plan. It never changes a measurement or a pattern line.

## The 16 styles

All 16 can be picked, measured and followed step by step in the app.

| West African | Dresses and skirts | Tailoring and trousers |
| --- | --- | --- |
| Buba | A-line dress | Suit |
| Agbada | Sheath dress | Blazer |
| Dashiki | Wrap dress | Ladies' corset |
| Long-sleeve kaftan | Maxi gown | Palazzo trousers |
| Short-sleeve kaftan | Wrap skirt | Joggers |
| Bubu gown | | |

**Buba is the reference draft.** Treat the other 15 as development drafts that still need a tailor's review, and sew a toile (a test garment in cheap cloth) before cutting good fabric.

## Test it in 5 minutes

For judges and testers. You need the official PICO Emulator 6.3 and [PICO CLI](https://www.npmjs.com/package/@picoxr/pico-cli). You don't need Unity or a headset.

1. Download `ChalkLess.apk` from the [latest release](https://github.com/Platinum04/chalkless-pico/releases/latest).
2. Start the emulator:
   ```powershell
   pico-cli emulator start
   ```
3. **Wait until the PICO home screen appears**, then install and open the app:
   ```powershell
   pico-cli app install --replace ChalkLess.apk
   pico-cli app launch com.platinum04.chalkless
   ```
   If the screen stays black, home was not ready. Close the app and launch it again.
4. Click the emulator window and use the keyboard. **Tab** moves the highlight, **Shift+Tab** moves it back, and **Enter** presses the highlighted button.

| Screen | What to do |
| --- | --- |
| Choose a garment | Press **Tab** to highlight **Buba**, then **Enter**. |
| Measurements | The form already has example values. Tab to **Preview pattern**, then **Enter**. |
| Review layout | Tab to **Start cutting**, then **Enter**. |
| Align the fabric | Press **C**, then **Enter** twice to mark the two corners. Press **V** to confirm the 10 cm square, then **L** to lock. |
| Cutting guide | Press **Space** for the next step and **Backspace** to go back. **T** turns the stitch lines off and on. Buba has seven steps. |

Look down to see the whole pattern on the table. After your first run, the garment screen also shows **Resume guide**, which takes you back to where you stopped.

The assistant is optional and needs an internet connection. If its panel says "Assistant not set up in this build", that APK was made without the setup file. Everything else still works.

## Controls

Every guide command has a key, so a USB foot pedal that sends keys should work too.

| Command | Keyboard or pedal | Hands |
| --- | --- | --- |
| Next step | Space or → | Pinch and hold with the right hand, poke **Next**, or wrist menu |
| Back | Backspace or ← | Pinch and hold with the left hand, poke **Back**, or wrist menu |
| Repeat step | P | Wrist menu |
| Stitch lines on or off | T | Wrist menu |
| Labels on or off | L | Wrist menu |
| Re-align fabric | R | **Re-align** on the panel |
| Pause menu | M | Wrist menu |
| Hide all guidance | H | None |

- **Wrist menu:** turn your left palm up and poke a button with your right index finger.
- **Head dwell:** turn on **Dwell** on the guide panel, then look at a button for 1.25 seconds.
- **While cutting:** hand gestures pause on every cut step, so your scissor hand can't skip one. Use the keyboard or a pedal there.

To try hands in the emulator, run `pico-cli emulator input mode eye_hand`, then click the camera icon at the right end of the bottom toolbar. Wait until **Hand Tracking Debug** shows your hand as **Normal** before you pinch.

<details>
<summary>Keys do nothing?</summary>

Close any PICO system panel and click the emulator window so ChalkLess has focus. You can also send keys with adb, for example:

```powershell
adb shell input keyboard -d 0 keyevent KEYCODE_SPACE
```

The emulator can run slowly on a busy computer. Leave about a second between keys and close other heavy apps.
</details>

## What works today

| Area | Status |
| --- | --- |
| PICO build | Works in PICO Emulator 6.3, on the PICO OS 6 Unity SDK and OpenXR. |
| Drafting and layout | Works for all 16 styles, with separate cut and stitch lines, fold and grain marks, and piece labels. Notches are on Buba, Agbada and Dashiki. |
| Alignment | Two-corner alignment, millimetre nudge, 10 cm square, Lock and Re-align work on the emulator's virtual table. |
| Keyboard | Checked in the emulator with Buba, from the garment screen to **Cutting complete**. |
| Hands | Right-hand pinch for Next is confirmed with the emulator's webcam hands. Left-hand pinch, poke, wrist menu and dwell are built but still need testing. |
| Assistant | Typed measurements and step help work. It runs on Llama 3.3 70B through Cloudflare Workers AI. Voice input is not built. |
| Drift warning | Works in the emulator. If the pattern moves more than 5 mm in the room after Lock, the cut line dims and Next stops until you re-align. It can't see the cloth itself slip, so press **R** if the fabric moves. |
| Panels | PICO's Cloud Crystal style, with 56 dp touch targets and a visible keyboard focus ring. |
| Headset, real fabric, working tailors | Not tested yet. |

Always check measurements, fit, grain and alignment yourself before cutting.

## Build it yourself

You need Unity 6000.6.9f1 with Android Build Support, including the SDK, NDK and OpenJDK.

```powershell
unity build --profile "Android™" -o ChalkLess.apk
pico-cli app install --replace ChalkLess.apk
pico-cli app launch com.platinum04.chalkless
```

The assistant is off in your own builds unless you deploy the [proxy](proxy/) and add `Assets/ChalkLess/Resources/ChalkLessAssistant.json` with its `url` and `token`. That file is ignored by git. The AI provider's key stays on the server and is never in the APK.

### Tests

```powershell
unity test --mode EditMode
unity test --mode PlayMode
```

On 26 December 2026, all 238 EditMode and 13 PlayMode tests passed. Snapshot tests cover the default draft of every style, so a pattern can't change without a test failing.

## How it was built with AI

Awodi Abdulmujeeb makes the decisions. The agents propose, write and check.

- **Claude Code** (Anthropic) and **OpenAI Codex** planned features, wrote code and tests, and checked their work in the emulator. Commits they helped write carry a `Co-Authored-By` line.
- **PICO CLI**, its agent skills and the PICO Unity MCP tools handled setup, installs, launches, logs and screenshots.
- **The drafting rules stay with the owner.** Snapshot tests catch any pattern change, and a new draft is only accepted with the owner's approval.

Read the [AI log](docs/ai-log.md) for what was done and how it was checked, the [prompt log](docs/prompt-log.md) for the owner's prompts, and [AGENTS.md](AGENTS.md) for the rules both agents follow.

## Project layout

| Path | What it holds |
| --- | --- |
| [Assets/ChalkLess/Core](Assets/ChalkLess/Core/) | Drafting, layout and alignment maths in plain C# |
| [Assets/ChalkLess/Scripts](Assets/ChalkLess/Scripts/) | The workspace, panels, input and assistant client |
| [Assets/ChalkLess/Tests](Assets/ChalkLess/Tests/) | EditMode and PlayMode tests, including the draft snapshots |
| [proxy](proxy/) | The small Cloudflare Worker between the app and the AI model |
| [docs](docs/) | Logs, plans, design notes and the [devlog](docs/devlog/) |

## Background

ChalkLess started as a [Lens for Snap Specs](https://github.com/Platinum04/chalkless-lens) on 17 November 2026, the day before the competition opened. We rebuilt it in Unity for Meta Quest from 19 November, and started the PICO port on 2 December. This repository keeps the Unity history from its first commit.

## Team

- Awodi Abdulmujeeb, Nigeria
- Abdulmaliq Jinad, Canada (team representative)

## License

ChalkLess is released under the [MIT License](LICENSE). Copyright © 2026 Awodi Abdulmujeeb.

Unity packages, the PICO SDK, the Unity XR Interaction Toolkit samples and TextMesh Pro keep their own licenses. The bundled Liberation Sans font uses the [SIL Open Font License](<Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt>).
