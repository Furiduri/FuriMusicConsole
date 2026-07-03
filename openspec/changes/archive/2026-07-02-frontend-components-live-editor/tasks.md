# Tasks: Frontend Components and Live Editor

## Review Workload Forecast
Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: size-exception
400-line budget risk: Medium

## Phase 1: Web Server Endpoints Setup and Unit Testing (TDD)
*   **1.1 [TDD] Add WebGuiServer HTTP integration tests for live DSL endpoints** [x]
    *   Create failing tests in `WebGuiServerTests.cs` for:
        *   `GET /api/live` returning the raw `live.txt` content (200 OK).
        *   `POST /api/live` writing valid DSL to `live.txt` and updating internal state.
        *   `POST /api/live` returning 400 Bad Request with error list on compilation failure using `DslParser.Parse`.
*   **1.2 Implement live DSL endpoints in WebGuiServer.cs** [x]
    *   Modify `WebGuiServer.cs` to add handler paths for `GET /api/live` and `POST /api/live`.
    *   Ensure thread-safety using the existing `_fileLock`.
    *   Validate the payload in the `POST` handler via `DslParser.Parse` before writing to disk. Apply state changes on success.
    *   Verify all tests in `WebGuiServerTests` compile and pass.

## Phase 2: Vue Shared Store and Component Refactoring
*   **2.1 Create the shared reactive store** [x]
    *   Create `src/FuriMusicConsole.CLI/Web/client/src/store.ts`.
    *   Implement reactive state for synth parameters, sequencer step, error logs, and the raw DSL text.
    *   Add SSE integration to parse events and update state reactively.
    *   Add API methods: `fetchLiveDsl` and `saveLiveDsl`.
*   **2.2 Refactor components and extract modular layout** [x]
    *   Extract UI parts of `App.vue` into distinct Vue components:
        *   `MasterSettings.vue`: BPM, Volume, and Oscillator controls.
        *   `AdsrEnvelope.vue`: ADSR sliders.
        *   `SoundBank.vue`: Tone configurations.
        *   `TextMacro.vue`: Text macro triggers.
        *   `StepSequencer.vue`: Visual grid sequencer.
    *   Update components to import and bind state from `store.ts`.
    *   Clean up `App.vue` to compose these new modular components.

## Phase 3: Create Live Editor Component
*   **3.1 Implement LiveEditor.vue** [x]
    *   Create `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue`.
    *   Bind a text area to local state initialized from `store.liveDsl`.
    *   Implement "Save" button triggering `store.saveLiveDsl`.
    *   Display C# parsing validation errors inline under the text area when the server returns 400.
*   **3.2 Integrate LiveEditor into App.vue** [x]
    *   Import and render `<LiveEditor />` in `App.vue` main layout.

## Phase 4: Integration Testing and Verification
*   **4.1 Manual and automated integration verification** [x]
    *   Run `dotnet build` to ensure zero compilation warnings or errors.
    *   Run `dotnet test` to verify all unit/integration tests pass.
    *   Perform a frontend build run to verify TypeScript check and Vite production compilation.
