# ChalkLess Unity

The current Lens `ChalkLessPattern.ts` drafts Buba front and back on separate folds. Default size is 105 x 70 cm, not the historical 65 x 70 cm.

The Buba core ports drafting lines, sleeve matching, and construction offsets. `BubaRecipe.Cut` returns distinct cut and stitch paths with joined seams and fold clipping.

In the Unity Editor choose **ChalkLess > Buba Stand-In**. Use Back/Next or the arrow keys to walk the seven steps. The top-down preview shows the default lay at scale against a 180 x 90 cm table and 150 x 80 cm fabric. It is an Editor preview, not a Play Mode scene or XR simulator.

Layouts now auto-turn to fit the 150 x 80 cm fabric (`PatternLayout`). In the workspace review step the tailor can turn, mirror, centre or nudge the layout 1 cm at a time; it stays clamped to the fabric and is locked once cutting starts.

Headset panels follow Meta Horizon OS spatial design through one token set (`ChalkLessTheme`) and kit (`SpatialUI`): dark glass surfaces, Meta blue primary actions, pill buttons sized in millimetres, eased hover/press states, haptic ticks and a click sound. Pattern guides use the same palette: blue for the active cut, white dashed stitch, green measuring guides. The desktop OnGUI fallback is unchanged.

Measurement marks, other styles, the interactive 3D scene and Quest wiring remain pending.
