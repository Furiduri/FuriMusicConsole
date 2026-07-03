# Delta Spec: Web GUI - Frontend Restructure

## Intent
Restructure the web server to host and serve the static files produced by the Vite frontend build system rather than a monolithic embedded HTML string, and support dev-mode proxying.

## Requirements

### HTTP Server and Static Files

* **MODIFIED REQ-WEB-02**: The server MUST host and serve static files from the Vite static client output (`dist/`) folder.
  * *Original REQ-WEB-02*: The server MUST host and serve static files for a Single Page App (SPA) featuring a dark-mode visualizer interface.

* **ADDED REQ-WEB-10**: The server MUST serve `dist/index.html` when a client requests the root path `/`.
* **ADDED REQ-WEB-11**: The server MUST serve static assets (such as `.js` and `.css` files) with correct MIME/Content-Type headers (e.g., `application/javascript` for `.js`, `text/css` for `.css`).
* **ADDED REQ-WEB-12**: The server MUST support routing or proxying requests to a Vite development server when running in development mode.

## Scenarios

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
