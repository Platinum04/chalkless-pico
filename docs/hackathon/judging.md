# Judging criteria and how ChalkLess answers them

Hackathon: Build with AI – PICO Space Program. Deadline 2027-02-01, 21:00 GMT+1.
Entered: Unity Track, Best XR App Port, Best Use of Agentic Workflow, Best Use of Frontier Models.

## Criteria (25% each)

| Criterion | What judges look for | ChalkLess plan | Phase |
| --- | --- | --- | --- |
| **Innovation & Creativity** | Original idea; uses PICO spatial features: multi-window layouts, passthrough, hand and eye input, scene understanding | Real tailoring workflow (not a game) on real fabric through passthrough. Hands-first pinch and poke. Table found with PICO plane detection where available, virtual table fallback in the emulator. Measurement panel and cutting panel as separate spatial windows. Claude assistant for voice/text measurement entry and step help. | P2, P3, P4 |
| **Spatial Experience Design** | Intuitive navigation, clear onboarding, interactions that make sense in space | First-run onboarding with the "guidance only, check before cutting" notice. UI at the table edge or on the wrist, never head-locked. Large text, one highlighted piece at a time, explicit confirm. Two-corner alignment, mm nudge, Lock, 10 cm test square. | P2, P3, P5 |
| **Technical Implementation** | Reliable and performant on the PICO emulator; correct PICO SDK / Unity use; effective AI-assisted workflow and PICO CLI use | PICO OS 6 Unity SDK (`com.bytedance.pico.xr`, PXR_Loader). Golden tests keep patterns unchanged. Builds, installs, logs and screenshots through `pico-cli`. Agent workflow logged in `docs/ai-log.md`. No API key in the APK. | P1–P5 |
| **Polish & Presentation** | Visual cohesion, sound, UI/UX, submission materials; video shows real captured footage | One cohesive bright palette, click and confirm sounds, clean panels. Deterministic demo path. Video recorded from the real emulator only, under 3 minutes, explaining the agent workflow. | P5, P6 |

## Hard requirements checklist

- [ ] Installs and runs consistently in the official PICO Emulator, as shown in the video.
- [ ] Public PICO tools only.
- [ ] AI tools and models listed on Devpost; prompt logs available (`docs/ai-log.md`).
- [ ] Video explains how the AI agents were used to build the project.
- [ ] GitHub repo with license in About; APK as a GitHub release (unchanged until winners are announced); testing instructions.
- [ ] YouTube video under 3 minutes, emulator footage only, no AI-generated footage.
- [ ] Follows PICO Developer Terms and Content Guidelines.
