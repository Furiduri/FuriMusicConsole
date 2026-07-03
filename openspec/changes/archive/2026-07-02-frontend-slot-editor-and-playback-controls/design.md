# Technical Design: Frontend Slot Editor & Playback Controls

This design documents the implementation details for extending the C# .NET 10 API and Vite/Vue 3 client to support slot editing and real-time playback controls.

## 1. Technical Approach

The implementation will introduce:
1. **Query-based Slot Endpoints**: GET/POST `/api/live` endpoints supporting a `slot` parameter, which handles retrieving, validation parsing, nesting depth checks, and updating slots.
2. **Playback Action Dispatching**: Extending `POST /api/state` with an `action` body attribute targeting play, pause, and stop controls.
3. **Reactive Slot and Playback State**: Enhancing Vue state in `store.ts` to manage the currently selected edit target (`currentEditedSlot`), track `isPlaying`, update API requests, and coordinate UI behaviors.

```mermaid
sequenceDiagram
    participant UI as Vue UI (StepSequencer / SoundBank)
    participant Store as store.ts
    participant Server as WebGuiServer (C#)
    participant AP as AudioPlayer

    UI->>Store: fetchLiveDsl(slotIdx)
    Store->>Server: GET /api/live?slot=idx
    Server-->>Store: return DSL text
    Store-->>UI: set localDsl

    UI->>Store: play() / pause() / stop()
    Store->>Server: POST /api/state { action: "play" }
    Server->>AP: Play() / Pause() / Stop()
    Server-->>Store: Broadcast state via SSE { isPlaying }
    Store-->>UI: Update active playback indicators
```

## 2. API Contracts & Behavior

### 2.1 GET `/api/live`
* **Query Parameter**: `slot` (integer, optional, `0-15`).
* **Behavior**:
  * If `slot` is missing/null, return default `live.txt` content.
  * If `slot` is present:
    * Validate index bounds `0-15`. Return `400` if invalid.
    * Query `_audioPlayer.GetSlot(slotIdx)`.
    * If `slot.Type == SoundSlotType.Dsl`, return its `DslContent` as `text/plain`.
    * If `slot.Type == SoundSlotType.Wav` or `SoundSlotType.Empty`, return empty string (`""`).

### 2.2 POST `/api/live`
* **Query Parameter**: `slot` (integer, optional, `0-15`).
* **Behavior**:
  * If `slot` is missing/null, update `live.txt` and master sequencer/synth properties as usual.
  * If `slot` is present:
    * Read plain text body.
    * Parse using `DslParser.Parse(body)`. If validation fails, return `400 Bad Request` with parsed errors.
    * Check nesting depth using:
      ```csharp
      int depth = DslParser.GetNestingDepth(
          body,
          idx => _audioPlayer.GetSlot(idx).DslContent,
          path => { try { return File.ReadAllText(path); } catch { return null; } },
          new HashSet<string>()
      );
      ```
      If nesting depth > 3, return `400 Bad Request` indicating depth exceeded.
    * Update slot: `_audioPlayer.SetSlot(slotIdx, new SoundSlot(body))`.
    * Trigger state broadcast and return `200 OK` JSON.

### 2.3 Playback State & POST `/api/state`
* **`GetStateJson()` Update**: Append `isPlaying = _audioPlayer.IsPlaying` to the serialized state.
* **POST `/api/state` Actions**:
  * Parse JSON property `"action"`.
  * If `"play"`, call `_audioPlayer.Play()`.
  * If `"pause"`, call `_audioPlayer.Pause()`.
  * If `"stop"`, call `_audioPlayer.Stop()`.

---

## 3. Frontend Architecture Changes

### 3.1 Vue Store (`store.ts`)
* **State Additions**:
  * `currentEditedSlot: number | null` (where `null` represents the master `live.txt`).
  * `isPlaying: boolean` synced via SSE message handler (`state.isPlaying = data.isPlaying`).
* **Methods**:
  * `fetchLiveDsl(slot?: number)`: Modifies Axios GET target to `/api/live` containing query parameter `slot` if provided. Sets `currentEditedSlot` to requested slot index.
  * `saveLiveDsl(content: string, slot?: number)`: Target POST `/api/live` with query parameter `slot`.
  * `play()`, `pause()`, `stop()`: Dispatches requests like `postState({ action })`.

### 3.2 UI Component Integrations

* **`StepSequencer.vue`**:
  * Render play/pause button (toggle) and a reset/stop button near the title headers.
  * Bind double-click (`@dblclick`) on the Row headers ("Slot 0" through "Slot 7") to:
    1. Set the active tab in `App.vue` to `editor` (Live Editor).
    2. Invoke `store.fetchLiveDsl(slotIdx)` with the target slot index.
* **`SoundBank.vue`**:
  * Add a button next to each slot item labeled "Edit". Clicking the button triggers `store.fetchLiveDsl(slotIdx)` and redirects active view to the Live Editor tab.
* **`LiveEditor.vue`**:
  * Dynamically compute the editor panel header:
    * If `currentEditedSlot` is `null`: `"📝 Live DSL Editor (live.txt)"`
    * If `currentEditedSlot` is a number: `"📝 Slot " + currentEditedSlot + " Editor"` (can include filename if slot holds a loaded script name, else default to slot index).

---

## 4. Testing Strategy

1. **Unit Tests (C#)**:
   * Write tests in `FuriMusicConsole.Tests` confirming GET/POST logic with various slot indices, empty slot fallback, and nesting limits.
2. **Integration Tests**:
   * Verify SSE payload delivery contains `isPlaying`.
   * Simulate POST action commands (`play`/`pause`/`stop`) and assert `IsPlaying` toggles.
