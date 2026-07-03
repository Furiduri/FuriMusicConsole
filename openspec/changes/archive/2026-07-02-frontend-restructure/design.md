# Design: Frontend Restructure (Vite + Vue + Tailwind v4)

This document details the technical design for moving from a single embedded HTML string to a modern, decoupled Single Page Application (SPA) frontend in `src/FuriMusicConsole.CLI/Web/client`.

## Technical Approach
Instead of serving a hardcoded HTML string, `WebGuiServer` will serve static assets from the Vue build directory (`client/dist`). To aid local development, a developer proxy mode will allow proxying non-API traffic directly to Vite's dev server (`localhost:5173`).

```mermaid
graph TD
    User([Browser Client]) -->|Requests / | Server[WebGuiServer.cs]
    Server -->|useDevProxy = true| DevServer[Vite Dev Server :5173]
    Server -->|useDevProxy = false| DistFolder[client/dist Directory]
    User -->|API /api/*| Server
```

---

## Architecture Decisions

### 1. Developer Tooling: Bidirectional Proxying
* **Decision**: Support both Vite proxying to C#, and C# proxying to Vite.
* **Alternative**: Only C# serves static files, requiring rebuilds during development.
* **Rationale**: C# proxying allows developers to use the single C# application port (`5080`) while retaining Hot Module Replacement (HMR) from Vite running on port `5173`. Conversely, Vite will proxy `/api` and `/api/events` (SSE) back to C# so that the UI can be run on `5173` directly.

### 2. Embedded Resource vs. Filesystem Serving
* **Decision**: Serve files directly from the filesystem (`client/dist`).
* **Alternative**: Embed build output as C# assembly resources.
* **Rationale**: Filesystem serving allows hot-swapping static assets without compiling the C# project, simplifying updates and frontend deployments.

### 3. Security (Path Traversal Prevention)
* **Decision**: Canonicalize the file request path and verify it starts within the target directory.
* **Rationale**: Prevent malicious query requests from accessing sensitive system files (e.g., `/../../etc/passwd` or `C:\windows\win.ini`).

---

## File Changes

| Path | Action | Description |
|---|---|---|
| [WebGuiServer.cs](file:///c:/Repos/FuriMusicConsole/src/FuriMusicConsole.CLI/Web/WebGuiServer.cs) | Modify | Serve files from `client/dist`, handle MIME mapping, path traversal checks, and proxying. |
| `src/FuriMusicConsole.CLI/Web/client/` | Create | Root directory for the Vue, Vite, Tailwind v4, and Axios application. |
| `src/FuriMusicConsole.CLI/Web/client/package.json` | Create | NPM package configuration. |
| `src/FuriMusicConsole.CLI/Web/client/vite.config.js` | Create | Vite config with proxy configured for `/api` and `/api/events` to `localhost:5080`. |
| `tests/FuriMusicConsole.Tests/WebGuiServerTests.cs` | Modify | Update unit and integration tests to verify static serving and MIME resolution. |

---

## Technical Specifications & Contracts

### 1. WebGuiServer Static File Serving
The routing table within `HandleRequest` will check if the path matches API routes first. If not, it falls back to serving static files or proxying:

```csharp
// Path Traversal Check
string safeRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "Web/client/dist"));
string requestPath = request.Url.AbsolutePath.TrimStart('/');
if (string.IsNullOrEmpty(requestPath)) requestPath = "index.html";

string fullPath = Path.GetFullPath(Path.Combine(safeRoot, requestPath));
if (!fullPath.StartsWith(safeRoot, StringComparison.OrdinalIgnoreCase))
{
    response.StatusCode = 403;
    response.Close();
    return;
}
```

### 2. Dev vs Production Switch
A new configuration property `UseDevProxy` and environment variable check `FURI_DEV_PROXY` will be added to the server. If active:
* Static file GET requests will be forwarded using `HttpClient` to `http://localhost:5173/`.
* If a request to the proxy fails, it returns a friendly error page indicating that the Vite server is offline.

### 3. MIME Mappings
Standard MIME types will be mapped by extension:
* `.html` -> `text/html; charset=utf-8`
* `.js`, `.mjs` -> `application/javascript`
* `.css` -> `text/css`
* `.ico` -> `image/x-icon`
* `.png` -> `image/png`
* `.svg` -> `image/svg+xml`

---

## Testing Strategy
1. **MIME Mapping Tests**: Add unit tests in `WebGuiServerTests` mapping test requests and asserting the header `Content-Type`.
2. **Directory Traversal Defense Tests**: Assert that a request with relative navigation `../` returns a `403 Forbidden` status code.
3. **Proxy Route Interception Tests**: Test the routing logic when `UseDevProxy` is enabled.
4. **Mocked client/dist Directory**: Tests will use a mock static directory setup during test initialization.

---

## Open Questions
* **SPA Routing**: Do we need to fallback all non-found static requests to `index.html` to support Client-side routing? Yes, for SPAs using history-mode routing. We will implement fallback to `index.html` if the request lacks a file extension and does not exist.
