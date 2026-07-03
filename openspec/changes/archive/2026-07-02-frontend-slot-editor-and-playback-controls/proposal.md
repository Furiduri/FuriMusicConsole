# Proposal: Frontend Slot Editor and Playback Controls

## Intent
Integrate slot DSL editing and playback control buttons directly into the frontend Step Sequencer UI, and implement server endpoints to support slot reads/writes and playback state transitions.

## Scope
### In Scope
- Add query-string slot retrieval/updates (`GET /api/live?slot=X` and `POST /api/live?slot=X`) in `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`.
- Serialize `isPlaying` boolean state within the SSE and JSON state payloads.
- Handle play, pause, and stop actions via `POST /api/state` endpoint in `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`.
- Add play, pause, and stop playback buttons to `StepSequencer.vue`.
- Add double-click slot row edit handlers in `StepSequencer.vue` and edit buttons in `SoundBank.vue`.
- Update `LiveEditor.vue` header to show the current file/slot name being edited.

### Out of Scope
- MIDI clock synchronization.

## Capabilities
### Modified Capabilities
- `web-gui` ([spec](file:///c:/Repos/FuriMusicConsole/openspec/specs/web-gui/spec.md))

## Approach
- **Query Parameter Routing:** Extend the existing HTTP endpoints in `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs` to read the `slot` parameter and serve or save the corresponding file content from slots instead of just the main `live.txt`.
- **Playback Control Endpoints:** Update state handling in `WebGuiServer.cs` to set internal sequencer running states based on incoming actions (`play`, `pause`, `stop`) from client.
- **Frontend State and UI Extensions:** Integrate slot selection and playback commands into the Vue client's centralized state store (`src/FuriMusicConsole.CLI/Web/client/src/store.ts`). Connect these actions to UI handlers in components.

## Affected Areas
- `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`
- `src/FuriMusicConsole.CLI/Web/client/src/store.ts`
- `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue`
- `src/FuriMusicConsole.CLI/Web/client/src/components/SoundBank.vue`
- `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue`

## Risks
- Direct updates to active playing slots via `POST /api/live` could cause momentary audio gaps or sequencer parsing errors if validation fails.

## Rollback Plan
- Revert file changes using git. The server endpoints and components are fully backward compatible with the existing DSL slot layout.

## Dependencies
- None.

## Success Criteria
- HTTP requests to `GET /api/live?slot=1` retrieve slot 1's DSL correctly.
- Post requests to `/api/state` with action `play` starts playback, sets `isPlaying` to true, and updates the step cursor.
- Playback controls on the sequencer UI trigger appropriate API calls.
- Clicking/editing slots successfully loads slot content into the Live Editor.
