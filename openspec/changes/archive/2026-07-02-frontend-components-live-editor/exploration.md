## Exploration: Frontend Modularization and Live DSL Editor

### Current State
* The embedded web server (`src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`) exposes standard audio and grid state endpoints, but has no way to retrieve or save the raw DSL file (`live.txt`) text directly.
* The Vue frontend (`src/FuriMusicConsole.CLI/Web/client/src/App.vue`) is a monolithic file containing all layout, state management, SSE handling, and interaction logic.
* There is no component to view, edit, or directly write raw Live DSL script code via the web interface.

### Affected Areas
* `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs` — Needs new `GET /api/live` and `POST /api/live` endpoints.
* `src/FuriMusicConsole.CLI/Web/client/src/App.vue` — Will be refactored to orchestrate the new modular components.
* `src/FuriMusicConsole.CLI/Web/client/src/components/MasterSettings.vue` — New modular component for BPM, volume, and oscillator type.
* `src/FuriMusicConsole.CLI/Web/client/src/components/AdsrEnvelope.vue` — New modular component for envelope sliders.
* `src/FuriMusicConsole.CLI/Web/client/src/components/SoundBank.vue` — New modular component for the 8-slot sound bank and modifiers.
* `src/FuriMusicConsole.CLI/Web/client/src/components/TextMacro.vue` — New modular component for the text generator macro and exports.
* `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue` — New modular component for the step grid.
* `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue` — New editor component to edit `live.txt`, fetch initial content on mount, and save changes.
* `src/FuriMusicConsole.CLI/Web/client/src/store.ts` — New shared reactive state module for synchronization.

### Approaches

#### 1. State Synchronization Approach

| Approach | Pros | Cons | Complexity |
|----------|------|------|------------|
| **Option A: Props & Events** (Pass state down, emit events up) | Explicit data flows; children remain highly reusable. | Verbose `App.vue` orchestration; boilerplate-heavy setup. | Medium |
| **Option B: Shared Reactive Store (`store.ts`)** (Vue `reactive` store module) | Clean code; zero prop-drilling; easy updates from SSE listener. | Tighter coupling between components and the store. | Low |

#### 2. POST `/api/live` Backend Behavior

| Approach | Pros | Cons | Complexity |
|----------|------|------|------------|
| **Option A: Write-Only & Watcher Reload** (Just write to file; watcher reloads) | Extremely simple endpoint code. | UI cannot display parser syntax errors; delayed update. | Low |
| **Option B: Validate, Apply & Write** (Parse DSL first; return errors if invalid) | Immediate validation feedback in UI; zero-latency engine update. | More backend validation code. | Medium |

### Recommendation
* **State Sync**: Use **Option B (Shared Reactive Store)**. A simple `store.ts` file exporting a reactive `state` and helper actions avoids redundant boilerplate and makes handling async SSE updates seamless.
* **POST `/api/live`**: Use **Option B (Validate, Apply & Write)**. Parsing the DSL on POST allows the web editor to display syntax and depth validation errors (e.g. if nesting depth > 3) to the user directly, preventing silent load failures.

### Risks
* **Concurrency / File Locks**: Writing to `live.txt` from the HTTP thread while the `LiveTrackWatcher` or audio thread reads could cause file access violations. We must ensure we acquire the server's existing `_fileLock` lock block before accessing the file.
* **Feedback Loop**: When the web server saves the updated DSL text to `live.txt`, the file watcher must recognize that this change was made by the web server itself to prevent redundant reload cycles. We should update the server's `LastWriteHash` property immediately upon successful write.

### Ready for Proposal
Yes — The orchestrator should proceed to define the proposal phase.
