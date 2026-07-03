## Exploration: Focus Retention in Live Editor on Enter

### Current State
Currently, when editing the DSL code in the frontend editor and pressing `Enter` (without `Shift`), the `handleEnter` event handler prevents the default newline behavior, invokes `save()` to compile/save the code, and then calls `blur()` on the textarea element. This immediately removes focus from the editor, forcing the user to click back into the textarea to continue typing.

### Affected Areas
- `src/FuriMusicConsole.CLI/Web/client/src/components/LiveEditor.vue` — Contains `handleEnter` on lines 79-87, where `(e.target as HTMLTextAreaElement).blur()` is called.

### Approaches
1. **Remove `blur()` call inside `handleEnter`** — Remove the condition check and the call to `(e.target as HTMLTextAreaElement).blur()`.
   - Pros: Simple, retains focus in the textarea, allows fast iteration.
   - Cons: None.
   - Effort: Low

2. **Re-focus/keep focus programmatically** — Focus the element again or conditionally blur based on some configuration.
   - Pros: Allows reverting back if desired.
   - Cons: Adds unnecessary complexity.
   - Effort: Low

### Recommendation
Approach 1 is recommended. Removing the `blur()` call retains natural text area focus while correctly invoking the save and compile functionality.

### Risks
- None. The saving functionality will still trigger correctly on save/compile.

### Ready for Proposal
Yes — The change is straightforward and ready to proceed to the proposal/implementation phase.
