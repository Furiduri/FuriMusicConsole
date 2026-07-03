## Exploration: Frontend Restructuring to Vite + Vue + Tailwind v4 + Axios

### Current State
* The current frontend is defined as a monolithic HTML string (`GetDashboardHtml()`) inside `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`.
* It utilizes Tailwind via a CDN script, raw JavaScript, and the browser's built-in `fetch` API.
* State synchronization is handled by server-sent events (`/api/events`), but UI updates require manual DOM manipulation and rebuilding the grid from scratch.

### Affected Areas
- `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs` — The serving logic must be updated to serve static assets from a compiled directory (e.g., `client/dist`) or proxy requests to Vite in development. The inline HTML string `GetDashboardHtml` can be completely deleted.
- `src/FuriMusicConsole.CLI/FuriMusicConsole.CLI.csproj` — Needs setup to copy the built frontend assets to the output directory during build or publish.
- `src/FuriMusicConsole.CLI/Web/client` — New directory that will hold the Vue 3 + Vite project, containing package.json, vite.config.ts, Tailwind CSS v4 stylesheets, and component-based frontend source code.

### Approaches

1. **Serving via Vite Dev Server Proxy (Development) & Static Files (Production)** — Configure Vite's dev server proxy to forward `/api` and `/api/events` requests to the C# server running on port 5080. In production, `WebGuiServer.cs` serves static files from the `client/dist` directory.
   - Pros:
     - Hot Module Replacement (HMR) during frontend development.
     - Frontend developers only need to run Vite dev server.
     - Simple static file-serving logic in C# for production.
   - Cons:
     - Requires handling MIME-type mapping in `WebGuiServer.cs` when serving production assets.
   - Effort: Medium

2. **Assembly Embedded Resources Serving** — Embed the compiled `dist` directory files into the C# CLI assembly and serve them using `Assembly.GetManifestResourceStream`.
   - Pros:
     - Keeps the CLI executable self-contained (single binary).
   - Cons:
     - More complex MSBuild configuration.
     - Slower feedback loop during production-ready builds.
   - Effort: High

### Recommendation
**Approach 1** (Vite Dev Server Proxy + Static serving). It keeps the development workflow clean and standard, avoiding assembly bloat, while being simple to implement via dynamic file serving in C#.

### Risks
- **SSE/EventSource proxying**: Proxies must correctly forward chunked/SSE headers without buffering. Vite's built-in proxy configuration handles this.
- **Path Resolution**: We must handle path resolution for static files under different execution contexts (e.g., executing from `src/` vs built folders). Resolving files relative to the running assembly directory or project path handles this cleanly.

### Ready for Proposal
Yes — The orchestrator should proceed to define the proposal for extracting and restructuring the frontend.
