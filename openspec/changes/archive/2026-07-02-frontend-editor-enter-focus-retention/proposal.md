# Proposal: Live Editor Enter Key Focus Retention

## Intent
Retain keyboard focus in the DSL Live Editor textarea when the user presses `Enter` to save and compile, avoiding the automatic `.blur()` action that interrupts the typing flow.

## Scope
- **In Scope:** Modify the `handleEnter` or keypress handler in `LiveEditor.vue` to prevent blurring the textarea upon saving/compilation trigger.
- **Out of Scope:** Structural layout changes, CSS styling changes, or changes to how compilation/saving itself behaves.

## Capabilities
- **Modified Capabilities:**
  - `web-gui`: Retain active cursor/focus inside the DSL Live Editor textarea on submission.

## Approach
Identify the `handleEnter` or related event listener inside the `LiveEditor.vue` component. Remove the explicit `.blur()` call on the textarea element or modify the key listener logic so that focus is not programmatically removed when pressing `Enter` to compile.

## Affected Areas
- `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue`

## Risks
- **Low Risk:** Pressing `Enter` might trigger unwanted repeated saves if key repeating is not handled, but standard browser behavior for textareas should handle normal typing.

## Rollback Plan
Revert the change in `LiveEditor.vue` using git:
```bash
git checkout -- src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue
```

## Dependencies
- None.

## Success Criteria
- Open the CLI Web Interface editor.
- Type DSL commands and press `Enter` to compile.
- The DSL compiles, and the text cursor remains active inside the textarea (the textarea does not lose focus).
