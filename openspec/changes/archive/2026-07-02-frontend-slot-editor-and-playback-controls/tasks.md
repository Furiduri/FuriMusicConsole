# Tasks: Frontend Slot Editor & Playback Controls

Review Workload Forecast:
Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: pending
400-line budget risk: Low

## Phase 1: C# Web Server Endpoints Updates
- [x] 1.1 Update `WebGuiServer.cs` GET `/api/live` endpoint to handle optional `slot` query parameter (0-15 bounds checks returning 400 if invalid).
- [x] 1.2 Implement slot content retrieval logic: query `_audioPlayer.GetSlot(slotIdx)` and return its DSL contents as `text/plain` if type is `Dsl`, or empty string otherwise.
- [x] 1.3 Update `WebGuiServer.cs` POST `/api/live` endpoint to handle `slot` query parameter, read request body, and parse using `DslParser.Parse(body)` (returning 400 with errors if failed).
- [x] 1.4 Add nesting depth validation to POST `/api/live` using `DslParser.GetNestingDepth`, returning 400 if depth > 3; otherwise call `_audioPlayer.SetSlot`.
- [x] 1.5 Update `GetStateJson()` helper to include `isPlaying` boolean reflecting `_audioPlayer.IsPlaying`.
- [x] 1.6 Update POST `/api/state` endpoint to parse `action` from request body and call `_audioPlayer.Play()`, `Pause()`, or `Stop()` accordingly.

## Phase 2: Vue Shared Store Updates
- [x] 2.1 Add `currentEditedSlot: number | null` and `isPlaying: boolean` to the Vue state in `store.ts`.
- [x] 2.2 Update Server-Sent Events (SSE) message handler to synchronize `state.isPlaying` with the backend `isPlaying` value.
- [x] 2.3 Add `fetchLiveDsl(slot?: number)` method to perform GET `/api/live` requests with optional query parameters and update `currentEditedSlot`.
- [x] 2.4 Add `saveLiveDsl(content: string, slot?: number)` method to POST to `/api/live` targeting the active slot.
- [x] 2.5 Add `play()`, `pause()`, and `stop()` methods that POST action requests to `/api/state`.

## Phase 3: Vue UI Component Integrations
- [x] 3.1 Update `StepSequencer.vue` header to render a play/pause toggle button and a stop button bound to store playback methods.
- [x] 3.2 Add `@dblclick` handlers on `StepSequencer.vue` row headers ("Slot 0" through "Slot 7") that fetch slot DSL contents and activate the editor tab.
- [x] 3.3 Add "Edit" buttons to `SoundBank.vue` slot entries that fetch the selected slot contents and redirect the active tab to the editor.
- [x] 3.4 Update `LiveEditor.vue` header to dynamically show `📝 Slot X Editor` or `📝 Live DSL Editor (live.txt)` based on `currentEditedSlot`.

## Phase 4: Integration Testing and Verification
- [x] 4.1 Write xUnit integration tests in `FuriMusicConsole.Tests` validating GET/POST `/api/live` endpoints (including index bounds and nesting depth).
- [x] 4.2 Write tests verifying POST `/api/state` action dispatches call correct `AudioPlayer` operations.
- [x] 4.3 Verify that the Vue client correctly triggers playback transitions and parses slot editor actions via manual/browser tests.
