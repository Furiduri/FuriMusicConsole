# Design: File Watcher Live Coding Engine

## Technical Approach
We will convert the blocking CLI REPL into an interactive 10 FPS real-time live-coding engine. The CLI will watch a root-level `LiveTrack.cs` file using a debounced `FileSystemWatcher`. On modification, we compile the file dynamically to an in-memory PE stream using Roslyn (`CSharpCompilation`), load it into a custom `CollectibleAssemblyLoadContext` (ALC), execute the `Run` method using reflection on the running audio engine, and unload the old assembly context to avoid memory leaks.

## Architecture Decisions

### Decision: Debounced FileSystemWatcher with IO Retry
- **Choice**: Use `FileSystemWatcher` filtering `LiveTrack.cs` with a 100ms debouncing timer, using a retry loop (up to 5 attempts, 20ms delays) to read the file.
- **Alternatives considered**: Watcher triggering compilation immediately on every OS file write event.
- **Rationale**: Editors often lock files temporarily or emit multiple rapid write events. Debouncing consolidates triggers, and the retry loop prevents crashes due to file-lock conflicts.

### Decision: Collectible AssemblyLoadContext (ALC)
- **Choice**: Implement `CollectibleAssemblyLoadContext` inheriting from `AssemblyLoadContext(isCollectible: true)` for dynamic assembly execution.
- **Alternatives considered**: Standard AppDomains (unsupported in modern .NET) or non-collectible ALC.
- **Rationale**: Hot-reloading requires discarding old assemblies. Setting `isCollectible: true` allows unloading the assembly and its metadata once all strong references are released, preventing memory leaks.

### Decision: Non-Blocking PeriodicTimer Loop with Keyboard Polling
- **Choice**: Loop with `PeriodicTimer` or `Thread.Sleep(100)` at 10 FPS, polling keyboard inputs via `Console.KeyAvailable` and `Console.ReadKey(true)`.
- **Alternatives considered**: Blocking `Console.ReadLine()` or raw keyboard input hooks.
- **Rationale**: Enables simultaneous audio state visualization (cursor playhead ticking at 10 FPS) and immediate user control (play/pause/stop/quit) without blocking the thread.

## Data Flow
```
[User edits LiveTrack.cs] ──→ [FileSystemWatcher] ──(100ms debounce)──→ [Safe File Read]
                                                                        │
[UI Loop (10 FPS)] ←── [Audio Sequencer State] ←── [Reflection Run] ←── [Roslyn Compile (PE)]
                                                          │ (Swap context)
                                                          ▼
                                                   [Unload Old ALC & GC]
```

## File Changes

| File | Action | Description |
|------|--------|-------------|
| `LiveTrack.csproj` | Create | Root-level project targeting `net10.0` for editor autocomplete. |
| `LiveTrack.cs` | Create | Live track user script file containing the template class. |
| `bootstrap-music-synthesizer.slnx` | Modify | Registers `LiveTrack.csproj` in the solution. |
| `src/FuriMusicConsole.Scripting/CollectibleAssemblyLoadContext.cs` | Create | Collectible ALC implementation for unloading. |
| `src/FuriMusicConsole.Scripting/ScriptEngine.cs` | Modify | Implements Roslyn in-memory compilation, loading, and execution. |
| `src/FuriMusicConsole.CLI/Program.cs` | Modify | Replaces blocking REPL with the 10 FPS timer loop, key polling, and watcher. |

## Interfaces / Contracts

```csharp
namespace FuriMusicConsole.Scripting;

public class CollectibleAssemblyLoadContext : System.Runtime.Loader.AssemblyLoadContext
{
    public CollectibleAssemblyLoadContext() : base(isCollectible: true) { }
    protected override System.Reflection.Assembly? Load(System.Reflection.AssemblyName assemblyName) => null;
}

public class LiveTrackWatcher
{
    public event Action<string>? OnFileChanged;
    public void Start(string filePath);
    public void Stop();
}
```

```csharp
// Inside LiveTrack.cs at workspace root:
using FuriMusicConsole.Scripting;

public class LiveTrack
{
    public void Run(SynthScriptContext context)
    {
        context.Bpm = 120;
        context.SetStep(0, "C3");
        context.SetStep(4, "E3");
        context.SetStep(8, "G3");
        context.SetStep(12, "B3");
    }
}
```

## Testing Strategy

| Layer | What to Test | Approach |
|-------|-------------|----------|
| Unit | Assembly unloading memory checks | Compile & run a dummy class in `CollectibleAssemblyLoadContext`, call unload, and assert `WeakReference.IsAlive` is false after garbage collection. |
| Unit | Compiler metadata reference validation | Confirm that compilation resolves references to Core, Scripting, System.Runtime, and Object assemblies. |
| Unit | Watcher debouncing consolidation | Trigger multiple rapid write events on a mock file and verify that the change handler fires exactly once. |
| Integration | End-to-end hot reload pipeline | Edit a temporary track class, run it via the engine, verify the sequencer step state changes, and ensure audio plays continuously. |

## Migration / Rollout
No migration required.

## Open Questions
None.
