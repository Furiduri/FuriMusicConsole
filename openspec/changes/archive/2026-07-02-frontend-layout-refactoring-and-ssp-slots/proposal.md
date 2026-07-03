# Change Proposal: Frontend Layout Refactoring & SSP Slots

## Intent
Redesign the Web UI layout to focus on the Step Sequencer Pattern (SSP) as the primary view, placing other components in a configurable sidebar. Additionally, support Sound Bank slot selection directly within the sequencer grid, group export actions into a cohesive dropdown, and integrate a reactive SSE connection status indicator.

## Scope
- **In Scope:**
  - Create a two-column layout split: a main panel (3/4 width) for the Step Sequencer Pattern and a collapsible sidebar (1/4 width) for other components.
  - Implement sequencer rows for Sound Bank slots `slot(0)` through `slot(7)` with distinct amber styling.
  - Consolidate export controls (WAV, active loops, DSL) into a unified dropdown button.
  - Add reactive SSE connection status tracking in `store.ts` and display it in the header.
- **Out of Scope:**
  - Real-time MIDI input mapping.
  - Implementing audio engines or C# DSP logic modifications (this is UI-only).

## Capabilities
- **Modified Capabilities:**
  - `web-gui`: Support layout toggle sidebar, Sound Bank slot selection per sequencer row, single dropdown exporter, and SSE status visualization.

## Approach
1. **State Store (`store.ts`):** Add SSE connection states (connected, connecting, disconnected). Support triggering actions and exports.
2. **Layout & Grid (`App.vue` & Sequencer Components):** Implement CSS grid split. Bind rows to slot indexes (0 to 7). Apply amber accent themes for slot lines.
3. **Control Actions (`ExportDropdown.vue` & Header):** Refactor the header to display connection health badges and host the new Export dropdown.

## Affected Areas
- `src/FuriMusicConsole.CLI/Web/client/src/store.ts` (state modifications)
- `src/FuriMusicConsole.CLI/Web/client/src/App.vue` (layout split)
- `src/FuriMusicConsole.CLI/Web/client/src/components/*` (sequencer rows, export controls, status)

## Risks & Mitigations
- **Risk:** Sidebar components might overflow on smaller screens.
  - *Mitigation:* Apply standard responsive flex wrapping or overflow-y styling.
- **Risk:** SSE connection alerts might cause excessive UI re-renders if connections flicker.
  - *Mitigation:* Debounce store state updates on event-source state changes.

## Rollback Plan
- Revert the files under `src/FuriMusicConsole.CLI/Web/client/` using git back to the head commit.

## Success Criteria
- Sequencer grid shows 8 rows labeled `slot(0)` through `slot(7)` with amber highlights.
- Main panel takes 75% width, sidebar takes 25%.
- Connection status indicator turns green when SSE is open, amber when reconnecting, red when failed.
- Solution builds with zero warnings or errors.
