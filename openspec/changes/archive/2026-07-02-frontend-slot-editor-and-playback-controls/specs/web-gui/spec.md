# Delta Spec: Web GUI (Slot Editor & Playback Controls)

This delta specification modifies the existing `web-gui` capability to support slot-specific live-coding, playback control action commands, and associated UI interactions.

## Modified Requirements

### API Endpoints
* **REQ-WEB-04 (MODIFIED)**: The server MUST expose a `POST` endpoint at `/api/state` accepting JSON payloads containing updated synthesizer parameters or playback action commands (`play`, `pause`, `stop`).
* **REQ-WEB-05 (MODIFIED)**: When `/api/state` receives a valid update, the server MUST update the active synthesizer parameters or execute the action command (`play`, `pause`, or `stop`), and write the new parameter state back to the root `live.txt` file.
* **REQ-WEB-13 (MODIFIED)**: The server MUST expose a `GET` endpoint at `/api/live`. If a `slot` query parameter is provided (e.g., `?slot=X` where X is 0-7), the server MUST return the target SoundSlot's DSL content. Otherwise, it MUST return the raw DSL content of the active `live.txt`.
* **REQ-WEB-14 (MODIFIED)**: The server MUST expose a `POST` endpoint at `/api/live` accepting incoming DSL text. If a `slot` query parameter is provided (e.g., `?slot=X`), the server MUST validate the DSL, save it to the target SoundSlot, and hot-reload it. Otherwise, it MUST write the DSL to `live.txt` and hot-reload.
* **REQ-WEB-15 (MODIFIED)**: When `/api/live` receives a payload, the server MUST validate the incoming DSL text. If the DSL is invalid, the server MUST return HTTP 400 Bad Request with a list of validation errors. If valid, the server MUST save the content to the target SoundSlot or `live.txt`, update the cached write-hash (for `live.txt` updates), and hot-reload the active sequencer and audio state.

### UI Requirements
* **REQ-WEB-19 (ADDED)**: Double-clicking slot headers in the Step Sequencer Pattern (SSP) or clicking "Edit" in the SoundBank MUST open the LiveEditor and focus the target slot.
* **REQ-WEB-20 (ADDED)**: The Step Sequencer Pattern (SSP) MUST display playback control buttons for play, pause, and reset/stop.

## Scenarios

### Scenario 2: Remote Parameter/Action Update and Persistence (MODIFIED)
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

### Scenario 7: Retrieving Raw and Slot-Specific DSL (MODIFIED)
* **Given** the web server is listening
* **When** a client sends a `GET` request to `/api/live` without query parameters
* **Then** the server MUST return HTTP 200 containing the raw text content of `live.txt`
* **When** a client sends a `GET` request to `/api/live?slot=2`
* **Then** the server MUST return HTTP 200 containing the DSL content stored in SoundSlot 2

### Scenario 8: Updating Valid DSL and Reloading State (MODIFIED)
* **Given** the web server is listening
* **When** a client sends a `POST` request to `/api/live` with valid DSL content and no query parameters
* **Then** the server MUST lock `live.txt`, write the updated DSL content, update the cached write-hash, hot-reload the state, and return HTTP 200 Success
* **When** a client sends a `POST` request to `/api/live?slot=3` with valid DSL content
* **Then** the server MUST validate the DSL, save the content to SoundSlot 3, hot-reload the sequencer state, and return HTTP 200 Success

### Scenario 12: UI Slot Navigation and Controls (ADDED)
* **Given** the Web UI is active and the SSP is visible
* **When** a user double-clicks slot header 4 in the SSP or clicks Edit on slot 4 in the SoundBank
* **Then** the LiveEditor MUST open and focus slot 4
* **And** the LiveEditor MUST retrieve and display the DSL content of slot 4 using GET `/api/live?slot=4`
* **When** a user clicks the play, pause, or reset buttons in the SSP controls
* **Then** the Web UI MUST transmit the corresponding state update to `/api/state`
