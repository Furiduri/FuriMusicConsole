## Exploration: web-gui-dsl

### Current State
Today, `FuriMusicConsole` is a terminal-based synthesizer console app. Sound is played using `AudioPlayer` via NAudio. To update synth state in real-time, the app uses a `FileSystemWatcher` watching `LiveTrack.cs`. When changed, it compiles the code with Roslyn and runs it inside a background thread pool task. The UI is built using Spectre.Console and runs on a non-blocking 10 FPS loop. There is no web GUI, no custom DSL parsing, and no way to control the app remotely or dynamically generate notes from character inputs.

### Affected Areas
- `src/FuriMusicConsole.CLI/Program.cs` — Needs to bootstrap the web GUI server, handle file watch logic for `live.txt`, and integrate state updates.
- `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs` *(New File)* — High-performance HTTP server (`HttpListener` based) that serves static HTML/JS/CSS assets and exposes endpoints for REST API (`/api/state`) and SSE (`/api/events`).
- `src/FuriMusicConsole.CLI/DSL/DslParser.cs` *(New File)* — Parser for custom DSL syntax, with support for BPM, oscillator, ADSR, clear, step programming, and text macro generation.
- `tests/FuriMusicConsole.Tests/DslTests.cs` *(New File)* — xUnit tests to verify DSL syntax parsing, error tolerance, and macro generation behavior.

### Approaches

#### 1. Embedded HTTP Server & Web GUI
- **Approach A: System.Net.HttpListener-based Lightweight Server**
  - *Description:* A custom HttpListener-based server run inside a background `Task`. Serving static files embedded as C# strings (HTML/CSS/JS) and handling REST/SSE manually.
  - *Pros:* Extremely lightweight, no extra external NuGet package references, fast startup, negligible overhead, easy to run in the background thread of the CLI console app.
  - *Cons:* Require implementing simple HTTP headers, routing, and SSE message broadcast manually.
  - *Effort:* Medium.
- **Approach B: ASP.NET Core (Kestrel / Minimal APIs) Web App**
  - *Description:* Reconfiguring FuriMusicConsole.CLI as a web project or referencing the AspNetCore framework, and hosting Kestrel with MapGet/MapPost minimal endpoints.
  - *Pros:* Rich built-in tools for routing, CORS, JSON serialization, and middleware.
  - *Cons:* Adds huge framework dependencies, increases compiled binary footprint, slows startup, and increases resource consumption in a CLI app.
  - *Effort:* High.

#### 2. DSL Parser & Macro Generator
- **Approach A: Regex and Line-by-Line Tokenization with Scale-Mapped Modulo**
  - *Description:* Custom line-by-line parser splitting by colons or commas, checking keywords. For `TextSound`, map string characters to steps modulo 16, using character ASCII values modulo a pentatonic scale length (e.g. A Minor Pentatonic: A3, C4, D4, E4, G4, A4, C5, D5, E5, G5) to select note name, and treating spaces/punctuation as rests.
  - *Pros:* High performance, predictable output, doesn't crash on invalid formatting, generates very musical pentatonic loops.
  - *Cons:* Custom parser code has to be written manually (no ANTLR or parser combinators used).
  - *Effort:* Low.
- **Approach B: Full Lexer/Parser with Parser Combinator (e.g., Pidgin)**
  - *Description:* Write an AST-based grammar for the DSL.
  - *Pros:* Easily expandable to a more complex music programming language.
  - *Cons:* High complexity, excessive boilerplate, unnecessary for simple key-value parameters and step mappings.
  - *Effort:* High.

#### 3. Bi-directional Sync
- **Approach A: SSE (Server-Sent Events) and POST with Write-Hash Debounce**
  - *Description:* Web GUI uses `EventSource` listening to `/api/events` for server-to-client updates. Client uses standard fetch `POST` to `/api/state` for actions. Feedback loops are prevented by tracking the MD5 or string hash of the last written `live.txt` and ignoring file-watch events matching that hash.
  - *Pros:* Native browser API support without dependencies, extremely simple SSE push stream implementation, robust feedback prevention.
  - *Cons:* Web client cannot send events back over the SSE channel itself (uses separate POST requests, which is standard anyway).
  - *Effort:* Medium.
- **Approach B: WebSockets Bi-directional Connection**
  - *Description:* Establishing a persistent WebSocket connection for full duplex state updates.
  - *Pros:* Bi-directional channel on a single connection.
  - *Cons:* Complex handshake, data framing, thread safety, and lifecycle management needed on the server side when using basic HttpListener without heavy library dependencies.
  - *Effort:* High.

### Recommendation
We recommend **Approach A** for all three aspects:
1. **HttpListener-based server**: Keeps the CLI app slim, fast, and dependency-free. Serving a modern single-page interface with a styled UI (Tailwind CSS CDN) embedded directly.
2. **Line-by-line DSL parser**: High-performance, highly readable syntax, and resilient to errors.
3. **Pentatonic scale mapping for `TextSound`**: Modulo math on a pentatonic scale guarantees clean, non-dissonant melodies.
4. **SSE + POST with Write-Hash Debounce**: Simple browser APIs, easy `HttpListener` integration, and robust loop prevention.

### Risks
- **Admin/Permission Constraints**: `HttpListener` can fail to bind if wildcard hosts (e.g. `http://*:5080/` or `http://0.0.0.0:5080/`) are used on Windows without admin permissions. Using explicit `http://localhost:5080/` avoids this and is safe.
- **File Access Race Conditions**: If the user edits `live.txt` at the exact time the server tries to rewrite it, an `IOException` can occur. We must handle file locking with retry logic.
- **Feedback Loops**: User Web GUI action triggers a write to `live.txt` which triggers the file watcher, which triggers a GUI notification. A hash-based debounce or temporary watcher disabler is critical.

### Ready for Proposal
Yes — The orchestrator should present the recommendation to the user. We have verified the design fits standard BCL tools and avoids bulky external web frameworks.
