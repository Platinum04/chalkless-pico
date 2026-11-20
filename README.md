# ChalkLess

**From body measurements to cutting guides on fabric.**

ChalkLess is a Unity mixed-reality tailoring prototype. The goal is to let a tailor see a garment pattern at real scale on their own worktable and work through it one cut at a time. The first garment is Buba, and the first headset target is Meta Quest 3.

## Try the Buba preview

1. Open this project in **Unity 6000.6.9f1** with URP and let Package Manager resolve the dependencies.
2. In the Editor, choose **ChalkLess → Buba Stand-In**. No headset or Play Mode is required.
3. Use **Back**, **Next**, or the arrow keys to step through fold, measure, neckline, shoulder, sleeve, side seam, and hem. Solid lines show where to cut; dashed lines show where to stitch on the active cut step.

The preview draws the default lay against a 180 × 90 cm table and 150 × 80 cm fabric. The default Buba draft is 105 × 70 cm before allowances, with separate front and back folds.

## What’s built and what’s next

| Available in this repo | Planned |
| --- | --- |
| Pure C# Buba drafting, sleeve matching, and seam allowances | A full 3D stand-in scene and additional garment recipes |
| Separate cut and stitch paths, joined seams, and fold clipping | Quest 3 passthrough, table placement, and hand/controller input |
| Seven-step Unity Editor preview | On-headset fit and usability testing, followed by Android XR exploration |

The Editor preview is not a shipping headset build. Verify fit, measurements, and alignment before cutting real fabric.

## Project layout

- [Core](Assets/ChalkLess/Core/) — drafting and construction math in centimetres, with no Unity or XR dependencies.
- [View](Assets/ChalkLess/View/) — Unity Editor preview.
- [Package manifest](Packages/manifest.json) — URP and declared Quest/XR dependencies. For Android builds, install Unity’s Android Build Support, SDK & NDK Tools, and OpenJDK through Unity Hub.
- [Development notes](PROGRESS.md) — progress, source parity, and remaining work.
