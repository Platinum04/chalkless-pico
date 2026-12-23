# Demo video: what to record and how

Draft for the owner to edit. Target 2:40, hard limit 3:00. Real PICO Emulator footage only, no AI-generated footage, no copyrighted music.

## What to record

| Time | On screen | Voice-over |
| --- | --- | --- |
| 0:00 to 0:15 | Finished pattern lying on the fabric, one edge highlighted | "Tailors still draw every pattern on paper, then chalk it onto the cloth. One slip becomes a cut you can't take back. ChalkLess puts the full-size pattern straight onto your fabric." |
| 0:15 to 0:35 | Garment panel, Tab across a few styles, open Buba | "This is ChalkLess on PICO OS 6. There are sixteen styles, led by West African garments. Today we're making a Buba." |
| 0:35 to 0:55 | Change one measurement, then ask the assistant to fill in a few | "I enter my client's measurements. I can also just type them, and the assistant fills in the form. I check every number. It never changes one by itself." |
| 0:55 to 1:15 | Preview pattern, then the layout on the fabric | "The pieces are drafted at real size and checked against the cloth I have." |
| 1:15 to 1:35 | Mark two corners, show the 10 cm square, Lock | "I mark two corners of the fabric, check this ten centimetre square with my own tape, and lock it." |
| 1:35 to 2:05 | Guide steps: Neckline, Sleeve, Side seam, Hem. Turn stitch lines off and on once | "The guide shows one cut at a time. Solid means cut, dashed means stitch. My hands are on the scissors, so a key or foot pedal moves me on. Nothing advances until I say so." |
| 2:05 to 2:35 | AI build section: terminal with a pico-cli command, tests passing, the AI log, then the app again | "I built this with two AI agents, Claude Code and OpenAI Codex. They wrote code, built the app, ran it in the emulator with the PICO CLI, and checked their own screenshots. I made the decisions, and the drafting rules are protected by tests. Every step is in a public log." |
| 2:35 to 2:45 | Cutting complete screen, then the name and repo link | "ChalkLess. The app guides. The tailor decides every cut." |

## How to record

1. **Prepare.** Use the final APK. Close everything except the emulator and the recorder. Turn on Do not disturb. Relaunch ChalkLess and check no PICO system menu is open.
2. **Rehearse once** without recording.
3. **Record one clip per row**, not one long take. Leave two seconds still at the start and end. Two good takes of each.
4. **Check each clip** straight away: smooth, readable, no personal information or notifications.
5. **Record the voice after**, in a quiet room, phone close to your mouth. One audio file per row.
6. **Edit:** put clips in order, lay the voice on top, cut the waiting, add captions. Speeding up waits is fine if the caption says so.
7. **Export** at 1080p, under 3:00, and watch it once from start to end.
8. **Upload to YouTube as Public**, open the link logged out, then add it to Devpost.

## Which recorder

Record the emulator window with ffmpeg, which is already installed. It films only that window, so notifications and other apps stay out. Do not use `pico-cli capture record` for the video.

- Close Spotify, TunnelBear, Chrome and Unity first. The emulator ran at 12 to 17 frames a second with about 1 GB of memory free.
- Make the emulator window as large as possible. The test recording was only 800 x 838.
- Check that ChalkLess has focus, not the PICO launcher.

## Say it honestly

- Say it runs in the PICO Emulator. Never suggest it was tested on a headset or that it cut real fabric.
- The assistant inside the app runs on Llama 3.3 for now, not Claude. Update the script if that changes.
- Keep Meta Quest and other company logos out of the footage.
