# Proposal: File Watcher Live Coding Engine

## Intent
Convert the blocking CLI REPL into an interactive, 10 FPS real-time live-coding engine. It watches a local C# class file (`LiveTrack.cs`) for changes, compiles it dynamically, and hot-reloads the tracks into the running synthesizer, enabling code-based music composition with editor autocomplete.

## Scope

### In Scope
- Create `LiveTrack.csproj` and `LiveTrack.cs` at the workspace root to support IDE syntax highlighting/autocomplete.
- Implement a non-blocking 10 FPS UI loop in `FuriMusicConsole.CLI` using Spectre.Console.
- Set up a `FileSystemWatcher` on `LiveTrack.cs` with a thread-safe debounce mechanism.
- Add `CSharpCompilation` in `FuriMusicConsole.Scripting` to compile `LiveTrack.cs` into an assembly.
- Load the compiled track dynamically using a collectible `AssemblyLoadContext` to allow unloading.

### Out of Scope
- Monitoring multiple files, directories, or package references.
- Hot-patching individual runtime variables without reloading the entire class.

## Capabilities

### New Capabilities
- `file-watcher`: Monitors changes to `LiveTrack.cs` and coordinates the compilation/reload pipeline with thread-safe debouncing.

### Modified Capabilities
- `scripting-repl`: Replaced by the live class compiler and watcher engine.
- `audio-output`: Exposed real-time playhead/cursor position to the CLI UI loop.

## Approach
Introduce a file-watcher class that triggers C# Roslyn compilation when `LiveTrack.cs` changes. The new assembly is loaded into a collectible `AssemblyLoadContext`, instantiated, and swapped into the running synthesizer voice thread-safely. Old contexts are garbage collected to prevent memory growth.

## Affected Areas

| Area | Impact | Description |
|------|--------|-------------|
| `LiveTrack.csproj` | New | Local project for autocomplete references |
| `LiveTrack.cs` | New | User-editable live track code at workspace root |
| `bootstrap-music-synthesizer.slnx` | Modify | Registers `LiveTrack.csproj` in the solution |
| `src/FuriMusicConsole.Scripting/` | Modify | Implements C# compilation and collectible ALC reload |
| `src/FuriMusicConsole.CLI/` | Modify | Integrates watcher, replacement 10 FPS loop, and UI |

## Risks

| Risk | Likelihood | Mitigation |
|------|------------|------------|
| File locking by IDEs during save | High | Watcher uses a retry loop with exponential backoff on file read. |
| Memory leaks from loaded assemblies | Medium | Load compiler output into a collectible `AssemblyLoadContext` and explicitly garbage collect post-unload. |

## Rollback Plan
Discard root `LiveTrack` files, reset solution file and source file modifications via Git.

## Dependencies
- Microsoft.CodeAnalysis.CSharp (.NET 10 compatible)
- System.Runtime.Loader

## Success Criteria
- [ ] Successful solution build with `LiveTrack`.
- [ ] xUnit tests verify `LiveTrack` compiles and dynamic reload unloads old instances.
- [ ] UI visualizes playhead cursor at 10 FPS.
- [ ] Editing `LiveTrack.cs` hot-swaps active playing notes seamlessly without audio pops.
