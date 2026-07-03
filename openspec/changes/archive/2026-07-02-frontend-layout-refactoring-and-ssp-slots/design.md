# Technical Design: Frontend Layout Refactoring & SSP Slots

This design documents the technical architecture, state store modifications, layout adjustments, and UI component behavior for implementing reactive SSE status tracking, sequencer Sound Bank slots, a sidebar layout, and consolidated export menus.

## 1. Technical Approach & Architecture

The application is a Vue 3 front-end connecting to a C# web server using SSE. The design focuses on zero-allocation and responsive reactivity.

```mermaid
graph TD
    Store[store.ts: reactive state] -->|Connection Status| Header[App.vue Header Badge]
    Store -->|Steps & Active Step| Seq[StepSequencer.vue]
    App[App.vue Layout] -->|Sidebar 25%| Tabs[Sidebar Tabs Controls]
    App -->|Main 75%| Seq
    Tabs -->|Active Tab Component| ActiveCard[Master/Sound/ADSR/Macro/Editor]
```

---

## 2. Component & Code Changes

### 2.1 State Store (`store.ts`)
*   **Property Added**: `connectionStatus: 'connected' | 'connecting' | 'disconnected'` (initial: `'disconnected'`).
*   **SSE Management**:
    *   `setupSse()` sets status to `'connecting'`.
    *   `eventSource.onopen` callback updates status to `'connected'`.
    *   `eventSource.onerror` callback updates status to `'connecting'`.
    *   `closeSse()` closes the channel and sets status to `'disconnected'`.

### 2.2 Header Connection Indicator (`App.vue`)
Refactor the connection badge to reactively read `store.state.connectionStatus` and apply styles:
*   `'connected'`: Green (`bg-emerald-500`, text `Connected`)
*   `'connecting'`: Amber (`bg-amber-500 animate-pulse`, text `Connecting...`)
*   `'disconnected'`: Red (`bg-rose-500`, text `Disconnected`)

### 2.3 Sidebar Layout Refactoring (`App.vue`)
The grid will split into a Sidebar (1/4 column, grid-col-span-1) and Main panel (3/4 column, grid-col-span-3):
*   **Sidebar Tabs**: A dynamic tab bar controlling `currentTab`:
    *   `'master'`: Master Settings
    *   `'soundbank'`: Sound Bank
    *   `'adsr'`: ADSR Envelope
    *   `'macro'`: Text-to-Sound Macro
    *   `'editor'`: Live Editor
*   **Main Panel**: Dedicated entirely to `<StepSequencer />`.

### 2.4 Step Sequencer Sound Bank Slots (`StepSequencer.vue`)
Append 8 rows representing `slot(0)` through `slot(7)` at the bottom of the scale grid.
*   **Labeling**: "Slot 0" through "Slot 7".
*   **Coloring**: Amber (`bg-amber-500`, shadow `#f59e0b`).
*   **Action**: Clicking a slot cell at index `s - 1` toggles `slot(x)` in `store.state.steps` using `store.toggleStep(s - 1, 'slot(x)')`.

### 2.5 Export Dropdown (`TextMacro.vue`)
Consolidate "Export WAV" and "Export DSL" buttons into a single button menu:
*   An "Export" main action button which reveals a dropdown menu.
*   Dropdown contains two menu options: "Export WAV" and "Export DSL".
*   Closes automatically on-click or blur.

---

## 3. Testing & Verification

*   **Unit Tests**: Verify `store.ts` correctly transitions state when `onopen`, `onerror`, and `closeSse` trigger.
*   **Manual UI Verification**: Verify grid selection correctly posts `slot(x)` payload, and the responsive sidebar tabs render cleanly.
