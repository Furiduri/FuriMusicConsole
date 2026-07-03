# Tasks: Frontend Editor Enter Focus Retention

## Review Workload Forecast

Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: size-exception
400-line budget risk: Low

---

## Phases of Tasks

### Phase 1: Foundation & Setup
* [x] **1.1** Verify the environment state and ensure all current tests pass.
  * Run backend tests: `dotnet test bootstrap-music-synthesizer.slnx`
  * Verify client directory exists: `src/FuriMusicConsole.CLI/Web/client`

### Phase 2: Core Implementation
* [x] **2.1** Modify `handleEnter` inside `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue`.
  * Open the file and locate `handleEnter(e: KeyboardEvent)`.
  * Remove the following lines of code that cause the textarea element to lose focus:
    ```typescript
    if (e.target) {
      (e.target as HTMLTextAreaElement).blur()
    }
    ```
  * Ensure `e.preventDefault()` and `save()` remain intact inside the check `if (!e.shiftKey)`.

### Phase 3: Testing & Verification
* [x] **3.1** Run the frontend compilation checks to verify TypeScript and bundling build successfully.
  * Command: `cd src/FuriMusicConsole.CLI/Web/client; npm run build`
  * Confirm there are no TypeScript syntax or configuration compiler errors.
* [x] **3.2** Run backend tests to verify no regressions were introduced.
  * Command: `dotnet test bootstrap-music-synthesizer.slnx`
* [x] **3.3** Manual Verification:
  * Start the interactive server: `dotnet run --project src/FuriMusicConsole.CLI`
  * Navigate to `http://localhost:5080/` in the browser.
  * Focus the Live Editor, type valid/invalid DSL instructions, and press Enter.
  * Confirm that changes are saved/compiled, but the editor cursor and focus remain active in the textarea.
  * Confirm that pressing Shift+Enter inserts a new line without triggering save.

### Phase 4: Cleanup
* [x] **4.1** Review local changes via `git diff` to ensure only the intended lines in `LiveEditor.vue` were modified.
