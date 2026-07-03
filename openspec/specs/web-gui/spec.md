# Spec: Web GUI

## Intent
Provide a built-in web interface for control, visualization, and live-coding of the synthesizer using an embedded HTTP server, a Single Page App (SPA) interface, and SSE (Server-Sent Events) synchronization.

## Requirements

### HTTP Server and Static Files
* **REQ-WEB-01**: The system MUST launch an embedded HTTP server listening on `http://localhost:5080/`.
* **REQ-WEB-02**: The server MUST host and serve static files from the Vite static client output (`dist/`) folder.
* **REQ-WEB-03**: The server MUST initialize on startup on a background thread and shutdown gracefully when the CLI application exits.

### API Endpoints
* **REQ-WEB-04**: The server MUST expose a `POST` endpoint at `/api/state` accepting JSON payloads containing updated synthesizer parameters or playback action commands (`play`, `pause`, `stop`).
* **REQ-WEB-05**: When `/api/state` receives a valid update, the server MUST update the active synthesizer parameters or execute the action command (`play`, `pause`, or `stop`), and write the new parameter state back to the root `live.txt` file.
* **REQ-WEB-06**: The server MUST expose a `GET` endpoint at `/api/events` to establish a Server-Sent Events (SSE) connection pushing state updates to connected clients in real-time.

### Feedback Loop Prevention (Write-Hash Checking)
* **REQ-WEB-07**: The system MUST compute a cryptographic hash (e.g. MD5 or SHA256) of the content when writing state changes to `live.txt`.
* **REQ-WEB-08**: The system MUST cache the last written hash.
* **REQ-WEB-09**: When the file watcher detects a change in `live.txt`, the system MUST calculate the file hash and ignore the change if it matches the cached write-hash, preventing feedback loops.

### Static File and Proxy Extensions
* **REQ-WEB-10**: The server MUST serve `dist/index.html` when a client requests the root path `/`.
* **REQ-WEB-11**: The server MUST serve static assets (such as `.js` and `.css` files) with correct MIME/Content-Type headers (e.g., `application/javascript` for `.js`, `text/css` for `.css`).
* **REQ-WEB-12**: The server MUST support routing or proxying requests to a Vite development server when running in development mode.

### Live Editor and Raw DSL Access
* **REQ-WEB-13**: The server MUST expose a `GET` endpoint at `/api/live`. If a `slot` query parameter is provided (e.g., `?slot=X` where X is 0-7), the server MUST return the target SoundSlot's DSL content. Otherwise, it MUST return the raw DSL content of the active `live.txt`.
* **REQ-WEB-14**: The server MUST expose a `POST` endpoint at `/api/live` accepting incoming DSL text. If a `slot` query parameter is provided (e.g., `?slot=X`), the server MUST validate the DSL, save it to the target SoundSlot, and hot-reload it. Otherwise, it MUST write the DSL to `live.txt` and hot-reload.
* **REQ-WEB-15**: When `/api/live` receives a payload, the server MUST validate the incoming DSL text. If the DSL is invalid, the server MUST return HTTP 400 Bad Request with a list of validation errors. If valid, the server MUST save the content to the target SoundSlot or `live.txt`, update the cached write-hash (for `live.txt` updates), and hot-reload the active sequencer and audio state.
* **REQ-WEB-16**: The Web UI MUST provide a live editor component to view/edit this text and display validation errors returned by the server.
  * **REQ-WEB-16-A**: The live editor textarea MUST submit and compile the DSL content to the server when the textarea loses focus (blur).
  * **REQ-WEB-16-B**: The live editor textarea MUST submit and compile the DSL content to the server when the user presses Enter (without the Shift key held). Pressing Shift+Enter MUST instead insert a newline. Additionally, when Enter (without Shift) is pressed, the textarea MUST NOT lose focus (focus MUST be retained).
  * **REQ-WEB-16-C**: If validation errors are present in the editor state, the textarea MUST be styled with a red border to visually indicate the error condition.

### Sequencer Slots and SSE UI Status
* **REQ-WEB-17**: The Step Sequencer Pattern MUST support programming slots (slot(0) through slot(7)) in addition to notes.
* **REQ-WEB-18**: The Web UI MUST display a reactive SSE connection indicator reflecting active, connecting, and closed states.

### UI Requirements
* **REQ-WEB-19**: Double-clicking slot headers in the Step Sequencer Pattern (SSP) or clicking "Edit" in the SoundBank MUST open the LiveEditor and focus the target slot.
* **REQ-WEB-20 (MODIFIED)**: The Step Sequencer card header MUST house the playback control buttons (play, pause, stop) as well as the Export (WAV / DSL) and Clear controls.
* **REQ-WEB-21**: The Text-to-Sound Macro control MUST support a target selection interface allowing the user to select either "Master" or a specific SoundSlot (from 0 to 7) as the macro's target.
* **REQ-WEB-22**: The system MUST support recursive pattern flattening. When exporting DSL, any step triggers referencing a nested slot (e.g. `slot(X)`) MUST be recursively expanded into their corresponding standard notes based on that slot's programmed steps.
* **REQ-WEB-23 (MODIFIED)**: The sequencer playback MUST loop dynamically. The loop start MUST be 0 and the loop end MUST be at least 16 (or higher if the last active step exceeds index 15).
* **REQ-WEB-24**: The WAV export function MUST render the actual sequencer audio output corresponding to the programmed pattern and save it, ensuring it contains generated synthesizer audio and not silence.
* **REQ-WEB-25 (ADDED)**: The step reader MUST process `"r"` note values as a clean rest/silence, releasing active envelopes.
* **REQ-WEB-26 (ADDED)**: The StepSequencer grid in the Web UI MUST display a "Rest" row allowing users to program rests at specific steps.

## Scenarios

### Scenario 1: Accessing the SPA Interface
* **Given** the synthesizer application is running
* **When** a user navigates to `http://localhost:5080/` in a browser
* **Then** the server MUST return HTTP 200 with the SPA visualizer interface

### Scenario 2: Remote Parameter/Action Update and Persistence
* **Given** the web server is listening
* **When** a client sends a `POST` request to `/api/state` with JSON `{"bpm": 130}`
* **Then** the active synthesizer tempo MUST be updated to 130 BPM
* **And** the server MUST write `bpm 130` to `live.txt`
* **When** a client sends a `POST` request to `/api/state` with JSON `{"command": "play"}`
* **Then** the sequencer/audio playback MUST start playing
* **When** a client sends a `POST` request to `/api/state` with JSON `{"command": "pause"}`
* **Then** the sequencer/audio playback MUST pause at the current step
* **When** a client sends a `POST` request to `/api/state` with JSON `{"command": "stop"}`
* **Then** the sequencer/audio playback MUST stop and reset the cursor position

### Scenario 3: Feedback Loop Prevention
* **Given** the server has just written a new configuration to `live.txt` and cached its hash
* **When** the file watcher detects the modification event on `live.txt`
* **Then** the watcher MUST compare the file's current hash with the cached write-hash
* **And** the file watcher MUST skip triggering a reload since the hashes match

### Scenario 4: Accessing the SPA Root Path
* **Given** the synthesizer application is running in production mode
* **And** the `dist/index.html` file exists
* **When** a user sends a `GET` request to `http://localhost:5080/`
* **Then** the server MUST return HTTP 200 with the content of `dist/index.html`

### Scenario 5: Serving Static Assets with Correct MIME Types
* **Given** the synthesizer application is running in production mode
* **And** the `dist/` folder contains static assets `main.js` and `index.css`
* **When** a user sends a `GET` request to `http://localhost:5080/main.js`
* **Then** the server MUST return HTTP 200 with the file content and a `Content-Type` header of `application/javascript`
* **When** a user sends a `GET` request to `http://localhost:5080/index.css`
* **Then** the server MUST return HTTP 200 with the file content and a `Content-Type` header of `text/css`

### Scenario 6: Dev-Mode Proxying
* **Given** the synthesizer application is configured in dev-mode targeting `http://localhost:5173`
* **When** a user sends a `GET` request to `http://localhost:5080/`
* **Then** the server MUST proxy the request to the Vite development server at `http://localhost:5173` and return the response

### Scenario 7: Retrieving Raw and Slot-Specific DSL
* **Given** the web server is listening
* **When** a client sends a `GET` request to `/api/live` without query parameters
* **Then** the server MUST return HTTP 200 containing the raw text content of `live.txt`
* **When** a client sends a `GET` request to `/api/live?slot=2`
* **Then** the server MUST return HTTP 200 containing the DSL content stored in SoundSlot 2

### Scenario 8: Updating Valid DSL and Reloading State
* **Given** the web server is listening
* **When** a client sends a `POST` request to `/api/live` with valid DSL content and no query parameters
* **Then** the server MUST lock `live.txt`, write the updated DSL content, update the cached write-hash, hot-reload the state, and return HTTP 200 Success
* **When** a client sends a `POST` request to `/api/live?slot=3` with valid DSL content
* **Then** the server MUST validate the DSL, save the content to SoundSlot 3, hot-reload the sequencer state, and return HTTP 200 Success

### Scenario 9: Rejecting Invalid DSL Updates
* **Given** the web server is listening
* **When** a client sends a `POST` request to `/api/live` with invalid DSL content
* **Then** the server MUST NOT modify `live.txt` or reload state
* **And** the server MUST return HTTP 400 Bad Request with a list of validation errors

### Scenario 10: Programming Step Sequencer Slots
* **Given** the step sequencer interface is loaded in the Web UI
* **When** a user programs a step using a slot from `slot(0)` through `slot(7)`
* **Then** the Step Sequencer Pattern MUST store and transmit the slot value instead of a standard note.

### Scenario 11: Reactive SSE Connection Status Indicator
* **Given** the Web UI is open in a browser
* **When** the SSE stream connection status changes between active, connecting, and closed
* **Then** the Web UI MUST display the corresponding state on the connection indicator reactively.

### Scenario 12: UI Slot Navigation and Controls
* **Given** the Web UI is active and the SSP is visible
* **When** a user double-clicks slot header 4 in the SSP or clicks Edit on slot 4 in the SoundBank
* **Then** the LiveEditor MUST open and focus slot 4
* **And** the LiveEditor MUST retrieve and display the DSL content of slot 4 using GET `/api/live?slot=4`
* **When** a user clicks the play, pause, or reset buttons in the SSP controls
* **Then** the Web UI MUST transmit the corresponding state update to `/api/state`

### Scenario 13: Instant Validation on Focus Loss (Blur)
* **Given** the Live Editor is open in the Web UI
* **When** the user edits the DSL content and clicks outside the textarea (triggering blur)
* **Then** the Web UI MUST send a `POST` request to `/api/live` with the updated DSL content to validate and compile

### Scenario 14: Instant Validation on Enter Key
* **Given** the Live Editor is focused in the Web UI
* **When** the user presses Enter without holding Shift
* **Then** the Web UI MUST intercept the keypress, prevent default newline insertion, and send a `POST` request to `/api/live` with the updated DSL content to validate and compile
* **And** the Live Editor textarea MUST NOT lose focus (it MUST retain input focus)
* **When** the user presses Shift+Enter
* **Then** a newline MUST be inserted into the textarea, and NO `POST` request is sent

### Scenario 15: Validation Error Styling
* **Given** the Live Editor has invalid DSL content and validation errors are returned by the server
* **When** the Web UI processes the validation error state
* **Then** the Live Editor textarea MUST be styled with a red border
* **When** the user fixes the errors and successfully compiles the DSL
* **Then** the red border styling MUST be removed from the textarea

### Scenario 16: Repositioned Controls in Sequencer Header
* **Given** the Web UI is loaded
* **When** viewing the Step Sequencer card
* **Then** the Export (WAV / DSL) and Clear buttons MUST be rendered inside the card header next to the playback controls

### Scenario 17: Text-to-Sound Macro Target Selection
* **Given** the Text-to-Sound Macro modal or control panel is open
* **When** a user selects "Slot 3" as the target and enters a text macro
* **Then** the system MUST apply the generated synthesizer parameters to SoundSlot 3 instead of the Master parameters

### Scenario 18: Recursive Pattern Flattening during DSL Export
* **Given** the step sequencer pattern has a step triggering `slot(1)` at step 4
* **And** `slot(1)` has standard notes programmed
* **When** the user triggers a DSL export
* **Then** the exported DSL text MUST expand the `slot(1)` trigger at step 4 recursively into its underlying standard note sequence

### Scenario 19 (MODIFIED): Dynamic Loop Playback with Fixed Minimum Bounds
* **Given** a sequence where the active steps do not exceed step index 15
* **When** sequencer playback is running
* **Then** the sequencer MUST loop dynamically between step 0 and step 16
* **Given** a sequence where the last active step is at index 20
* **When** sequencer playback is running
* **Then** the sequencer MUST loop dynamically between step 0 and step 21

### Scenario 20: WAV Export Generates Audio
* **Given** a programmed sequencer pattern with active note triggers
* **When** the user clicks the WAV Export button
* **Then** the server MUST render the synthesizer audio output matching the pattern
* **And** the downloaded WAV file MUST contain the rendered audio waveforms and MUST NOT be silence

### Scenario 21 (ADDED): Rest Note Step Trigger Processing
* **Given** a sequencer pattern containing the rest note `"r"`
* **When** the sequencer step reader processes the step containing the `"r"` note
* **Then** the system MUST process the step as a clean rest or silence and MUST release all active voice envelopes

### Scenario 22 (ADDED): Rest Row Display and Interaction
* **Given** the StepSequencer grid is loaded in the Web UI
* **When** a user views the grid interface
* **Then** the grid MUST display a "Rest" row alongside the pitch rows
* **When** the user programs a step in the "Rest" row
* **Then** the system MUST store the value as `"r"` for that step


