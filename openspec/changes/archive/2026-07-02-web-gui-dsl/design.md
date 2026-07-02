# Design: Web GUI & Custom DSL Parser

## Technical Approach
Implement an embedded HTTP server, web dashboard, and custom DSL parser inside `FuriMusicConsole.CLI`. Replace the legacy Roslyn script reloader with a fast, fault-tolerant DSL parser (`DslParser.cs`) watching `live.txt` at the root. A background-threaded `HttpListener` web server (`WebGuiServer.cs`) will host a dark-mode glassmorphism dashboard, expose a state-change POST API, and push real-time updates via Server-Sent Events (SSE). A cryptographic write-hash tracking system will prevent file-watcher feedback loops.

## Architecture Decisions

### Decision: Embedded HttpListener Server
- **Choice**: Custom background `HttpListener` server running on `http://localhost:5080/`.
- **Alternatives considered**: ASP.NET Core Kestrel (Minimal APIs).
- **Rationale**: Minimal APIs pull in large framework dependencies, increasing memory footprint and binary size. `HttpListener` keeps the project a lightweight console app with zero external package dependencies.

### Decision: Custom Line-Based Case-Insensitive Parser
- **Choice**: Regex and substring-based token line parser.
- **Alternatives considered**: Roslyn scripting, full AST/Lexer frameworks (Pidgin).
- **Rationale**: Roslyn scripting takes 100ms+ to compile and blocks runtime execution, while parser generators introduce unnecessary complexity. A simple, line-by-line parser handles all keywords dynamically, rejects legacy C# or invalid lines without throwing, and remains highly performant.

### Decision: Write-Hash Verification for Loop Prevention
- **Choice**: Track the MD5/SHA256 hash of written files (`_lastFileWriteHash`) to distinguish programmatic writes from manual user edits.
- **Alternatives considered**: Temporarily disabling the FileSystemWatcher during server writes.
- **Rationale**: Disabling file watchers is prone to race conditions if the file is updated externally at the exact same moment. Hash comparison guarantees that we only skip processing when the disk contents exactly match what the server wrote.

## Data Flow

```mermaid
graph TD
    Browser[Web Client Browser] -->|POST /api/state| WebServer[WebGuiServer HttpListener]
    WebServer -->|Update State & Write| LiveTxt[live.txt on Disk]
    WebServer -.->|Broadcast Event| SSE[SSE /api/events Stream]
    SSE -->|Cursor/State/Pattern Updates| Browser
    
    LiveTxt -->|Trigger Event| Watcher[FileSystemWatcher]
    Watcher -->|Check Hash & Read| ReadState[File Changed / Parser]
    ReadState -->|Hash Matches| Skip[Bypass Reload]
    ReadState -->|Hash Differs| Parse[DslParser.Parse]
    Parse -->|Apply State| Synth[Synth Engine / DSP Core]
    Synth -->|Update UI Loop| Console[CLI Spectre.Console]
    Console -->|Trigger Broadcast| WebServer
```

## File Changes

| File | Action | Description |
|------|--------|-------------|
| `live.txt` | Create | Root-level DSL file containing active synthesizer settings and step pattern notes. |
| `src/FuriMusicConsole.CLI/DSL/DslParser.cs` | Create | Core line-based parser and `text:` pentatonic scale mapping generator. |
| `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs` | Create | Embedded server serving single-page visualizer and handling SSE/POST endpoints. |
| `src/FuriMusicConsole.CLI/Program.cs` | Modify | Replaces Roslyn hot-reload with `live.txt` file-watcher, bootstraps web server, and updates the Spectre.Console UI loop. |
| `tests/FuriMusicConsole.Tests/DslTests.cs` | Create | xUnit tests targeting parser directives, pentatonic scale mapping, rests, and error recovery. |

## Interfaces / Contracts

```csharp
namespace FuriMusicConsole.CLI.DSL;

public class AdsrValues
{
    public float Attack { get; set; }
    public float Decay { get; set; }
    public float Sustain { get; set; }
    public float Release { get; set; }
}

public class DslParseResult
{
    public bool Success { get; set; }
    public double? Bpm { get; set; }
    public string? OscillatorType { get; set; }
    public float? Volume { get; set; }
    public AdsrValues? Adsr { get; set; }
    public bool ClearSteps { get; set; }
    public Dictionary<int, string?> StepUpdates { get; } = new();
    public List<string> Errors { get; } = new();
}

public static class DslParser
{
    public static DslParseResult Parse(string content);
}
```

```csharp
namespace FuriMusicConsole.CLI.Web;

public class WebGuiServer
{
    public WebGuiServer(int port, Sequencer sequencer, Mixer mixer, AdsrEnvelope envelope, AudioPlayer audioPlayer, string liveTrackPath);
    public void Start();
    public void Stop();
    public void BroadcastState();
}
```

## Testing Strategy

| Layer | What to Test | Approach |
|-------|-------------|----------|
| Unit | Case-insensitive line parsing | Verify inputs like `BPM 140` and `bpm 140` resolve to 140.0. |
| Unit | Parameter constraints & formatting | Ensure `step 3 A#4` and `3: A#4` correctly assign steps, while `clear` and `cls` purge sequence array. |
| Unit | Text-to-Sound Melodic Math (`text:`) | Verify alphanumeric string indexing (`i % 16`), scale mapping of ASCII (`ascii % 12` into Pentatonic scale), and spaces/rests validation. |
| Unit | Modulo wrap overwrites | Confirm long strings (> 16 chars) wrap correctly and overwrite steps. |
| Unit | Exception tolerance | Verify random inputs or legacy C# code (e.g. `var x = 12;`) are ignored, recording errors without throwing. |
| Integration | Bi-directional Sync loop prevention | Write a mock update to `live.txt`, assert write-hash is set, and confirm watcher skips execution on matching hash. |

## Migration / Rollout
1. Create placeholder `live.txt` at the root.
2. Replace Roslyn `ScriptEngine` reference in `Program.cs` with `DslParser`.
3. Add port binding to CLI parameters and start `WebGuiServer` background task on startup.
4. Set up client-side SSE parsing in the visualizer HTML page.

## Open Questions
None.
