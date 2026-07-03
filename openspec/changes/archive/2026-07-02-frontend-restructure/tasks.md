# Tasks: Frontend Restructure

Review Workload Forecast:
Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: size-exception
400-line budget risk: Medium

## Phase 1: Foundation (Client Setup)
* [x] 1.1 Create the Vite client application in `src/FuriMusicConsole.CLI/Web/client` using Vue.
* [x] 1.2 Configure `package.json` with dependencies for Vue, Tailwind CSS v4, and Axios.
* [x] 1.3 Configure Vite in `vite.config.ts` to proxy `/api` and `/api/events` to `http://localhost:5080`.
* [x] 1.4 Install Tailwind CSS v4 and import it in the client CSS entry point.
* [x] 1.5 Set up Axios client with base URL pointing to the proxy API endpoints.

## Phase 2: Core Implementation (WebGuiServer)
* [x] 2.1 Modify `WebGuiServer.cs` to add config properties: `UseDevProxy` and `DevProxyUrl` (default `http://localhost:5173`).
* [x] 2.2 Update `WebGuiServer.HandleRequest` to first check API endpoints; if not matched, route to dev proxy or file server.
* [x] 2.3 Implement dev proxy mode in `WebGuiServer` using `HttpClient` to forward request/headers/body to the Vite server and pipe responses.
* [x] 2.4 Implement static file serving from `Web/client/dist`. If path is empty, serve `index.html`.
* [x] 2.5 Implement MIME type resolver supporting `.html`, `.js`, `.mjs`, `.css`, `.ico`, `.png`, and `.svg`.
* [x] 2.6 Implement path traversal security check (verify target path resolves within `dist` root).
* [x] 2.7 Implement fallback to `index.html` for non-file subpaths to support client-side routing.

## Phase 3: Testing
* [x] 3.1 In `WebGuiServerTests.cs`, add unit test verifying correct MIME type headers for all supported file extensions.
* [x] 3.2 Add unit test verifying that directory traversal requests (e.g., containing `../`) are rejected with HTTP `403 Forbidden`.
* [x] 3.3 Add integration test for dev-mode proxy routing with a mock target server.
* [x] 3.4 Add tests verifying root request `/` returns `index.html` with status code 200.

## Phase 4: Cleanup
* [x] 4.1 Build Vite client using `npm run build` and ensure output files are correctly placed in `dist/`.
* [x] 4.2 Run `dotnet build` and ensure zero errors or warnings exist in the C# solution.
* [x] 4.3 Run `dotnet test` to verify all new and existing tests pass successfully.

