# ChalkLess: Mixed-Reality Pattern Cutting for Tailors

Tagline: See the full-size sewing pattern on your fabric, then cut, without paper or chalk.

## Inspiration
A lot of tailors still draft every pattern by hand. They take the client's measurements, draw the pieces on paper, then chalk them onto the cloth. One garment can take hours before the first cut, and a small slip with the chalk turns into a cut you can't take back.

We wanted to keep the part that matters, the tailor's skill and their drafting rules, and take the paper and chalk out of the job. ChalkLess puts the full-size pattern straight onto the fabric on your cutting table and walks you through the cut one edge at a time.

## What it does
- You pick a style and enter the client's measurements in centimetres. ChalkLess checks them and flags anything that doesn't add up. It never quietly "fixes" a number.
- It drafts the pieces at real size. Solid lines are cuts, dashed lines are stitch lines, and fold marks and grainline arrows sit on the piece where you need them.
- You line the pattern up with the cloth by marking two corners, nudge it a millimetre at a time if needed, check it against a 10 cm test square with your own tape, then lock it.
- If the pattern moves after you lock it, the guide stops, tells you how far it moved, and won't go on until you line it up again.
- The guide shows one piece and one edge at a time. Nothing moves on until you say so.
- Your hands are busy with scissors, so every command works from the keyboard or a foot pedal, a hand pinch, a fingertip poke, a wrist menu or head dwell. Hand gestures pause while you cut so a stray pinch can't skip a step.
- A small assistant can fill in the measurement form from typed text ("neck 41, shoulder 47, top length 72") for you to confirm, and answer questions about the step you're on. It only reads the current cutting plan. It never changes a measurement or a line.

The app ships with 16 styles, led by West African garments: Buba, Agbada, Dashiki, kaftans and the Bubu gown, plus trousers, dresses, a suit, a blazer, a corset and a wrap skirt. Buba is our reference draft. The other 15 work from start to finish in the app, but a tailor still needs to check them before anyone cuts good fabric.

## What we added for PICO
ChalkLess started as a Lens for Snap Specs. We rebuilt it in Unity for Meta Quest, then ported it to PICO. For PICO we:
- moved it to PICO OS 6 and took out every Meta package
- rebuilt the panels in PICO's Cloud Crystal style
- added two-corner alignment, the 10 cm test square, Lock and the drift warning
- put every guide command on the keyboard, a foot pedal, hand gestures, a wrist menu and head dwell
- added the measurement and step assistant

## How we built it
- It runs on Unity 6 with URP, OpenXR and the PICO Unity SDK. We build and test it in the official PICO Emulator. We haven't had a headset to try it on yet.
- The drafting engine is plain C# with golden tests for every style, so the port can't change a pattern without us noticing.
- We built it with two coding agents, Claude Code (Claude Opus) and OpenAI Codex, working with the PICO CLI, its agent skills, the PICO knowledge server and the PICO Unity MCP tools. The agents planned, wrote code, built the APK, installed it in the emulator, read the logs and took screenshots. We approved every phase and kept the tailoring rules in our own hands. Every prompt is in `docs/prompt-log.md` and every phase in `docs/ai-log.md`.
- The panels follow PICO's Cloud Crystal design language: see-through glass panels that let the room show through, PICO's type scale, 32 dp corners and 56 dp touch targets. Tests check that text stays readable over both bright and dark rooms.
- The assistant talks to a small Cloudflare Worker we wrote, so no API key ever goes into the APK. It runs on Llama 3.3 70B through Workers AI for now while we move it to Claude.

## Challenges we ran into
- **Accuracy.** Tracking drifts, and on fabric a few millimetres matter. That's why there's two-corner alignment, millimetre nudges, a lock, a drift warning and a test square you check with a real tape.
- **Busy hands.** A tailor holding shears can't tap a panel. Getting every command onto a pedal, a key, a pinch or a glance, and making sure gestures can't fire mid-cut, took a lot of iteration.
- **No headset.** Every feature had to work in the emulator: a virtual table when there's no real one, webcam hand tracking, and a keyboard path for everything. Some of it, like getting taps through to Unity UI, we only worked out with help from other builders on the PICO Discord.

## Accomplishments that we're proud of
- True-scale patterns from real drafting logic, lined up on fabric in mixed reality.
- A webcam-tracked pinch in the PICO Emulator moving the cutting guide to the next step, with no controller.
- AI that helps with typing and questions but never decides a cut.
- Panels that look at home on PICO OS 6, with every button easy to hit by hand.

## What we learned
Porting is mostly about input. Drawing the pattern was the easy part. Making it usable with scissors in your hand, on a device you don't physically have, was the real work.

## What's next for ChalkLess
- Have working tailors check the drafts for the newer styles.
- Test on PICO hardware with real fabric.
- Remember the table between sessions with spatial anchors.
- Print-ready 1:1 PDF export for tailors who still want paper.

## Track and awards
Unity track, Emulator Project. We'd like to be considered for the Honorable Mentions, Best XR Productivity & Tools Port, Best Use of Agentic Workflow, Best Use of Frontier Models and Most Viral on Social.

## Team
- Abdulmaliq Jinad, Canada (team representative)
- Awodi Abdulmujeeb, Nigeria
