## Exploration: Frontend Layout Refactoring and SSP Slots

### Current State
Today, the UI features a static grid layouts with elements arranged in columns and rows directly:
- `App.vue` places `MasterSettings`, `AdsrEnvelope`, `SoundBank`, `LiveEditor`, `TextMacro`, and `StepSequencer` into standard Tailwind grid panels.
- `StepSequencer.vue` allows choosing notes from the A-Minor Pentatonic scale (`C6`, `A5`, `G5`, `E5`, `D5`, `C5`, `A4`, `G4`, `E4`, `D4`, `C4`, `A3`). It does not support selecting slots (`slot(0)` through `slot(7)`) from the Sound Bank.
- `TextMacro.vue` hosts separate buttons for exporting WAV and DSL, cluttering the bottom section.
- The SSE header status is static (hardcoded green indicator showing "Connected via SSE"). The underlying status is not dynamically monitored.

### Affected Areas
- `src/FuriMusicConsole.CLI/Web/client/src/store.ts` — needs to manage state for SSE connection status (`connectedStatus` enum) and make `eventSource` status reactive via callbacks.
- `src/FuriMusicConsole.CLI/Web/client/src/App.vue` — needs layout structure updates (sidebar menu, main visualization area, drawers/toggles).
- `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue` — needs grid row additions for `slot(0)` through `slot(7)` and visual styling separating them from notes.
- `src/FuriMusicConsole.CLI/Web/client/src/components/TextMacro.vue` — needs consolidated export dropdown buttons instead of separate buttons.
- `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs` — serves the legacy static dashboard page `GetDashboardHtml()`. If required by parity, the raw HTML dashboard should also be updated with the sidebar, slots, dropdown export, and dynamic SSE status indicator.

---

### Approaches

#### 1. SSP Grid Slots Implementation
We need to let users select either a Pentatonic scale note OR a sound slot (e.g. `slot(0)` to `slot(7)`) on each step cell.

* **Approach A: Unified Scrollable Grid**
  Add 8 new rows below/above the pentatonic notes. The label for these rows will be `slot(0)` through `slot(7)`. Toggling a cell on that row sets the step to `slot(i)` (specifically `slot(0)`, `slot(1)`, etc.).
  - *Pros:* Simple, direct visual layout alignment.
  - *Cons:* Slightly larger grid height, but easily manageable.
  - *Effort:* Low

---

#### 2. Layout Refactoring (Main Card & Sidebar)
We want to keep the `Step Sequencer Pattern` (SSP) card in the center and host all other sections (`Master Settings`, `Sound Bank`, `ADSR Envelope`, `Text-to-Sound Macro Generator`, `Live Editor`) in a sidebar toggle panel or drawers.

* **Approach A: Collapsible Sidebar Tabs**
  Keep the SSP centered, occupying the main dashboard area. Introduce a left/right sidebar with toggle buttons for each section. When clicked, it opens a sidebar drawer or panel showing the selected settings.
  - *Pros:* High readability, screen space optimization.
  - *Cons:* Needs clean toggle/active-tab state.
  - *Effort:* Medium

---

#### 3. Consolidated Export Dropdown
Replace separate WAV and DSL buttons with a single dropdown component.

* **Approach A: Floating Menu Dropdown**
  Use a relative container with an absolute-positioned dropdown menu toggle.
  - *Pros:* Sleek, reduces button clutter.
  - *Cons:* Requires click-outside listener or simple toggle state.
  - *Effort:* Low

---

#### 4. Real SSE Connection Status
Reflect `readyState` of SSE connection.

* **Approach A: Store-driven Connection Monitoring**
  Track `sseStatus` (`'connected' | 'connecting' | 'disconnected'`) in the reactive store. Update it inside `eventSource.onopen`, `eventSource.onerror`, and poll/check `eventSource.readyState`.
  - *Pros:* Highly accurate, instant visual feedback.
  - *Cons:* None.
  - *Effort:* Low

---

### Recommendation
1. **SSP Grid:** Append 8 rows under the Pentatonic notes labelled `slot(0)` through `slot(7)` with distinct styling (e.g. amber color scheme) to distinguish them from standard notes. Toggling will write the string `"slot(0)"`...`"slot(7)"` into the sequencer step array.
2. **Layout:** Split the page into a 3/4 main panel (always showing Step Sequencer at the core) and a 1/4 sidebar. The sidebar will contain tabs/toggles to load `Master Settings`, `Sound Bank`, `ADSR Envelope`, `Text-to-Sound Macro Generator`, and `Live Editor` either sequentially or in stacked drawers.
3. **Dropdown:** Use a single "Export Audio/DSL" dropdown menu inside the Macro Generator (or next to it).
4. **SSE Status:** Expose `connectionStatus` in `store.ts` and bind the header indicator class/text to it dynamically.

---

### Risks
- **SSE Fallback/Reconnection:** SSE will try to reconnect automatically on failure, shifting state from connected to connecting. The UI needs to handle this transition cleanly without page reloads.
- **Embedded Dashboard Parity:** The C# server embedded dashboard HTML in `WebGuiServer.cs` has its own client script. We must decide if we need to update that raw script as well or keep it simple.

### Ready for Proposal
Yes — The layout and SSP slots approach is well-defined. The next step is to write the proposal and implementation plans.
