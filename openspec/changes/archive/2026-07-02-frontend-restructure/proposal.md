# Proposal: Frontend Restructure

## Intent
Restructure the frontend from an inline string HTML page to a modern Vite + Vue 3 + Tailwind v4 + Axios single-page application (SPA).

## Scope
### In Scope
- Setup Vue 3, Vite, Tailwind v4, and Axios in `src/FuriMusicConsole.CLI/Web/client`.
- Delete inline HTML from `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`.
- Serve built production assets from `client/dist` in the C# `WebGuiServer.cs`.
- Support Dev Proxy mode in `WebGuiServer.cs` for development server redirection.

### Out of Scope
- Multi-track mixing UI.
- User authentication/authorization.

## Capabilities
### New Capabilities
None.

### Modified Capabilities
- `web-gui`: The web user interface will now be dynamically loaded via static files or dev proxy, retaining original parameter synchronization capabilities.

## Approach
- Initialize Vue 3 + Vite in `src/FuriMusicConsole.CLI/Web/client`.
- Integrate Axios for state mutation REST calls.
- Configure `WebGuiServer` to route root/asset paths to the `client/dist` directory in production mode, and forward requests to the Vite dev server during development.

## Affected Areas
- `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`
- `src/FuriMusicConsole.CLI/FuriMusicConsole.CLI.csproj`
- `src/FuriMusicConsole.CLI/Web/client/*` (New directory)

## Risks
- **SSE Proxy Buffering**: Dev proxy might buffer or drop Server-Sent Events (SSE). We must ensure SSE requests (`/api/events`) bypass the proxy or are handled directly by the C# backend.
- **Path Resolution**: Incorrect relative file paths on deployment/build. Assets must be correctly referenced from the output directory.

## Rollback Plan
Revert the git commits modifying `WebGuiServer.cs` and `FuriMusicConsole.CLI.csproj`, restoring the inline HTML string serving mechanism.

## Dependencies
- Node.js & npm (for building the client).
- Vite, Vue 3, Axios, Tailwind v4.

## Success Criteria
- The Web UI loads successfully in the browser.
- Synthesizer parameters sync with the C# backend via SSE and REST API.
- CLI launches and serves static production build successfully without external node process.
