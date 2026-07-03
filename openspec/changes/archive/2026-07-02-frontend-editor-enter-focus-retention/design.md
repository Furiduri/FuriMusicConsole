# Design: Frontend Editor Enter Focus Retention

## Technical Approach
Currently, when a user is in the `LiveEditor.vue` component editing the DSL sequence, pressing `Enter` without `Shift` triggers the save and compile sequence but also calls `.blur()` on the textarea. This causes the text editor to lose focus, forcing the user to click back into the editor to continue typing.

The proposed change is to retain focus in the textarea by removing the `(e.target as HTMLTextAreaElement).blur()` call within `handleEnter`. The `save()` method will still run and update the state/save code.

## Architecture Decisions
* **Decision**: Remove `.blur()` on Enter press.
* **Rationale**: Provides a smoother live-coding flow where the user can trigger compilations via `Enter` while continuing to type seamlessly.
* **Alternative Considered**: Re-focusing the textarea after blur.
* **Alternative Rationale**: Re-focusing introduces unnecessary complexity and potential cursor placement jump issues. Simply removing `.blur()` is cleaner and directly achieves the desired behavior.

## Data Flow
No changes to existing data flow. When `Enter` (without `Shift`) is pressed:
1. `handleEnter(e)` is invoked.
2. `e.preventDefault()` prevents a newline from being inserted.
3. `save()` is called which triggers `saveLiveDsl(localDsl.value)` to post to `/api/live`.
4. The textarea retains focus.

## File Changes
### `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue`
Modify `handleEnter` to remove the `.blur()` logic:

```diff
 function handleEnter(e: KeyboardEvent) {
   if (!e.shiftKey) {
     e.preventDefault()
     save()
-    if (e.target) {
-      (e.target as HTMLTextAreaElement).blur()
-    }
   }
 }
```

## Testing Strategy
* **Manual Verification**: Launch the CLI application, navigate to the web editor, input DSL statements, press `Enter` without `Shift`, verify compilation/save is triggered, and confirm that cursor focus remains inside the text editor.
* **Automated Coverage**: As this is client-side event logic in a Vue component, verification is primarily manual or covered by existing integration tests if any. We will check if there are client-side test suites in the future if applicable.

## Open Questions
None.
