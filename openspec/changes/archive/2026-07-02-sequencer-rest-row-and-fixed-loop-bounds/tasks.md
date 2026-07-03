# Tasks: Sequencer Rest Row and Fixed Loop Bounds

## Review Workload Forecast
Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: size-exception
400-line budget risk: Low

## Phase 1: Foundation & Infrastructure
[x] 1.1 Verify testing suite runs green by running `dotnet test bootstrap-music-synthesizer.slnx`.

## Phase 2: Core DSP & Audio Playback Implementation
[x] 2.1 Modify `AudioPlayer.cs` helper method `GetLoopBoundaries()` to dynamically calculate bounds.
    - Start index is fixed at 0.
    - End index is `Math.Max(16, lastActiveIndex + 1)`, where `lastActiveIndex` is the 0-based index of the last step that is not null or empty.
[x] 2.2 Modify `AudioPlayer.Read()` step-trigger logic:
    - Add logic to intercept the rest note `"r"` (case-insensitive).
    - If the step is `"r"`, trigger the release phase on the current envelope (`_noteReleaseTime = _currentSampleTime`) and set `_noteIsTriggered = false` if a note was previously triggered.

## Phase 3: Frontend Web UI Integration
[x] 3.1 Modify `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue`:
    - Add a "Rest" row below the musical note rows.
    - Set the row label to "Rest (r)".
    - Bind clicking a cell in this row to set the step value to `"r"` if not set, or clear it if it was `"r"`.
    - Apply background styling classes like `bg-slate-700/50` when the step value is `"r"`.

## Phase 4: Verification & Testing
[x] 4.1 Add unit tests in `FuriMusicConsole.Tests`:
    - Assert that `GetLoopBoundaries()` returns `(0, 16)` when the pattern is empty or all active steps are within indices 0 to 15.
    - Assert that `GetLoopBoundaries()` returns `(0, 21)` when there is an active note at step index 20.
    - Assert that playing a step containing `"r"` triggers the envelope release and does not throw any exceptions.
[x] 4.2 Run `dotnet test bootstrap-music-synthesizer.slnx` and ensure all tests pass.
[x] 4.3 Build the application using `dotnet build bootstrap-music-synthesizer.slnx` with zero warnings or errors.

