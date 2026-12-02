# Handoff to Codex — Quest 3S first device run (2026-11-26)

## State
- Quest 3S (serial 340YC10GB517HW) connected over USB, adb authorised.
- `ChalkLess > Quest Build 1/3` menus work; first APK installed and launched (`com.platinum04.chalkless`).
- Large set of uncommitted changes in the working tree (see `git status`), including new `QuestBuild.cs`, `HandPinchInput.cs`, Build Profiles.

## First-run bug (reported by user)
App launched to a blank/black view; a panel flashed and "went up"/away.

Causes found and fixed in code — **not yet compiled or tested on device**:
1. Panels were anchored to the Worktable root (y = 0, floor), so offsets like `(0, 0.40, 0.60)` put the setup panel at knee height and the cutting panel on the floor. Now anchored to a `Panels` child at tabletop height (`patternGuides.localPosition.y`). — `Assets/ChalkLess/Scripts/ChalkLessWorkspace.cs` `Start()`
2. XR Origin had `RequestedTrackingOriginMode = NotSpecified` and the table sat at a fixed world spot. Now forced to Floor, and `PlaceTableInFrontOfUser` moves the table 0.7 m in front of the head on startup.
3. No passthrough. `EnablePassthrough` adds `ARSession` + `ARCameraManager` and clears the camera to transparent black; `XRProjectSetup.AndroidOnlyFeatures` now also enables `ARSessionFeature` and `ARCameraFeature` (Meta OpenXR).

## Next steps
1. Let Unity recompile; fix any compile errors.
2. `ChalkLess > Quest Build 3 - Build And Run On Headset`; verify: passthrough room visible, table ~arm's length ahead, setup panel above far edge, pinch/controller input works.
3. If still black: check URP asset/renderer keeps alpha (HDR off already; post-processing off on the XR camera) and that the Meta "Camera (Passthrough)" feature is enabled in OpenXR Android settings.
4. Logs: `adb logcat -s Unity` (filter out `[XR]` noise). Known harmless: `AssetPackManager ClassNotFoundException`.
5. Then commit in logical chunks (no AI co-authors per AGENTS.md).

## Remaining roadmap (from PROGRESS.md)
- Anchor the virtual table to the real table (calibration / true-scale check with a tape measure).
- Notches and piece labels on patterns; real recipes for sample-only styles.
- Interactive 3D scene; onboarding; undo / session resume.
- Core tests for PatternLayout, PatternMarks, ClientProfiles; performance pass on device.
