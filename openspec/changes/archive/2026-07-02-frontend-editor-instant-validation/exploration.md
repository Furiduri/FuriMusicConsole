## Exploration: frontend-editor-instant-validation

### Current State
Currently, `LiveEditor.vue` features a manual "Save & Compile" button that triggers the `save()` function to send the editor's current code to the backend. The textarea has standard Tailwind styling with a cyan border on focus. If compilation errors occur, they are stored in `store.state.validationErrors` and displayed in an errors block, but the textarea style does not visually change.

On the backend, `WebGuiServer.cs` exposes `POST /api/live` to handle updates. It parses the incoming DSL content via `DslParser.Parse(body)`. If the parsing fails (`!result.Success || result.Errors.Count > 0`), the backend returns a `400 Bad Request` status code along with the list of errors, and exits early without updating the sequencer, mixer, ADSR, or writing the invalid content to the file.

### Affected Areas
- `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue` — To add triggers for automatic compilation/saving (`@blur` and `@keydown.enter`) and dynamically apply classes when validation errors are present.

### Approaches
1. **Direct Keyboard and Blur Bindings with Reactive Border Styling**
   - Bind `@blur="save"` and `@keydown.enter="save"` (or `@keydown.enter.ctrl="save"` to allow normal multi-line typing without triggering saves on every newline) on the textarea.
   - Dynamically bind the class attribute using Vue's `:class` syntax to swap the border classes based on `validationErrors.length > 0`.
   - Pros: Highly responsive validation and clear visual feedback for compiler errors.
   - Cons: Typing `Enter` to create a new line in a textarea is standard behavior; using `@keydown.enter` directly will trigger compile and prevent or interrupt standard line breaks unless we specifically want this behavior or use a modifier like `.ctrl` or `.shift`.
   - Effort: Low

### Recommendation
Implement dynamic styling using `:class` bound to `validationErrors.length > 0` to apply `border-red-500 focus:border-red-500 ring-1 ring-red-500`.
For triggering, bind `@blur="save"` and `@keydown.enter="save"` (or `@keydown.enter.ctrl="save"` / `@keydown.enter.shift="save"` if maintaining multi-line editing capability is preferred). Since DSL code is often multi-line, using `@keydown.enter` directly might be too aggressive during typing, but if required strictly, we can bind it directly.

### Risks
- **Aggressive Saving on Enter**: In a standard `<textarea>`, pressing `Enter` creates a new line. Binding `@keydown.enter` to compile/save directly may trigger validation errors mid-sentence before the user finishes their line or prevent standard text entry. If we want standard newline editing, using `@keydown.enter.ctrl="save"` or `@keydown.enter.shift="save"` is safer, or we can handle `@keydown.enter` directly if the UX allows it.

### Ready for Proposal
Yes — The frontend changes are clear, and backend validation behavior is confirmed safe.
