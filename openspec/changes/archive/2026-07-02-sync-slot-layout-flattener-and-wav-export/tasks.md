# Tasks: sync-slot-layout-flattener-and-wav-export

## Review Workload Forecast
Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: size-exception
400-line budget risk: Medium

## Phase 1: Foundation & Unit Tests (Red Stage)
- [x] 1.1 Write tests in `FuriMusicConsole.Tests` verifying the recursive step slot layout flattener logic (happy path, empty slots, nested slots, limits).
- [x] 1.2 Write tests in `FuriMusicConsole.Tests` verifying `WavExporter` handles the flattened sequence correctly, producing valid file lengths.

## Phase 2: Core DSP & Flattener Implementation
- [x] 2.1 Modify `WavExporter.cs` to support flattened slot layouts, writing exact samples based on the flattener output.
- [x] 2.2 Update `AudioPlayer.cs` step looping boundaries to use the flattened step sequencer slot boundaries instead of direct nested iterations.

## Phase 3: CLI & Web API Sync
- [x] 3.1 Update `WebGuiServer.cs` to serialize and stream the flattened slot layout via events.
- [x] 3.2 Implement endpoints or logic in `WebGuiServer.cs` to trigger WAV export on the flattened sequence.

## Phase 4: Frontend Re-layout
- [x] 4.1 Update `StepSequencer.vue` to render using the flattened slot array, preserving selection state.
- [x] 4.2 Update `TextMacro.vue` layout to match the flattened triggers and slot associations.

## Phase 5: Verification & Cleanup
- [x] 5.1 Run all tests using `dotnet test bootstrap-music-synthesizer.slnx` to verify strict TDD compliance.
- [x] 5.2 Manually verify WAV export integrity and step looping boundaries using the CLI/GUI.
- [x] 5.3 Remove obsolete loops, unused methods, or debug prints.
