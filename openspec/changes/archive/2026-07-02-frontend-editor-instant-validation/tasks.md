# Tasks: Frontend Editor Instant Validation

## Review Workload Forecast

Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: size-exception
400-line budget risk: Low

## Phase 1: Foundation
1.1 [x] Verify the current implementation of `LiveEditor.vue` and `store.ts` to ensure `saveLiveDsl` correctly updates `validationErrors` state on compilation error.

## Phase 2: Core Implementation
2.1 [x] Implement `@keydown.enter` event handler (`handleEnter`) in `LiveEditor.vue` to save the DSL code when pressed without Shift, calling `event.preventDefault()` and blurring the target textarea.
2.2 [x] Implement `@blur` event handler (`handleBlur`) in `LiveEditor.vue` to trigger `save()` when focus is lost.
2.3 [x] Bind the `@blur` and `@keydown.enter` events to the `<textarea>` element.
2.4 [x] Bind a dynamic Vue `:class` object/array on the `<textarea>` to apply red border styling (`border-red-500 focus:border-red-500 focus:ring-red-500`) when `validationErrors.length > 0`.

## Phase 3: Testing
3.1 [x] Manually verify that editing the DSL in `LiveEditor.vue` and clicking outside triggers a save request to the server, and returns validation status.
3.2 [x] Manually verify that pressing Enter without Shift triggers a save and blurs the editor, while Shift+Enter inserts a newline.
3.3 [x] Manually verify that typing invalid DSL code triggers validation error messages and outlines the textarea with a red border.
3.4 [x] Manually verify that fixing the DSL code and re-compiling removes the red border.

## Phase 4: Cleanup
4.1 [x] Verify client build succeeds with no compile warnings or errors using npm run build if appropriate, or checking the CLI dev proxy console.
