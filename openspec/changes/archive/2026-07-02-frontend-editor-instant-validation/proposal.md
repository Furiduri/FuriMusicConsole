# Proposal: Frontend Editor Instant Validation

## Intent
Make the DSL Live Editor save and validate in real-time, highlighting errors with a red border on the textarea, while ensuring the engine maintains the last successful version during edits.

## Scope
### In Scope
- Bind `@blur` and `@keydown.enter` (with Shift+Enter for newlines) to trigger compilation and saving in `LiveEditor.vue`.
- Dynamically style the textarea border with red coloring when validation errors are present in the response.
- Verify backend validation rejects invalid DSL saves and retains the last functional state.

### Out of Scope
- Real-time collaborative multi-user editing.

## Capabilities
### Modified Capabilities
- `web-gui`: Support real-time DSL saving/compilation trigger from client and error status reporting.

## Approach
Key and focus bindings in the Vue client component (`LiveEditor.vue`). The component will send save requests on blur and Enter, receive the compilation result, and dynamically toggle a CSS validation error class (applying a red border) based on the return status.

## Affected Areas
- `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue`

## Risks
- Unintended save loops or keyboard conflicts (resolved by ensuring Shift+Enter allows new lines).

## Rollback Plan
Revert changes to `LiveEditor.vue` via git checkout/revert.

## Dependencies
- Backend DSL parsing and validation API must return detailed error states.

## Success Criteria
1. Pressing Enter (without Shift) or blurring the editor textarea triggers a save and validation check.
2. An invalid DSL input shows a red border on the textarea.
3. The backend does not overwrite the running synthesizer state with an invalid DSL parse.
