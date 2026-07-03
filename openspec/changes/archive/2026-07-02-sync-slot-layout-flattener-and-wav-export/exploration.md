## Exploration: sync-slot-layout-flattener-and-wav-export

### Current State
* **UI Controls & Layout:** The "Export" and "Clear" buttons are located inside `TextMacro.vue`. `StepSequencer.vue` contains its own play/pause/restart playback controls, but lacks direct access to pattern clearing or sequencing exports.
* **Macro Target Routing:** The text-to-sound macro generator in `TextMacro.vue` generates note triggers directly into the Master sequencer track only. There is no option to choose the Master track versus a specific Slot (0-7).
* **Step Sequencer Grid:** The UI grid and play loops are hardcoded to 16 steps in `StepSequencer.vue` and `AudioPlayer.cs`.
* **Export Flattener:** The TXT export in `WebGuiServer.cs` prints steps sequentially but does not resolve `slot(X)` references recursively, leaving them as unresolved slot calls.
* **WavExporter & AudioPlayer Integration:** `WavExporter` reads samples directly from the `Mixer` without driving the sequencer steps, leading to silent WAV exports.

### Affected Areas
* `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue` — Move the Clear/Export controls to the sequencer header; update step loops to run dynamically over `steps.length`.
* `src/FuriMusicConsole.CLI/Web/client/src/components/TextMacro.vue` — Add target selector (Master vs. Slot 0-7) and pass it to store.
* `src/FuriMusicConsole.CLI/Web/client/src/store.ts` — Update `clearPattern` and `generateMacro` to take slots/targets and update local state accordingly.
* `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs` — Update `HandleExport` with a recursive flattener for TXT format; support target routing for text macros; leverage new `WavExporter` overload.
* `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs` — Adapt step increment logic to loop dynamically over active programmed step boundaries (first and last programmed index + 1).
* `src/FuriMusicConsole.Core/IO/WavExporter.cs` — Add `Action<float[], int, int> readSamples` overload to run the sequencer during WAV exports.

### Approaches
1. **Dynamic Step Boundaries & Recursive Flattening (Recommended)**
   * Pros: Dynamic loop boundaries in `AudioPlayer.cs` and `StepSequencer.vue` allow flexible pattern lengths. Overloading `WavExporter` resolves silent audio export cleanly by letting `AudioPlayer` drive sample generation.
   * Cons: None.
   * Effort: Medium

### Recommendation
Proceed with updating the layout, expanding the macro generator with target selectors, adjusting boundaries dynamically inside the hot audio loop, implementing the recursive step layout flattener in the export route, and implementing the `Action` callback overload on the WAV exporter.

### Risks
* **Hot Loop Allocation:** Updating loop boundaries or searching for indices inside `AudioPlayer.Read` must not perform heap allocation. Search values should be computed on step boundaries rather than per-sample.
* **Recursive Cycles:** Nesting limits (depth <= 3) must be respected to avoid infinite stack overflows during recursive step flattening.

### Ready for Proposal
Yes — The architecture is understood and ready for implementation spec/design.
