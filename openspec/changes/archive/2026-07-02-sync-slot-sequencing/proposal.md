# Proposal: Sync Slot Sequencing

## Intent
Modify the audio player engine to prevent the main sequencer step from advancing until the currently triggered sound slot (WAV sample or nested DSL sequence) has completed playback.

## Scope
### In Scope
- Define `IActivePlayer.cs` interface in `FuriMusicConsole.Core`.
- Implement `IActivePlayer` in `SamplePlayer.cs` and `NestedSequencerPlayer.cs`.
- Update voice trigger methods in `Mixer.cs` to return `IActivePlayer?` (or implementations).
- Update the tick/step progression in `AudioPlayer.cs` to gate progression based on `IActivePlayer` state.

### Out of Scope
- Real-time hardware MIDI device wait-locks.

## Capabilities
### New Capabilities
- None.

### Modified Capabilities
- None.

## Approach
Introduce a unified `IActivePlayer` interface that exposes a tracking mechanism (e.g., `bool IsPlaying { get; }` or active status). The C# sequencer logic within `AudioPlayer.cs` will perform step progression gating, pausing clock ticks / step advance if `_activeTriggeredPlayer` is non-null and currently playing.

## Affected Areas
- `src/FuriMusicConsole.Core/DSP/IActivePlayer.cs` (New)
- `src/FuriMusicConsole.Core/DSP/SamplePlayer.cs`
- `src/FuriMusicConsole.Core/DSP/NestedSequencerPlayer.cs`
- `src/FuriMusicConsole.Core/DSP/Mixer.cs`
- `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs`

## Risks
- **Sequencer Hangs**: If a voice/sample player fails to report completion (e.g., infinite loop, invalid sample state), the sequencer will lock up.
- **Timing Jitter**: Gating at the tick/step boundary could introduce timing offsets if sample lengths do not align precisely with tick intervals.

## Rollback Plan
Revert modifications in `Mixer.cs` and `AudioPlayer.cs` back to baseline and remove `IActivePlayer.cs`.

## Dependencies
- None.

## Success Criteria
- Sound slots (WAV/DSL triggers) block the main sequencer progression until finished.
- Sequencer resumes normal stepping once the triggered slot completes.
- Unit tests verify gating behavior using mock `IActivePlayer` implementations.
