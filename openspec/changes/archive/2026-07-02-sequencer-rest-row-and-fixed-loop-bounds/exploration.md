## Exploration: Rest Row and Fixed Loop Bounds

### Current State
- The sequencer loop boundaries are computed dynamically based on the first and last non-empty step indices in the pattern. This causes the sequencer to skip empty steps at the beginning (indices less than the first note) and loops over a narrow window.
- The UI notes grid only represents active MIDI note names and slots. There is no representation of a Rest ("r") step to cleanly silence or release notes explicitly.

### Affected Areas
- `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs` — The step progression loop `GetLoopBoundaries()` must be updated to start at `0` and end at `Math.Max(16, lastActiveIndex + 1)`. The sequencer loop logic must also parse `"r"` and release active notes safely.
- `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue` — Add a Rest (Silencio) row in the grid layout, toggle steps to `"r"`, and style them with `slate-700/50` gray styling.

### Approaches
1. **Direct Rest Note & Standard Grid Row Integration**
   - **Description**: Add a dedicated "Rest" row inside `StepSequencer.vue` below the pentatonic scale note rows and above the slots. When clicked, toggle the value `"r"` on the step. Update `AudioPlayer.cs` `GetLoopBoundaries` to return `(0, Math.Max(16, lastActiveIndex + 1))` and handle the `"r"` string explicitly in the step reader by releasing the active note's envelope.
   - **Pros**:
     - Keeps playback starting at index `0` for consistent rhythm.
     - Direct visual feedback in the UI for rest/silent steps.
     - Zero additional memory allocation in real-time loops.
   - **Cons**: None.
   - **Effort**: Low

### Recommendation
Implement Approach 1 to satisfy both UI and DSP requirements cleanly.

### Risks
- Ensure that the `"r"` note doesn't hit `NoteConverter.ParseNoteName` directly, which would throw exceptions in the hot path. We will add an explicit branch in `AudioPlayer.cs` for `"r"` (rest) to cleanly release active notes without exception overhead.

### Ready for Proposal
Yes. The orchestrator should proceed to the proposal phase.
