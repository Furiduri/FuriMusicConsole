# Design: Frontend Editor Instant Validation

This document outlines the technical approach to introducing instant validation and auto-saving behaviors directly inside the `LiveEditor.vue` component of the `FuriMusicConsole` web interface.

## 1. Technical Approach

We will enhance the existing `<textarea>` inside `LiveEditor.vue` by adding:
1. An event handler on Enter keypress/keydown that automatically saves and compiles the code when pressed without Shift.
2. An event handler on the `blur` event that automatically saves/compiles when the user focuses away from the editor.
3. A dynamic CSS class binding that highlights the textarea border in red if compile or validation errors exist in the state.

Crucially, the backend's current validation behavior remains untouched: it returns a `400 Bad Request` containing compilation error messages when compiling invalid DSL. In this scenario, the synthesis engine continues to play the last valid compilation, and the client displays the error messages block.

## 2. Architecture Decisions

### 2.1 Event Handling
* **Decision**: Implement `@keydown.enter` rather than `@keypress.enter`.
* **Rationale**: `keydown` consistently fires before the browser inserts a newline character, making `event.preventDefault()` reliable for blocking newlines.
* **Alternative**: Rely on manual save buttons only.
* **Tradeoff**: Auto-saving on Blur/Enter increases usability and enables instant validation, but fires more save requests to the backend. This is acceptable since the C# backend compilation is extremely lightweight.

### 2.2 Textarea Blurring
* **Decision**: Explicitly blur the textarea element when saving on Enter.
* **Rationale**: Blurring provides clear visual feedback to the user that editing has finished and compile is occurring, matching standard IDE validation behaviors.

## 3. Data Flow

```mermaid
sequenceDiagram
    participant User as User (Textarea)
    participant Component as LiveEditor.vue
    participant Store as store.ts (saveLiveDsl)
    participant Server as WebGuiServer (POST /api/live)

    User->>Component: KeyDown (Enter) / Blur
    Note over Component: If Enter + Shift: Allow newline<br/>If Enter alone: preventDefault & blur
    Component->>Store: save()
    Store->>Server: HTTP POST /api/live (DSL text)
    alt Validation Successful
        Server-->>Store: 200 OK
        Store-->>Component: validationErrors = []
    else Validation Failed
        Server-->>Store: 400 Bad Request (errors JSON)
        Store-->>Component: validationErrors = [error details]
        Note over Component: Textarea turns red
    end
```

## 4. File Changes

### `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue`

1. **Template**: Update `<textarea>` attributes:
   * Remove static border and focus classes.
   * Bind dynamic classes with `:class` based on `validationErrors.length > 0`.
   * Add `@keydown.enter="handleEnter"` and `@blur="handleBlur"`.
2. **Script**: Implement `handleEnter` and `handleBlur` handlers:
   ```typescript
   function handleEnter(event: KeyboardEvent) {
     if (!event.shiftKey) {
       event.preventDefault()
       save()
       if (event.target instanceof HTMLTextAreaElement) {
         event.target.blur()
       }
     }
   }

   function handleBlur() {
     save()
   }
   ```

## 5. Interfaces & Contracts

No changes to existing API routes or state models are required.

* **API Endpoint**: `POST /api/live` (unchanged)
  * Payload: Plain text containing the DSL script.
  * Successful response: `200 OK`
  * Error response: `400 Bad Request` with `{ status: "error", errors: string[] }`
* **Client State**: `store.state.validationErrors` (unchanged)

## 6. Testing Strategy

* **Unit Testing**:
  * Verify that `LiveEditor.vue` renders with the correct default Tailwind classes.
  * Verify that when `validationErrors` has elements, the textarea has the red border classes.
  * Simulate a `keydown` event on the textarea with `key: 'Enter'`. Check that `event.preventDefault` is called if `shiftKey` is false, and not called if `shiftKey` is true.
  * Simulate a `blur` event on the textarea and ensure `save` is triggered.

## 7. Migration / Rollout

No migration or database changes are required.

## 8. Open Questions

None.
