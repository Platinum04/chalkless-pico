# ChalkLess · Portfolio notes

> Early snapshot, kept as a record. It predates the AI assistant, the glass panels and the newer tests. See the main README and `docs/ai-log.md` for the current state.

ChalkLess is a mixed-reality tailoring workspace for PICO OS 6. A tailor chooses a garment, enters measurements, and reviews a full-scale cutting pattern aligned to fabric. The guide highlights the current operation and waits for the tailor to advance.

## Architecture and technology

The Android app runs from `Assets/ChalkLess/Scenes/ChalkLess.unity`. The repository also contains an imported XR Interaction Toolkit sample scene. The C# core handles measurement validation, drafting, layout, and fabric alignment. Pattern geometry is represented in fabric-space millimetres and converted to Unity metres for rendering. `ChalkLessWorkspace` coordinates the session, world-space panels, rendered pattern, and shared cutting-guide commands.

The project uses Unity 6000.6.9f1, URP, the PICO Unity SDK, XR Interaction Toolkit, XR Hands, AR Foundation, and the Input System. The PICO port uses Android IL2CPP.

## Implemented and verified

- Garment selection, measurement entry, generated layouts, and cut, stitch, fold, grain, and marking guides.
- Two-corner fabric alignment, millimetre nudging, a 10 cm scale check, alignment lock, and re-alignment. The emulator uses a virtual table and simulated passthrough.
- The Buba keyboard workflow was verified through completion in the official PICO Emulator. A separate webcam-tracked right-hand pinch advanced from Fold to Measure once. Poke, wrist menu, and head dwell are implemented and still need tracked-input validation.
- The prior verification run passed 183 EditMode tests, including the golden drafting snapshots, plus the Buba Play Mode regression. Physical-headset validation and physical fabric accuracy remain open. The planned AI assistant is pending.

## Capture provenance

The files named `pico-emulator` are native 2160 × 2158 PNGs from earlier official PICO Emulator sessions. The re-alignment image shows the calibration controls and the 10 cm scale-check prompt. The pinch image shows the resulting Measure step. It records the result of the gesture, which was verified in the runtime trace. No physical headset was used.

The files named `unity-play-mode` are 1920 × 1080 frames from the Unity Editor Game View in desktop mode. The four frames show the garment library, Buba measurement form, generated pattern layout, and the Neckline step with its active cut highlighted. Game View chrome and debug overlays are outside the captured frames.

| Image | Source |
|---|---|
| [Garment library](01-unity-play-mode-garment-library.png) | Unity Editor Play Mode |
| [Buba measurements](02-unity-play-mode-buba-measurements.png) | Unity Editor Play Mode |
| [Buba pattern layout](03-unity-play-mode-buba-pattern-layout.png) | Unity Editor Play Mode |
| [Neckline cutting guide](04-unity-play-mode-buba-cutting-guide.png) | Unity Editor Play Mode |
| [Fabric re-alignment](05-pico-emulator-fabric-realignment.png) | Official PICO Emulator |
| [Guide after right-hand pinch](06-pico-emulator-guide-after-pinch.png) | Official PICO Emulator |
