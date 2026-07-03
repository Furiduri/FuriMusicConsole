# Spec: Web GUI

## Intent
Provide a built-in web interface for control, visualization, and live-coding of the synthesizer using an embedded HTTP server, a Single Page App (SPA) interface, and SSE (Server-Sent Events) synchronization.

## Requirements

### HTTP Server and Static Files
* **REQ-WEB-01**: The system MUST launch an embedded HTTP server listening on `http://localhost:5080/`.
* **REQ-WEB-02**: The server MUST host and serve static files from the Vite static client output (`dist/`) folder.
* **REQ-WEB-03**: The server MUST initialize on startup on a background thread and shutdown gracefully when the CLI application exits.

### API Endpoints
* **REQ-WEB-04**: The server MUST expose a `POST` endpoint at `/api/state` accepting JSON payloads containing updated synthesizer parameters.
* **REQ-WEB-05**: When `/api/state` receives a valid update, the server MUST update the active synthesizer parameters and write the new state back to the root `live.txt` file.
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
* **REQ-WEB-13**: The server MUST expose a `GET` endpoint at `/api/live` that returns the raw DSL content of the active `live.txt`.
* **REQ-WEB-14**: The server MUST expose a `POST` endpoint at `/api/live` that accepts incoming DSL text.
* **REQ-WEB-15**: When `/api/live` receives a payload, the server MUST validate the incoming DSL text. If the DSL is invalid, the server MUST return HTTP 400 Bad Request with a list of validation errors. If valid, the server MUST lock the file, write the content, update the cached write-hash, and hot-reload the active sequencer and audio state.
* **REQ-WEB-16**: The Web UI MUST provide a live editor component to view/edit this text and display validation errors returned by the server.

### Sequencer Slots and SSE UI Status
* **REQ-WEB-17**: The Step Sequencer Pattern MUST support programming slots (slot(0) through slot(7)) in addition to notes.
* **REQ-WEB-18**: The Web UI MUST display a reactive SSE connection indicator reflecting active, connecting, and closed states.

## Scenarios

### Scenario 1: Accessing the SPA Interface
* **Given** the synthesizer application is running
* **When** a user navigates to `http://localhost:5080/` in a browser
* **Then** the server MUST return HTTP 200 with the SPA visualizer interface

### Scenario 2: Remote Parameter Update and File Persistence
* **Given** the web server is listening
* **When** a client sends a `POST` request to `/api/state` with JSON `{"bpm": 130}`
* **Then** the active synthesizer tempo MUST be updated to 130 BPM
* **And** the server MUST write `bpm 130` to `live.txt`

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

### Scenario 7: Retrieving Raw DSL via API
* **Given** the web server is listening and `live.txt` contains valid DSL instructions
* **When** a client sends a `GET` request to `/api/live`
* **Then** the server MUST return HTTP 200 containing the raw text content of `live.txt`

### Scenario 8: Updating Valid DSL and Reloading State
* **Given** the web server is listening
* **When** a client sends a `POST` request to `/api/live` with valid DSL content
* **Then** the server MUST lock `live.txt`, write the updated DSL content, update the cached write-hash, and hot-reload the active sequencer/audio state
* **And** the server MUST return HTTP 200 Success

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
