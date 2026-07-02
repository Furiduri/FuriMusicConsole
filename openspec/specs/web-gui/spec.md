# Spec: Web GUI

## Intent
Provide a built-in web interface for control, visualization, and live-coding of the synthesizer using an embedded HTTP server, a Single Page App (SPA) interface, and SSE (Server-Sent Events) synchronization.

## Requirements

### HTTP Server and Static Files
* **REQ-WEB-01**: The system MUST launch an embedded HTTP server listening on `http://localhost:5080/`.
* **REQ-WEB-02**: The server MUST host and serve static files for a Single Page App (SPA) featuring a dark-mode visualizer interface.
* **REQ-WEB-03**: The server MUST initialize on startup on a background thread and shutdown gracefully when the CLI application exits.

### API Endpoints
* **REQ-WEB-04**: The server MUST expose a `POST` endpoint at `/api/state` accepting JSON payloads containing updated synthesizer parameters.
* **REQ-WEB-05**: When `/api/state` receives a valid update, the server MUST update the active synthesizer parameters and write the new state back to the root `live.txt` file.
* **REQ-WEB-06**: The server MUST expose a `GET` endpoint at `/api/events` to establish a Server-Sent Events (SSE) connection pushing state updates to connected clients in real-time.

### Feedback Loop Prevention (Write-Hash Checking)
* **REQ-WEB-07**: The system MUST compute a cryptographic hash (e.g. MD5 or SHA256) of the content when writing state changes to `live.txt`.
* **REQ-WEB-08**: The system MUST cache the last written hash.
* **REQ-WEB-09**: When the file watcher detects a change in `live.txt`, the system MUST calculate the file hash and ignore the change if it matches the cached write-hash, preventing feedback loops.

## Scenarios

### Scenario 1: Accessing the SPA Interface
* **Given** the synthesizer application is running
* **When** a user navigates to `http://localhost:5080/` in a browser
* **Then** the server MUST return HTTP 200 with the dark-mode SPA visualizer HTML page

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
