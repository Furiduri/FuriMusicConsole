# Tasks: Frontend Layout Refactoring & SSP Slots

## Review Workload Forecast

Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: size-exception
400-line budget risk: Medium

# Tasks: Frontend Layout Refactoring & SSP Slots

## Review Workload Forecast

Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: size-exception
400-line budget risk: Medium

## Phase 1: Foundation
1.1 [x] Add `connectionStatus` reactive property to `store.ts` state (initial: `'disconnected'`).
1.2 [x] Update `setupSse()` in `store.ts` to set status to `'connecting'`.
1.3 [x] Configure SSE callbacks in `store.ts` (`onopen` -> `'connected'`, `onerror` -> `'connecting'`).
1.4 [x] Update `closeSse()` to set state to `'disconnected'`.

## Phase 2: Core Implementation
2.1 [x] Refactor connection badge in `App.vue` header to read `store.state.connectionStatus` reactively with specific tailwind classes: Green for connected, amber + pulse for connecting, red for disconnected.
2.2 [x] Modify `App.vue` layout grid into a 1/4 Sidebar (column span 1) and 3/4 Main Panel (column span 3).
2.3 [x] Implement sidebar navigation tabs in `App.vue` supporting switching active component views: `'master'`, `'soundbank'`, `'adsr'`, `'macro'`, `'editor'`.
2.4 [x] Render `<StepSequencer />` in the Main panel of `App.vue`.
2.5 [x] Add 8 slot rows (`slot(0)` through `slot(7)`) at the bottom of the sequencer grid in `StepSequencer.vue` labeled "Slot 0"..."Slot 7" with Amber styling.
2.6 [x] Bind click events in `StepSequencer.vue` to call `store.toggleStep(step - 1, 'slot(x)')` for slot rows.
2.7 [x] Consolidate "Export WAV" and "Export DSL" buttons in `TextMacro.vue` into a unified dropdown menu that handles click outside/blur events.

## Phase 3: Testing & Verification
3.1 [x] Launch CLI server and open Web UI to verify SSE connection status indicator transitions reactively.
3.2 [x] Program sequencer slot cells and verify payload correctly toggles slots in active state.
3.3 [x] Run solution-wide test suite using C# CLI command: `dotnet test`.

## Phase 4: Cleanup
4.1 [x] Remove deprecated buttons/styling from `App.vue` and `TextMacro.vue`.
4.2 [x] Build production frontend code (`npm run build` in `src/FuriMusicConsole.CLI/Web/client`) to confirm zero TS or bundler warnings.
