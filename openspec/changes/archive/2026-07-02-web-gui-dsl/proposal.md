# Proposal: Web GUI and Custom DSL Parser

## Intent

Implement a lightweight custom music DSL parser, an embedded Web GUI server running on http://localhost:5080, and a text-to-music pentatonic scale macro generator. This enables remote interactive coding and dynamic sound generation from text inputs.

## Scope

### In Scope
- Primary live-coding file `live.txt` created at the root.
- Line parser `DslParser.cs` handling parameters, clear, step programming, and text macros.
- Embedded server `WebGuiServer.cs` hosting HTML/CSS/JS and API endpoints (`/api/state` and `/api/events` via SSE).
- Scale-mapped `TextSound` generator mapping ASCII characters to A Minor Pentatonic steps/notes.
- Hash-based watcher debounce to prevent web-to-file-to-web feedback loops.

### Out of Scope
- Multi-channel MIDI mapping.
- Advanced routing, authentication, or SSL on the web server.
- Loading custom WAV samples via the Web UI.

## Capabilities

### New Capabilities
- `web-gui`: The embedded HTTP server and web interface.
- `dsl-macro`: The text-to-music algorithmic generator.

### Modified Capabilities
- `scripting-repl`: Adapt it to parse the new DSL format from `live.txt` instead of compiling C# scripts.

## Approach
Develop an embedded `HttpListener` web server inside `FuriMusicConsole.CLI` to run on a background thread. Parse line-by-line DSL files in pure C# to remain decoupled from the hardware layer, mapping characters to scale notes using modulo math. Use Server-Sent Events (SSE) and HTTP POST with MD5 hash tracking to prevent file-watching feedback loops.

## Affected Areas

| Area | Impact | Description |
|------|--------|-------------|
| `src/FuriMusicConsole.CLI/Program.cs` | Modified | Bootstrap web server, watch `live.txt`, integrate state |
| `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs` | New | Embedded HttpListener server with REST and SSE endpoints |
| `src/FuriMusicConsole.CLI/DSL/DslParser.cs` | New | DSL syntax line parser and text-to-music macro generator |
| `tests/FuriMusicConsole.Tests/DslTests.cs` | New | xUnit unit tests verifying DSL syntax, errors, and macros |

## Risks

| Risk | Likelihood | Mitigation |
|------|------------|------------|
| Binding permissions on Windows | Low | Explicitly bind only to `localhost` (`http://localhost:5080/`). |
| Watcher feedback loop | Medium | Track write hashes; ignore file system changes with matching hashes. |
| File locks/race conditions | Medium | Implement retry logic and sharing options during file I/O operations. |

## Rollback Plan
Revert changes to `Program.cs`, delete `WebGuiServer.cs`, `DslParser.cs`, `DslTests.cs`, and `live.txt`.

## Dependencies
- System.Net.HttpListener (Standard BCL)
- System.Text.Json (Standard BCL)

## Success Criteria
- [ ] Multi-project solution compiles without warnings.
- [ ] Web GUI is accessible at `http://localhost:5080` showing state.
- [ ] Modifying `live.txt` updates active synth parameters without loop.
- [ ] SSE updates browser when backend state changes.
- [ ] Unit tests verify DSL parser accepts valid directives and `TextSound` produces valid steps/pentatonic frequencies.
