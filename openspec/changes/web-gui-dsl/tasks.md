# Tasks: Web GUI & Custom DSL Parser

## Review Workload Forecast

| Field | Value |
|-------|-------|
| Estimated changed lines | 500 - 700 |
| 400-line budget risk | High |
| Chained PRs recommended | Yes |
| Suggested split | PR 1 (DSL Parser & Text Sound Generator) → PR 2 (Embedded Web Server) → PR 3 (CLI Integration) |
| Delivery strategy | ask-on-risk |
| Chain strategy | Feature Branch Chain |

Decision needed before apply: Yes
Chained PRs recommended: Yes
Chain strategy: Feature Branch Chain
400-line budget risk: High

### Suggested Work Units

| Unit | Goal | Likely PR | Notes |
|------|------|-----------|-------|
| 1 | Implement DSL parsing/macro logic & tests | PR 1 | Base parser, DSL commands, text-to-music macro |
| 2 | Implement embedded HTTP & SSE Web Server | PR 2 | Web UI, POST /api/state, SSE events |
| 3 | Integrate file-watching & hash validation | PR 3 | Program.cs integration, loop prevention, player sync |

## Phase 1: DSL Parsing & Text-to-Sound Macro
- [ ] 1.1 Create `tests/FuriMusicConsole.Tests/DslTests.cs` with failing tests for DSL directives and `text:` macro.
- [ ] 1.2 Implement `DslParseResult` and `DslParser` in `src/FuriMusicConsole.Core/DSL/DslParser.cs` to satisfy directives case-insensitively.
- [ ] 1.3 Add test cases to `DslTests.cs` for alphanumeric A-Minor pentatonic scale mapping and non-alphanumeric rests.
- [ ] 1.4 Implement `text: <string>` macro parsing logic in `DslParser.cs` to map characters to A-Minor Pentatonic scale notes (`ASCII % 12`).
- [ ] 1.5 Add test cases for wrapping/overwriting steps for strings longer than 16 characters.
- [ ] 1.6 Verify all DSL unit tests pass successfully.

## Phase 2: Embedded Web Server & UI Page
- [ ] 2.1 Implement `WebGuiServer.cs` constructor, `Start`, and `Stop` hosting `HttpListener` on a background thread.
- [ ] 2.2 Embed static dark-mode glassmorphism dashboard HTML/CSS/JS code as a resource or embedded string.
- [ ] 2.3 Add handler for serving the dashboard UI on requests to `http://localhost:5080/`.
- [ ] 2.4 Implement `/api/state` HTTP POST endpoint to parse update JSON, update active parameters, and write to `live.txt`.
- [ ] 2.5 Implement `/api/events` Server-Sent Events (SSE) stream endpoint to push real-time sequencer updates.
- [ ] 2.6 Add unit/integration tests to verify HTTP response codes, static file serving, and JSON POST processing.

## Phase 3: CLI Integration & Watcher Sync
- [ ] 3.1 Create root file `live.txt` with default synthesizer settings.
- [ ] 3.2 Update `Program.cs` to initialize `WebGuiServer` and start/stop it on CLI application lifecycle events.
- [ ] 3.3 Replace Roslyn `ScriptEngine` file watcher logic with a watcher on `live.txt`.
- [ ] 3.4 Implement MD5/SHA256 cryptographic hash tracking (`_lastFileWriteHash`) to prevent feedback loops.
- [ ] 3.5 Update the main CLI Spectre.Console playback loop to trigger `WebGuiServer.BroadcastState()` when steps advance.
- [ ] 3.6 Verify that dynamic updates in `live.txt` and the Web UI successfully adjust sound output in real-time.

## Phase 4: Verification and QA
- [ ] 4.1 Run the complete test suite (`dotnet test`) and fix any compilation warnings or test failures.
- [ ] 4.2 Perform manual end-to-end verification of HTTP visualizer UI and SSE events stream.
- [ ] 4.3 Verify that the feedback loop protection mechanism handles rapid updates without duplicate processing.
