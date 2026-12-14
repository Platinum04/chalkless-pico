# Devlog: The first real pinch on PICO

*14 December 2026 · ChalkLess PICO port · Awodi Abdulmujeeb, with Claude Code*

ChalkLess puts a full-size sewing pattern on the fabric on a tailor's table and guides the cut one edge at a time. The tailor's eyes stay on the cloth and the hands stay on the tools. So the app has to be driven without a controller: a pinch, a poke, a foot pedal.

Today a hand pinch drove the app in the PICO Emulator for the first time, and the log shows it.

![ChalkLess on the Measure step in the PICO Emulator, after a right-hand pinch](../media/06-pico-emulator-guide-after-pinch.png)

## Where the port stands

ChalkLess started on Meta Quest. The PICO port runs on the PICO OS 6 Unity SDK with OpenXR, in the official PICO Emulator 6.3:

- **P1:** the Android build installs, launches and renders in the emulator.
- **P2:** a virtual table and fabric when no real table is found, two-corner alignment, mm nudge, Lock, Re-align and a 10 cm test square.
- **P3:** one command system (Next, Back, Repeat, Re-align, Menu and more) shared by keyboard, foot pedal, hand pinch, fingertip poke, a wrist menu and head dwell.

## Bug 1: the keyboard that stopped working

The day before, keys sent to the emulator stopped reaching ChalkLess. They opened PICO's notification centre and Wi-Fi settings instead. It looked like an app bug, and the keyboard and pedal fallback is a hard requirement.

It wasn't the app. With Claude Code we checked which window had input focus (`adb shell dumpsys input`). A PICO system panel had been holding it. Once ChalkLess had focus on display 0, every key worked.

Two more problems were in our test scripts, not the app:

- The replay scripts had Windows line endings, so they stopped on the first line on the device.
- The emulator ran at 2–17 frames per second, and ChalkLess handles one command per frame on purpose. Keys sent 0.3 s apart got lost; at 1.2 s apart, a full Buba run went from garment choice to "Cutting complete".

The README now explains how to send keys.

## Bug 2: "did the pinch work?"

The first webcam hand test was inconclusive. The device log wrapped and lost most of the run, and the screen ended on the same step it started on: either nothing happened, or Next and then Back did.

So instead of guessing, we added a temporary trace. ChalkLess logged every change in hand tracking, every gesture with the file and line it came from, and every step change. We also enlarged the log buffer and streamed it to a file. Then we ran the test again:

```
18:52:30  ChalkLessTrace hands tracked=True, step=0
18:52:40  ChalkLessTrace gesture Next from HandPinchInput:52: step 0 -> 1
18:52:47  ChalkLessTrace hands tracked=False, step=1
```

A right-hand pinch, from the webcam, through PICO's hand tracking, into ChalkLess's command system. Fold moved to Measure.

## What is not proven yet

- **Left-hand pinch for Back:** the emulator lost the hand before the left-hand attempt, so nothing reached the app. We retest next.
- **Wrist menu, fingertip poke and head dwell:** still untested with tracked hands.
- **Real headsets:** all of this is in the emulator with simulated hands and passthrough. None of it is validated on a real headset or real cloth yet.

## How it was built

The owner decides; the agents propose, implement and verify. Claude Code reinstalled `pico-cli`, read the device logs, wrote the trace, ran 183 EditMode tests, built the APK with the Unity CLI and installed it with `pico-cli`. It also turned on the emulator's webcam hand tracking. Every step is in [the AI log](../ai-log.md).

Next: the left hand, the wrist menu, then the AI assistant for measurement entry.

#PICOSpaceProgram
