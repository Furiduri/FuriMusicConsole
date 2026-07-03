# Implementation Tasks - Sync Slot Sequencing

## Review Workload Forecast
Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: size-exception
400-line budget risk: Low

## Phase 1: Foundation
- [x] 1.1 Define the `IActivePlayer` interface in `src/FuriMusicConsole.Core/DSP/IActivePlayer.cs` with property `bool IsActive { get; }`.
- [x] 1.2 Verify `IActivePlayer.cs` compiles successfully.

## Phase 2: Implement IActivePlayer
- [x] 2.1 Update `SamplePlayer.cs` to implement `IActivePlayer`.
- [x] 2.2 Update `NestedSequencerPlayer.cs` to implement `IActivePlayer`.
- [x] 2.3 Run `dotnet build` to ensure players compile with the new interface implementation.

## Phase 3: Mixer Trigger Return Types
- [x] 3.1 Modify `Mixer.TriggerSample` to return `SamplePlayer?` instead of `void`.
- [x] 3.2 Modify `Mixer.TriggerNested` to return `NestedSequencerPlayer?` instead of `void`.
- [x] 3.3 Run `dotnet build` to ensure the mixer modifications compile.

## Phase 4: AudioPlayer Gating and Tracking
- [x] 4.1 Add private field `_activeTriggeredPlayer` of type `IActivePlayer?` in `AudioPlayer.cs`.
- [x] 4.2 Reset `_activeTriggeredPlayer` to `null` in `AudioPlayer.Reset()`.
- [x] 4.3 Update `AudioPlayer.TriggerNested` and `AudioPlayer.TriggerSlot` signatures and return values to track and return the triggered `IActivePlayer?`.
- [x] 4.4 Modify the step sequencer clock progression block in the `Read` loop of `AudioPlayer.cs` to gate progression when `_activeTriggeredPlayer` is active.
- [x] 4.5 Run `dotnet build` and resolve all compilation warnings.

## Phase 5: Testing
- [x] 5.1 Create unit test checking that `SamplePlayer` and `NestedSequencerPlayer` implement `IActivePlayer`.
- [x] 5.2 Create unit test verifying `Mixer` methods return the triggered player instance when polyphony allows, or `null` when limit is reached.
- [x] 5.3 Write integration test in `AudioPlayerTests` validating that step progression is gated (held) during active triggered sample playback and resumes when the sample finishes.
- [x] 5.4 Run all tests with `dotnet test` to confirm success.

## Phase 6: Cleanup
- [x] 6.1 Run `dotnet format` to clean up source formatting across modified files.
- [x] 6.2 Perform final full build and sanity verification using `dotnet build`.
