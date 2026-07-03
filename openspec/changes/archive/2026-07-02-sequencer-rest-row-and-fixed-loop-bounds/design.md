# Technical Design: Sequencer Rest Row and Fixed Loop Bounds

This document outlines the technical design for introducing a rest note feature (`"r"`) in the sequencer and stabilizing loop boundaries dynamically to start at 0.

## 1. Technical Approach

The change modifies the sequencer playback logic and the frontend grid display:
1. **Loop Range Computation**: The sequencer loop start is fixed at `0` to keep patterns anchored, and the end is dynamically calculated up to the last active (non-empty/non-null) step, with a minimum size of 16.
2. **Rest Step Handling (`"r"`)**: A specific note string `"r"` (case-insensitive) is handled as a rest (silence). In the audio thread, it triggers the release phase of the active synth voices and resets note status without parsing it as a musical note, preventing parse exceptions.
3. **UI Rest Row**: A new row is added at the bottom of the notes grid in the UI. Selecting cells toggles their state to `"r"`, styled with a distinct slate-700/50 background.

---

## 2. Architecture Decisions

### Decision 1: Fixed Loop Start (Always 0) and Clamped Loop End
- **Choice**: Loop start is always 0. Loop end is `Math.Max(16, lastActiveIndex + 1)`.
- **Alternative**: Keep `start` floating at the first non-empty index.
- **Rationale**: User patterns starting on step 3 should loop from step 0 to allow proper lead-in silence. Clamping the end to a minimum of 16 prevents the loop from collapsing to a tiny size (e.g. 1 step) when only early steps are filled, preserving musical phrasing.

### Decision 2: Hardcoded Rest Value `"r"` Bypass in `AudioPlayer.cs`
- **Choice**: Intercept `"r"` early in `AudioPlayer.Read` and process it as a release phase.
- **Alternative**: Let the note parser handle `"r"` or convert `"r"` to a specific frequency.
- **Rationale**: A rest is not a musical frequency. Processing it as a note release is the correct synthesis behavior because it allows the ADSR envelope to release naturally rather than cutting the audio abruptly.

---

## 3. Data Flow

```mermaid
graph TD
    A[StepSequencer.vue UI Cell Click] -->|Toggle Step to 'r'| B[store.toggleStep]
    B -->|State Sync| C[AudioPlayer.Read Loop]
    C -->|If Note is 'r'| D[Trigger Envelope Release]
    C -->|If Note is empty| D
    C -->|If Note is normal note| E[Parse Note & Set Freq & Trigger Envelope Attack]
```

---

## 4. File Changes

### 4.1 `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs`
- **`GetLoopBoundaries()`**:
  - Modify to return `(0, Math.Max(16, lastActiveIndex + 1))`.
  - Traverse backwards or forwards to find the highest index in `_sequencer.Steps` that is neither null nor empty.
- **`Read()`**:
  - Add `else if (string.Equals(note, "r", StringComparison.OrdinalIgnoreCase))` to the step trigger branch.
  - Inside the branch, perform note release: trigger release time on the active envelope (`_noteReleaseTime = _currentSampleTime`) and set `_noteIsTriggered = false` if a note was previously triggered.

### 4.2 `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue`
- Add a new "Rest" row below the pentatonic scale loop and above the slot rows.
- The row label should display "Rest".
- The cells should call `@click="toggleStep(s - 1, 'r')"` and conditionally apply `'bg-slate-700/50'` class when selected (`steps[s - 1] === 'r'`).

---

## 5. Interfaces / Contracts
No public API changes. The backend sync server already processes arbitrary strings in `_sequencer.Steps`.

---

## 6. Testing Strategy
- **Unit Tests (`AudioPlayerTests.cs`)**:
  - Verify that `GetLoopBoundaries` returns `(0, 16)` when the pattern is empty or has active notes under step 16.
  - Verify that `GetLoopBoundaries` expands the boundary dynamically when a note is placed at step 20 (returns `(0, 21)`).
  - Verify that playing a rest note `"r"` triggers envelope release and does not crash or throw exceptions.

---

## 7. Migration / Rollout
No data migrations are required. The rest value `"r"` will be stored in `live.txt` and is fully backward-compatible with existing DSL parsing defaults (which silent-catch and ignore unrecognized strings).

---

## 8. Open Questions
*None.*
