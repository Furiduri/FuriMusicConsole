# Proposal: Sequencer Rest Row and Fixed Loop Bounds

## Intent
Standardize step loop boundaries to start at 0 and end at a minimum of 16 (or higher if active steps exceed index 15), and introduce an explicit "Rest" note row in the grid.

## Scope
- **In Scope**:
  - Force playback loop range to `[0, Math.Max(16, lastActiveIndex + 1)]` in `AudioPlayer.cs`.
  - Add explicit rest branch in `AudioPlayer.cs` to release notes when "r" is read.
  - Add a "Rest (r)" row in `StepSequencer.vue` with slate coloring.
- **Out of Scope**:
  - Real-time envelope reshaping per step.

## Capabilities
- **Modified Capabilities**:
  - `web-gui`: Support displaying and selecting a "Rest" row in the grid sequencer and sync the "r" token to the playback engine.

## Approach
- Update loop bounds logic in `AudioPlayer.cs` to play `[0, Math.Max(16, lastActiveIndex + 1)]`.
- Add parsing for the "r" token in `AudioPlayer.cs` and trigger a voice release.
- Add a "Rest (r)" row in `StepSequencer.vue` with appropriate slate classes.

## Affected Areas
- `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs`
- `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue`

## Risks
- Loop index boundary changes could lead to off-by-one errors.
- Unrecognized "r" characters in other files or components could crash voice handling.

## Rollback Plan
Revert changes in Git:
```bash
git checkout HEAD -- src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue
```

## Dependencies
- None.

## Success Criteria
- Loop plays a minimum of 16 steps.
- Setting a step to "r" silences synth audio on that step.
- "Rest (r)" row displays properly in UI.
