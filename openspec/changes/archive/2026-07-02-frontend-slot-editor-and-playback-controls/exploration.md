## Exploration: Frontend Slot Editor and Playback Controls

### Current State
Currently, `WebGuiServer.cs` supports fetching/saving the main live coding DSL (`/api/live`) and triggering individual slots via `/api/grid/trigger`. However, there is no HTTP endpoint for retrieving or updating the internal DSL content of individual slots. The audio player status `IsPlaying` is not serialized in the state JSON broadcasted to the frontend, and there are no endpoints/actions to trigger playback state transitions (`play`, `pause`, `stop`) from the web interface. On the frontend, `store.ts` manages the main DSL state but has no concept of a currently selected slot, slot-specific API calls, or global playback controls.

### Affected Areas
- `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs` — Needs to support query parameters for `/api/live` to handle slot-based read/writes, serialize `isPlaying` in the state JSON, and process playback actions (`play`, `pause`, `stop`) inside `HandlePostState`.
- `src/FuriMusicConsole.CLI/Web/client/src/store.ts` — Needs new state fields (`currentEditedSlotIndex`, `isPlaying`), methods to trigger play/pause/stop APIs, and methods to load/save slot DSLs.
- `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue` — Needs Play/Pause and Reset buttons in the grid header, and a double-click event listener on slot rows/headers to trigger editing.
- `src/FuriMusicConsole.CLI/Web/client/src/components/SoundBank.vue` — Needs an edit button next to "Import" for each slot.
- `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue` — Needs to detect whether it is editing the main live DSL or a specific slot DSL, load the correct data, and display slot info in its header.

### Approaches

1. **Option A: Query Parameter Routing (`/api/live?slot=X`)**
   - **Description**: Reuse the existing `/api/live` endpoints. If a `slot` query parameter is present, bypass reading/writing to `live.txt` and instead get/set the `SoundSlot` DSL in `AudioPlayer` via `GetSlot` and `SetSlot`.
   - **Pros**: Clean API design; keeps routing logical and avoids multiplying endpoint handlers.
   - **Cons**: Requires additional branching check logic in `HandleGetLive` and `HandlePostLive`.
   - **Effort**: Low

2. **Option B: Dedicated Slot Endpoint (`/api/slots/X/dsl`)**
   - **Description**: Add entirely new HTTP paths for slots.
   - **Pros**: Separation of concerns.
   - **Cons**: More boilerplate and parsing routing code in `WebGuiServer.cs` which uses basic `HttpListener` string matches rather than a rich framework.
   - **Effort**: Medium

### Recommendation
Option A (Query Parameter Routing) is recommended due to the simple nature of the `WebGuiServer` routing. It integrates seamlessly into the existing `HandleGetLive` and `HandlePostLive` methods.

### Risks
- **Concurrency & Deadlocks**: Both `_liveTrackPath` file operations and `AudioPlayer` state mutations need to remain thread-safe. Access to slots in `AudioPlayer` must align with the real-time audio thread without causing audio thread stutter.
- **Nesting Depth Limits**: When writing a DSL to a slot, `DslParser` must validate nesting depth to prevent infinite loops or stack overflows if a slot references itself or other slots in a circular chain.

### Ready for Proposal
Yes — Proceed with preparing the proposal and specifications for slot editing and playback controls.
