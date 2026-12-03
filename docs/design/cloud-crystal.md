# Cloud Crystal for ChalkLess

Design reference · 3 December 2026 · Unity XR Mode, URP, PICO OS 6. The tailor should be able to read the next action at the table edge while keeping the whole cutting area visible.

## Official guidance

PICO's system windows use a different sizing model from a physical sewing pattern. Panel designs use dp, text uses sp, and the system maps panel dimensions to angular dmm. Moving a system window can preserve its apparent size. The working surface, fabric and calibration marks in ChalkLess must retain physical scale. [PICO units](https://developer.picoxr.com/document/spatial-design/unit/)

| Topic | Official guidance and scope |
|---|---|
| Panel material | Cloud Crystal adapts to ambient light while keeping content legible. The native theme assigns MaterialRegular to base surfaces and toolbars, MaterialThick to large floating sheets, dialogs and menus, and MaterialThickest to small floating containers. The 6.3 guide describes a simple white system layer and an integrated menu effect. Universal opacity, blur radius, refraction and tint values for a Unity panel are **not documented** in the reviewed sources. [Design](https://developer.picoxr.com/design/) · [6.3 theme][theme] |
| Depth | Keep related content near the panel plane and at similar depths to limit refocusing. The native planar container has 640 dp of content depth. That is a clipping extent. A numeric elevation ladder or shadow offset for controls is **not documented**. [Window](https://developer.picoxr.com/document/spatial-design/window/) |
| Shape and spacing | System windows have 32 dp corners. Buttons are fully rounded and come in four size classes. Design for a 56 × 56 dp interactive hotspot. Adjacent windows default to 56 dp separation. A universal card radius, padding and spacing grid for XR panels is **not documented** in the reviewed guidance. [Window](https://developer.picoxr.com/document/spatial-design/window/) · [Button](https://developer.picoxr.com/document/spatial-design/button/) · [Unit](https://developer.picoxr.com/document/spatial-design/unit/) |
| Distance and dimensions | The native planar window initially sits 1.75 m in front of the wearer. Its default face is 1280 × 720 dp, with recommended bounds of 320 × 180 through 2700 × 1800 dp. Fit the window to its contents. A physical distance or size for a fixed tabletop tool panel is **not documented**. [Window](https://developer.picoxr.com/document/spatial-design/window/) |
| Typography | Prefer PICO Sans or an open-counter sans serif. The recommended minimum is 12 sp. Smaller text is reserved for tested, non-interactive secondary information. Examples below are size/line height in sp: Headline/Large 24/30 Bold, Title/Large 20/26 Semibold, Label/Large 14/18 Semibold, Body/Large 16/20 Medium or 16/24 multiline, Body/Small 12/16 Medium. For CJK body text at 17 sp and below prefer Medium to avoid closing strokes. [6.3 typesetting][type] · [PICO fonts][font] |
| Light and dark rooms | Use foreground blending and test coloured text over the material in different environments. For complex VST backgrounds, consider larger or heavier text and a coloured backing or blur. Reserve Accent for small important areas and ensure On Accent remains readable. A normative numerical bright/dark contrast ratio, luminance trigger or universal hex palette for XR is **not documented** here. [Design](https://developer.picoxr.com/design/) · [Typesetting][type] · [Theme][theme] |
| Hand, eye and focus | Gaze, a near finger or a ray can highlight a target. Pinch or tap confirms. Buttons have normal, hover, pressed and disabled states. Change the background on hover and press, grey disabled controls and suppress activation. Precise gaze-focus ring width, dwell delay and hover scale are **not documented** here. [Interaction](https://developer.picoxr.com/design/) · [General events][events] · [Button](https://developer.picoxr.com/document/spatial-design/button/) |
| Motion | Use motion to explain a state change. Small feedback should take under 300 ms. Large structural transitions can take 300–800 ms with gentler easing. Minimise depth travel and peripheral motion. [6.3 animation effects][motion] |

## Mapping to ChalkLess

The left column records current values. The right column proposes a migration for [ChalkLessTheme](../../Assets/ChalkLess/Scripts/UI/ChalkLessTheme.cs), [SpatialUI](../../Assets/ChalkLess/Scripts/UI/SpatialUI.cs) and [SpatialButtonFeedback](../../Assets/ChalkLess/Scripts/UI/SpatialButtonFeedback.cs). Review screenshots at the working distance before assigning replacement Unity values.

| Current token or behaviour | Proposed use |
|---|---|
| Surface #19212B at .98 alpha, SurfaceStroke #64758A at .70 | Give the table-edge panel a Regular-style backing with a quiet edge. Provide light-room and dark-room previews. Increase backing opacity wherever labels lose contrast. |
| SurfaceRaised #303C4B, SurfaceRaisedHover #405167, SurfaceSunken #141B24 | Use distinct resting, targeted and pressed fills. Reserve the denser backing for a sheet or a warning over other content. Keep the desktop sidebar readable independently. |
| Primary #0064E0, PrimaryHover #1A7CF5, PrimaryPressed #0050B4 | Replace the fixed Meta-blue ramp with one ChalkLess accent and an explicit readable on-accent foreground. Use one primary action per area, e.g. Lock. |
| TextPrimary #F5F6F7, TextSecondary #B9C6D5, TextDisabled white at .32 | Choose foregrounds against the composited panel in both room conditions. Keep an unavailable action visibly disabled. Never dim essential instructions to the disabled level. |
| Positive #31A24C, Warning #F7B928, WarningSurface #3A2F12 at .95, Critical #F0284A | Preserve success, caution, warning backing and error roles. Pair colour with text such as “Alignment locked” or “Check alignment”. |
| CanvasScale .001, PanelRadius 24, CardRadius 14, Padding 24, Gap 8 | Keep physical canvas units. Use the 32 dp window silhouette as a visual reference. Tune the card radius, padding and gaps together at actual viewing distance. No direct dp-to-mm substitution. |
| ButtonHeight 48, CompactButtonHeight 40 | Retain pill geometry and assess visible and hit rectangles separately against the angular target. Enlarge or reflow cramped rows so adjacent hit areas do not overlap. Include the setup panel’s additional .84 headset scale. |
| Overline 12, Caption 14, Body 17, Label 17, Title 26 | Map overline to Label/Medium, caption to Body/Small, body to Body/Large, action label to Label/Large and panel title to Headline/Large. Measure rendered glyph height, wrapping and clipping at the near and far working positions. TMP fontSize is not sp. |
| SpatialUI.Font, bold button labels | Assess PICO Sans for English labels and actual client names. Keep the existing ChalkLessFont → TMP default → LiberationSans fallback until glyph coverage and licensed PICO-only distribution are checked. Prefer a real Semibold face for labels. [Font terms][font] |
| Primary, Secondary, Ghost | Primary commits the current choice. Secondary is for adjustments. Ghost is borderless for infrequent actions such as Back. Replace hard-coded ghost hover/press white overlays (.08/.04) with tested state fills. Retain a clear keyboard focus indicator and stable hit rectangle during feedback. |
| Fade .18 s, HoverScale 1.03, pressed scale .98 | Keep short feedback within PICO’s small-control guidance. Test a stationary highlight for gaze and pinch. Avoid scale or depth animation of the fabric, target cursor or cut lines. |
| Nine-slice rounded sprite, shadow and stroke layers, progress ticks | Keep the sprite for inexpensive rounding. Tokenise the shadow and outline for the XR panel. Preserve a distinct current tick and a text step count. DesktopReferenceHeight 720 and DesktopMargin 24 remain desktop layout values. |
| GuideActive, GuideStitch, GuideDone, GuideUpcoming, GuideMeasure, GuideMark, GuidePalette and FabricPalettes | Keep the Patterned, Light and Dark fabric choices independent of panel colours. Render actionable marks opaque and high-contrast, using dark ink where bright fabric demands it. Distinguish completed/upcoming work by emphasis. Preserve solid cut, dashed stitch, dash-dot fold with icon, grain arrow and notch ticks. Keep labels flat on the piece. |

## URP and the emulator

The native PicoTheme is a Kotlin Compose component. A Unity world-space Canvas does not inherit its system material. The first implementation can use the existing sliced UI Images, TMP and state colours in URP. This needs no PICO shader. True backdrop blur or automatic room-responsive glass would need a documented compatible compositor/material path, or a separately evaluated shader and an available background input. Support for sampling the VST background from this XR canvas is **not documented**. Keep a legible tinted surface as the baseline. [Theme][theme] · [Unity modes](https://developer.picoxr.com/document/pico-unity-quickstart/)

Emulator acceptance should include bright, dark and patterned synthetic backgrounds, far-hand targeting, keyboard focus, disabled and pressed states, and a view across the fabric with the panel open. PICO’s 6.3 Unity emulator limitations include VST and haptic feedback. Simulated backgrounds can exercise contrast and layering. Actual room adaptation, native material parity and URP rendering of the proposed panels remain unverified. [6.3 emulator differences][limits] · [Emulator hand input](https://developer.picoxr.com/document/spatial-toolkit/emulator-handtracking/)

**Source scope.** The public design site and the PICO CLI-installed English 6.3 manuals were reviewed. Local source links below open the installed official text on this workstation. “Not documented” refers to those reviewed sources. The live knowledge graph was unavailable.

[theme]: <C:/SpaceProgram/pico/6.3/agent-vault/spatial/documentation/spatial-ui_theme.md>
[type]: <C:/SpaceProgram/pico/6.3/agent-vault/spatial/documentation/spatial-design_foundation_typesetting.md>
[font]: <C:/SpaceProgram/pico/6.3/agent-vault/spatial/documentation/spatial-design_resources_typeface.md>
[events]: <C:/SpaceProgram/pico/6.3/agent-vault/spatial/documentation/spatial-design_input-and-interaction_general-events.md>
[motion]: <C:/SpaceProgram/pico/6.3/agent-vault/spatial/documentation/spatial-design_foundation_animation-effects.md>
[limits]: <C:/SpaceProgram/pico/6.3/agent-vault/spatial/documentation/spatial-toolkit_pico-emulator_understand-the-differences-between-the-pico-emulator-and-the-actual-device.md>
