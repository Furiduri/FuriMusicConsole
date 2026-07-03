# Spec Delta: Web GUI Live Editor

## Added Requirements

* **REQ-WEB-13**: The server MUST expose a `GET` endpoint at `/api/live` that returns the raw DSL content of the active `live.txt`.
* **REQ-WEB-14**: The server MUST expose a `POST` endpoint at `/api/live` that accepts incoming DSL text.
* **REQ-WEB-15**: When `/api/live` receives a payload, the server MUST validate the incoming DSL text. If the DSL is invalid, the server MUST return HTTP 400 Bad Request with a list of validation errors. If valid, the server MUST lock the file, write the content, update the cached write-hash, and hot-reload the active sequencer and audio state.
* **REQ-WEB-16**: The Web UI MUST provide a live editor component to view/edit this text and display validation errors returned by the server.

## Added Scenarios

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
