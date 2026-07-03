# Technical Design: Frontend Components and Live Editor

This design documents the implementation of the live DSL text editor interface, the integration of new REST endpoints in the embedded HTTP server to read/write `live.txt`, and the refactoring of the front-end SPA client into modular Vue components managed by a shared reactive store.

---

## 1. Technical Approach

The live editor enables real-time synchronization between the web-based textual editor and the backend synthesizer state. We will:
1. **Extend WebGuiServer.cs**: Add `GET /api/live` and `POST /api/live` to query and save the current live DSL string using the existing `_fileLock` and `LastWriteHash` mechanism to prevent feedback loops.
2. **Expose DSL Parsing and Validation**: Validate the incoming DSL string in `POST /api/live` via `DslParser.Parse(text)`. Fail-fast on parsing errors to protect the live sequencer loop.
3. **State & Stores Refactoring**: Create a shared reactive store `store.ts` in the Vite frontend that uses Vue's reactive capabilities to synchronize master controls, steps, ADSR values, and text editing actions.
4. **Modular Frontend Layout**: Refactor `App.vue` to compose specialized components (`MasterSettings`, `AdsrEnvelope`, `SoundBank`, `TextMacro`, `StepSequencer`, and `LiveEditor`) sharing state from the store.

---

## 2. Architecture Decisions

### AD-01: Synchronous DSL Validation on Save
- **Decision**: Validate the DSL text in the request thread of `POST /api/live` using `DslParser.Parse` before writing to disk.
- **Alternatives**: Asynchronously process the file write and report errors via SSE.
- **Rationale**: Synchronous validation prevents invalid commands from corrupting `live.txt` or halting the sequencer loop, returning a `400 Bad Request` with immediate UI error feedback.

### AD-02: Single State Source of Truth via reactive() Store
- **Decision**: Define a lightweight TypeScript store using Vue's `reactive()` API to handle cross-component communication.
- **Alternatives**: Use Pinia or custom event emitters.
- **Rationale**: The project has simple state requirements; Vue's built-in `reactive` provides zero-dependency state-sharing that integrates seamlessly with SSE events.

---

## 3. Data Flow

```mermaid
sequenceDiagram
    participant UI as Vite Client (LiveEditor.vue)
    participant Store as store.ts
    participant Server as WebGuiServer (C#)
    participant File as live.txt

    UI->>Store: mount / load
    Store->>Server: GET /api/live
    Server->>File: Read (under lock)
    File-->>Server: Raw Text
    Server-->>Store: JSON {content: "..."}
    Store-->>UI: Populate editor content

    UI->>Store: saveLiveDsl(text)
    Store->>Server: POST /api/live {body: text}
    Note over Server: DslParser.Parse(text)
    alt DslParser.Parse fails
        Server-->>Store: 400 Bad Request {status: "error", errors: [...]}
        Store-->>UI: Render Validation Errors
    else DslParser.Parse succeeds
        Server->>File: Write (under lock) + Update LastWriteHash
        Server->>Server: Apply BPM, ADSR, Volume, oscillator, steps
        Server-->>Store: 200 OK {status: "ok"}
        Server->>Store: SSE /api/events (Broadcast new state)
    end
```

---

## 4. File Changes

### Backend (C#)
- **`src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`**:
  - Implement routing for `GET /api/live` and `POST /api/live`.
  - Implement thread-safe read/write operations under `_fileLock`.
  - Parse body payload and map fields from successful parse results to `_sequencer`, `_audioPlayer`, `_envelope`, and `_mixer`.

### Frontend (TS/Vue)
- **`src/FuriMusicConsole.CLI/Web/client/src/store.ts`** *(New)*: Shared store holding reactive state, SSE listener, and HTTP actions (`fetchLiveDsl`, `saveLiveDsl`, etc.).
- **`src/FuriMusicConsole.CLI/Web/client/src/components/...`** *(New)*:
  - `MasterSettings.vue`
  - `AdsrEnvelope.vue`
  - `SoundBank.vue`
  - `TextMacro.vue`
  - `StepSequencer.vue`
  - `LiveEditor.vue`
- **`src/FuriMusicConsole.CLI/Web/client/src/App.vue`**: Cleaned structure importing and composing the components above.

---

## 5. Interfaces / Contracts

### `GET /api/live`
- **Response**: `200 OK`
  ```json
  { "content": "bpm 120\nvolume 0.8\n..." }
  ```

### `POST /api/live`
- **Request Body**: Raw text string.
- **Success Response**: `200 OK`
  ```json
  { "status": "ok" }
  ```
- **Error Response**: `400 Bad Request`
  ```json
  {
    "status": "error",
    "errors": [
      "Invalid BPM value: 'bpm invalid'",
      "MML Parser: Unrecognized character..."
    ]
  }
  ```

---

## 6. Testing Strategy

1. **Integration Tests (`WebGuiServerTests.cs`)**:
   - Write tests simulating `GET /api/live` verifying raw `live.txt` content retrieval.
   - Write tests simulating `POST /api/live` with valid DSL text verifying correct parameter updates and `live.txt` contents.
   - Write tests simulating `POST /api/live` with invalid DSL text asserting `400 Bad Request` status and validation error lists.
2. **Frontend Component Isolation**: Verify local reactivity of Vue components with mock store implementation.
