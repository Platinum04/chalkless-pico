# ChalkLess: mixed-reality pattern cutting for tailors (PICO port)

## Tagline
See the full-size sewing pattern on your fabric, then cut, without paper or chalk.

## Inspiration
Many tailors draft every pattern by hand. They measure the client, draw on paper, then chalk the shapes onto fabric. That takes hours per garment, and small drawing mistakes become cutting mistakes. ChalkLess keeps the tailor's skill and drafting rules and removes the paper and chalk.

## What it does
- The tailor enters a client's measurements (bust, waist, hip, shoulder, sleeve and so on) and picks a garment style.
- ChalkLess drafts the pattern pieces in millimetres from the tailor's own drafting rules.
- In mixed reality the full-size pattern lies on the cutting table. Cut lines, stitch lines, fold marks, grainlines and piece labels are drawn on the fabric.
- The tailor lines the pattern up with the fabric and checks the scale against a 10 cm test square with a real tape measure.
- Step-by-step cutting guidance highlights one piece at a time, for example "Cut 2 on fold, joins the back at the side seam". Nothing advances until the tailor confirms.
- A built-in AI assistant:
  - turns spoken or typed measurements ("bust 92, waist 76") into form entries for the tailor to confirm;
  - answers questions about the current step from the cutting plan.
  The AI never changes measurements or pattern geometry.

## How we built it
- Unity 6, URP and OpenXR, ported from our original Quest app to PICO OS 6 with the PICO Unity SDK. Tested in the official PICO Emulator.
- The drafting engine is pure C# and covered by golden tests. The port cannot silently change a pattern.
- The port was built with an agentic workflow: Claude Code with the PICO CLI and its knowledge server for setup, builds, emulator runs and debugging. A human owner approved each phase and keeps ownership of the tailoring rules.
- The Claude API powers the in-app assistant through a server-side proxy, so no API key ships in the APK.

## Challenges
- Accuracy: tracking can drift by millimetres, so the app has a two-corner alignment, mm nudges, a lock, a drift warning and a physical test square.
- Hands-busy use: the tailor holds scissors, so commands work by hand pinch, keyboard or foot pedal, and gesture input pauses while cutting.
- Porting from Meta-specific tooling to PICO and making every feature work in the emulator.

## Accomplishments
- Real drafting logic produces true-scale patterns in mixed reality.
- AI helps with data entry and guidance but never decides a cut.

## What's next
- Testing on PICO hardware with real fabric.
- More garment styles from tailors.
- 1:1 SVG/PDF export.
- Persistent anchors so the table is remembered between sessions.

## Built with
Unity, C#, URP, OpenXR, PICO Unity SDK (OS 6), PICO Emulator, PICO CLI, XR Hands, XR Interaction Toolkit, AR Foundation, Claude API, Claude Code (Claude Opus).

> Draft: update the style count, features and AI models to what actually ships before you submit.
