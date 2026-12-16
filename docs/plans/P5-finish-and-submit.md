# P5 plan: finish ChalkLess, then submit

Written 2026-12-16. Deadline 2027-02-01, 21:00 GMT+1. We aim to submit by 2027-01-30 and keep two days spare.

The rule for this phase: finish and polish the app first. The APK release and the video come last, once nothing is moving.

## Where we really are

- The core flow works end to end in the PICO Emulator: measurements, pattern preview, layout review, two-corner alignment, Lock, then the cutting guide one step at a time.
- All 16 styles already have recipes and can be picked in the app. The README still says only Buba works, so it is out of date.
- Buba is the reference draft. The other 15 are marked in code as development patterns ("sew a toile first").
- Agbada and Dashiki share one simple tunic draft. Agbada is two fronts, two backs and four rectangular wings. Dashiki has a centre seam front and back. Neither looks like what a Nigerian tailor would actually cut, so a judge who knows the garments would notice.
- A drift monitor exists in code, but the emulator has no tracked pose to compare against, so after Lock the guide always says "Alignment unverified".
- Fold, grain, piece and notch marks exist. Notches are only drafted for Buba.
- The assistant runs through our Cloudflare proxy on Workers AI (Llama 3.3 70B) for now. Claude takes over when API credits arrive.
- The Devpost description draft says the assistant uses the Claude API and that the app has a drift warning. Both need to be true, or reworded, before we publish.

## The five demo styles

| Style | Why it is in the video | Work needed |
| --- | --- | --- |
| Buba | Reference draft, already walked in the emulator | Notch and label check only |
| Agbada | The showpiece: big, ceremonial, hard to cut by hand | New draft |
| Dashiki | Instantly recognisable, simple to follow on camera | New draft |
| Long-sleeve kaftan | Shows placket, slit and separate sleeve lays | Review draft, add notches |
| Bubu gown | Women's style, batwing sleeves cut in one with the body | Review draft, add notches |

All five are West African styles, which is our story: a real tool for tailors, not another game.

### How the new drafts get their numbers

The owner has asked me to use standard measurements and refine them. My first search found no published standard chart for agbada or dashiki, so I will build the drafts from these:

1. Standard adult body measurement tables (ISO 8559 sizing and common men's and women's size charts) for the default client and the min and max limits.
2. How these garments are traditionally cut, from tailoring guides and pattern references I can cite. For example, an agbada is usually one wide panel folded at the shoulder, about wrist to wrist wide and ankle long, with a neck opening, a front pocket and an embroidery panel. A dashiki is usually cut on the fold with a fitted V or round neck, a yoke and short kimono sleeves.
3. Plain ease values for loose garments, written down with their source.

Every ratio and ease value goes in a data table (not hidden in code) with `needsTailorReview: true`. The app keeps showing "Development pattern, sew a toile first" on these styles. I will list each value and its source in `docs/plans/style-drafts.md` so the owner can check it like a tailor would.

### Golden tests

Every style has a golden snapshot. Buba's will not change. Agbada and Dashiki snapshots will change because the drafts change. I will show the owner the before and after preview images, and only re-record those two snapshots once the owner approves. Kaftan and Bubu snapshots change only if notches are added, with the same approval step.

## Work order

### Week 1 (Dec 16 to 22)
1. **Devpost.** The owner joins the hackathon on Devpost and creates the project. Account sign-up and accepting the rules are the owner's to do. I write the page text in a human voice, honest about what works today, and fill it in as a draft with the owner's go-ahead. Nothing is submitted until the video and APK exist. Edits stay open until the deadline.
2. **Walk fixes.** Disabled buttons that look clickable, "Alignment unverified" straight after Lock, and the corner hint that only mentions arrows and Enter.
3. **README, first pass.** Rewrite it so it matches the app today: all 16 styles, PICO build, alignment, commands, assistant. Short, plain, no em dashes. Screenshots from the emulator only.
4. **Research** for Agbada and Dashiki, written up in `style-drafts.md` for the owner to approve before any code changes.

### Week 2 (Dec 23 to 29)
5. Agbada and Dashiki redrafted from the approved numbers, with notches and piece labels.
6. Kaftan and Bubu reviewed, notches added.
7. Each of the five walked in the emulator from measurements to the last cut, with screenshots.

### Week 3 (Dec 30 to Jan 5)
8. **Drift warning that means something.** In the emulator, use the virtual table as the reference so the status reads OK or Re-align instead of Unverified. Where PICO planes or anchors are available, compare against them. I will check the PICO docs before using any API.
9. **Notches and piece labels** for every demo style, flat on the piece and readable from standing height.

### Week 4 (Jan 6 to 12)
10. **Cloud Crystal restyle.** Move the panels from the old Meta Horizon look to PICO OS 6 glass, keeping one token set. I look up the official guidelines first. Right now the PICO knowledge server is failing to connect, so that needs fixing before this week.
11. **Sound and first run.** Click and confirm sounds, plus a short first-run screen with the "guidance only, check before cutting" notice.

### Week 5 (Jan 13 to 19)
12. **Assistant on camera.** Typed measurement entry ("chest 104, length 140") filled into the form for the tailor to confirm, and step help from the cutting plan. Switch the proxy to Claude if credits have arrived, so we can honestly enter Best Use of Frontier Models. Voice input needs whisper.unity, which is a new package and needs the owner's OK.
13. Full rehearsal of the five-style demo path in the emulator. Fix anything that breaks.

### Week 6 (Jan 20 to 26): freeze
14. Code freeze. Performance check, EditMode and PlayMode tests, golden tests.
15. Final README, LICENSE in the GitHub About box, testing steps.
16. APK as a GitHub release, left unchanged until winners are announced.
17. Video under 3 minutes, emulator footage only, showing how Claude Code, Codex and the PICO CLI built it.

### Jan 27 to 30
18. Devpost page final pass, submit, then check that every link works logged out.

## What wins points

- **Judging (25% each):** a real tool on real fabric (innovation), glass panels and clear one-step-at-a-time guidance (spatial design), tests and a clean PICO SDK build in the emulator (technical), and a tight video (polish).
- **Bonus awards:** Best XR App Port (Quest to PICO, history kept in the repo), Best Use of Agentic Workflow (`docs/ai-log.md` and `docs/prompt-log.md`), Best Use of Frontier Models (needs Claude live in the assistant).
- **Portal leaderboard:** one commit per finished task, a devlog or short post when each style lands, and helpful Discord answers.

## Risks

- **Drafts a real tailor would reject.** Mitigation: cite sources, flag for review, and the owner checks them before code changes.
- **PICO knowledge server is down.** The restyle and plane work need it. I'll fix or reconnect it in week 1.
- **No Claude credits.** We keep Workers AI and do not claim Claude in the app.
- **In the emulator, cut steps only advance by keyboard, foot pedal or controller A.** That is fine for the video, since the emulator keyboard works. I'll still ask the PICO team about injecting controller buttons.

## What the owner decides

- Approve this plan.
- Approve the measurement table for Agbada and Dashiki before redrafting.
- Approve the re-recorded golden snapshots.
- Do the Devpost sign-up and accept the rules.
- OK or not for whisper.unity (voice input).
