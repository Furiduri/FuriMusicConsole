## Exploration: sync-slot-sequencing

### Current State
Currently, `AudioPlayer.Read` advances the main sequencer steps strictly based on the elapsed sample count relative to the step duration (`_stepSampleCounter >= stepDuration`). When a step triggers a sound slot (e.g. a WAV sample or nested DSL sequence), it plays asynchronously in the background via `SamplePlayer` or `NestedSequencerPlayer`. The main sequencer does not wait for these nested players to finish before moving to the next step.

### Affected Areas
- `src/FuriMusicConsole.Core/DSP/IActivePlayer.cs` — New interface to unify players that have active states.
- `src/FuriMusicConsole.Core/DSP/SamplePlayer.cs` — Implement `IActivePlayer`.
- `src/FuriMusicConsole.Core/DSP/NestedSequencerPlayer.cs` — Implement `IActivePlayer`.
- `src/FuriMusicConsole.Core/DSP/Mixer.cs` — Modify trigger methods to return `SamplePlayer?` and `NestedSequencerPlayer?` (which implement `IActivePlayer`).
- `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs` — Track the active `IActivePlayer?` and hold the step progression until it is inactive.

### Approaches
1. **Unified Interface (`IActivePlayer`)** — Define a lightweight interface `IActivePlayer` containing `bool IsActive { get; }`. Have `SamplePlayer` and `NestedSequencerPlayer` implement it. Modify trigger methods to return the players. Track `_trackedPlayer` in `AudioPlayer`.
   - Pros: Highly type-safe, simple, clean OOP design.
   - Cons: Adds a new interface.
   - Effort: Low

2. **Pattern Matching with `object`** — Modify trigger methods to return the player class directly, and in `AudioPlayer` track the reference as `object` or pattern match on a union/interface.
   - Pros: No new interface file.
   - Cons: Weakly typed, messy logic in `AudioPlayer.cs`.
   - Effort: Medium

### Recommendation
Approach 1 (Unified Interface `IActivePlayer`) is recommended because it is the most type-safe, robust, and clean design that fits well within C# architectural practices.

### Risks
- **Infinite Blocks**: If a sample or nested sequence is looped or never deactivated, the main sequencer step progression will be blocked indefinitely. We need to verify that players eventually deactivate or handle cancellation/reset cleanly.
- **Timing Stutter**: The step sample counter needs to be reset/clamped when advancing after a wait to ensure the subsequent steps get their full step duration instead of immediately triggering subsequent steps.

### Ready for Proposal
Yes — The changes are well-understood. We are ready to propose the implementation plan.
