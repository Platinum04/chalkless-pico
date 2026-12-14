# P4 plan: AI assistant (Claude)

*Draft for owner approval, 2026-12-14. No code is written until the owner approves this plan.*

## What it is for

A tailor at the cutting table has fabric in front of them and tools in their hands. Typing ten measurements on a floating panel is slow, and a question like "which edge do I cut now?" means stopping work. The assistant helps with exactly two things:

1. **Measurement entry.** The tailor says or types the measurements in plain words, for example *"neck 40, shoulder 46, chest a hundred, top length 70…"*. Claude turns that into the garment's measurement fields. The values appear **in the form, highlighted, for the tailor to check and confirm.** Nothing is saved, and no pattern is drafted, until the tailor presses Preview. Values outside the garment's limits are flagged by the app's existing validation, never fixed.
2. **Step help.** On any cutting step, the tailor asks a question, for example *"Is the sleeve on the fold?"* or *"What do the green lines mean?"*. Claude answers **only from the current cutting plan**: garment, step name and instruction, pieces, fold and lay notes, line meanings and sewing order. If the plan doesn't contain the answer, Claude says so.

**What it never does** (from CLAUDE.md):
- Invent or change drafting formulas or pattern geometry.
- Change, auto-save or "correct" a measurement.
- Advance a step. The tailor decides every step and every cut.

Why it matters for judging:
- It is the app's frontier-model feature, so it counts for the **Best Use of Frontier Models** award.
- It counts towards **Innovation**: hands-busy input in mixed reality.
- It counts towards **Spatial Experience Design**: less typing in space.

## How it works

```
ChalkLess (PICO)  --HTTPS-->  owner's proxy (Cloudflare Worker)  --Anthropic SDK-->  Claude API
  no API key                    holds ANTHROPIC_API_KEY as a secret
```

**No API key in the APK.** The app calls a small proxy that the owner deploys and owns. The proxy:
- Accepts only the two request types below.
- Builds the Claude prompt itself, so the app cannot send an arbitrary prompt.
- Caps request size.
- Requires a shared app token and applies a simple rate limit, so a leaked URL cannot run up a bill.

### Provider decision (owner, 2026-12-14)

The owner has no paid Claude API access yet. So the proxy keeps the model provider swappable behind one small interface:
- **Now:** Cloudflare **Workers AI** on the free daily allowance (10,000 Neurons a day, no card). It uses an open model that supports JSON mode, `@cf/meta/llama-3.3-70b-instruct-fp8-fast`.
- **When Claude API credits arrive** (the owner is asking the organisers): a Claude provider using the official `@anthropic-ai/sdk`, with the settings below. Only the provider file and one config value change. The app, the routes and the checks stay the same.

Using Workers AI is an interim exception to CLAUDE.md's "Claude API" rule, approved by the owner. It is logged in docs/ai-log.md.

### Model and API settings (Claude provider)

- **Model:** `claude-opus-5-5` (the current default Claude model). This is the owner's choice; a cheaper model (Sonnet 5.5, Haiku 5.5) is possible but not the default.
- **Measurement parsing:**
  - **Structured outputs** (`output_config.format` with a JSON schema): one field per measurement name of the chosen garment, each a number in cm or `null` when not heard, plus a list of anything Claude was unsure about.
  - The app checks the JSON again before filling the form.
  - Effort `low`, `max_tokens` ~1,000.
- **Step help:** plain text answer, effort `low`, `max_tokens` ~1,000. The system prompt says:
  - Answer only from the supplied plan.
  - Two or three short sentences.
  - Never give a measurement or a cut that is not in the plan.
- **Refusal handling:** the server-side `fallbacks: "default"` option is on, and the proxy also checks `stop_reason` before reading the answer.
- **Proxy code:** TypeScript with the official Anthropic SDK (`@anthropic-ai/sdk`). Unity sends plain HTTPS (`UnityWebRequest`) to the proxy only.

### Requests between app and proxy

| Route | App sends | Proxy returns |
| --- | --- | --- |
| `POST /measurements` | garment name, its measurement names and limits, the tailor's words, unit (cm or in) | `{ values: { "Neck": 40, … }, unsure: ["Hip"] }` |
| `POST /step-help` | the current plan as text (garment, step, instruction, pieces, lay note, line legend, sewing order), the question | `{ answer: "…" }` |

## Input

- **Typed:** a text field on the measurements panel and on the guide panel, using the system keyboard. This works in the emulator.
- **Voice:**
  - Planned: speech-to-text, then the same text request.
  - Whether PICO OS 6 offers speech recognition to Unity apps, and how, is **not yet checked**. The PICO knowledge server was down today.
  - Voice is added only after confirming a public PICO or Android API. Until then the feature is text-first.
  - The microphone permission is requested only when the tailor taps the mic.

## Files (proposed)

| File | Change |
| --- | --- |
| `proxy/` (new folder) | Cloudflare Worker in TypeScript: two routes, prompt building, token check, rate limit, tests. Deployed by the owner under the owner's account. |
| `Assets/ChalkLess/Core/AssistantRequests.cs` (new) | Pure C#: builds the plan text for step help, and checks the returned measurement JSON against the garment's names and limits. EditMode tests. |
| `Assets/ChalkLess/Scripts/AssistantClient.cs` (new) | `UnityWebRequest` calls to the proxy, timeouts, offline handling. The proxy URL and app token come from a config asset that is not committed. |
| `WorkspaceSetupPanel.cs` | "Describe measurements" text field and the highlighted values to confirm. |
| `CuttingGuidePanel.cs` | "Ask about this step" field and the answer area. |
| `Tests/Editor/AssistantRequestsTests.cs` (new) | Parsing, limits, missing values, unit conversion and plan text. Golden tests stay untouched. |

## Needs the owner's decision

1. **Proxy host:** Cloudflare Worker (recommended: free tier, one file) or another host you prefer.
2. **Anthropic account:** the proxy needs a Claude API key in your account (console.anthropic.com), stored as a Worker secret. You create it; it never goes in the repo or the APK.
3. **Model:** keep `claude-opus-5-5`, or choose a cheaper model.
4. **Internet permission:** turning on Android Internet access in Player settings is a project-settings change, so it needs your approval.
5. **Voice:** text-first now, and voice only after a public PICO API is confirmed. Is that OK?

## Risks

- **No network in the emulator or at a demo venue.** Both features fail gracefully with "Assistant unavailable", and manual entry always works.
- **Misheard numbers:**
  - Every value is highlighted for confirmation.
  - Out-of-range values are flagged by the existing validation.
  - The tailor confirms before anything is drafted.
- **Prompt injection through the tailor's words:**
  - Claude only fills fields.
  - The app accepts numbers only for known field names.
  - Step help answers are display text only; they trigger no action.
- **Cost:** short requests at low effort. The proxy rate limit stops runaway use.

## Verification

- EditMode tests for request building and response checking.
- Proxy tests with a fake Claude response, plus one real call made by the owner.
- An emulator run with a typed measurement sentence and a step question, recorded with screenshots and logs.
- The golden draft tests must stay green.

## Commits (expected)

There will be about 6–8 small commits. Each one is tested:
- proxy skeleton
- proxy routes
- C# request building and tests
- client
- measurement UI
- step-help UI
- docs
