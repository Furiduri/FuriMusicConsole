# Tasks: File Watcher Live Coding Engine

## Review Workload Forecast

| Field | Value |
|-------|-------|
| Estimated changed lines | 250 - 350 |
| 400-line budget risk | Medium |
| Chained PRs recommended | No |
| Suggested split | Not needed |
| Delivery strategy | ask-on-risk |
| Chain strategy | size-exception / not-needed |

Decision needed before apply: No
Chained PRs recommended: No
Chain strategy: not-needed
400-line budget risk: Medium

### Suggested Work Units

| Unit | Goal | Likely PR | Notes |
|------|------|-----------|-------|
| 1 | Infrastructure, Scripting, and Hot-Reload | PR 1 | Base setup, ALC, ScriptEngine, and tests |
| 2 | CLI Integration | PR 1 | Non-blocking loop, hot reload integration |

## Phase 1: Foundation
- [x] 1.1 Create `LiveTrack.csproj` targeting `.NET 10` at the workspace root.
- [x] 1.2 Reference `FuriMusicConsole.Core` and `FuriMusicConsole.Scripting` inside `LiveTrack.csproj`.
- [x] 1.3 Create `LiveTrack.cs` template at the workspace root implementing a `LiveTrack` class with a `Run(SynthScriptContext context)` method.
- [x] 1.4 Register `LiveTrack.csproj` in `bootstrap-music-synthesizer.slnx`.

## Phase 2: Scripting & Hot-Reload
- [x] 2.1 Implement `CollectibleAssemblyLoadContext` in `src/FuriMusicConsole.Scripting/CollectibleAssemblyLoadContext.cs` inheriting from `AssemblyLoadContext(isCollectible: true)`.
- [x] 2.2 Update `ScriptEngine.cs` to compile C# script files dynamically into a memory stream using `CSharpCompilation`.
- [x] 2.3 Reference required framework metadata references (System.Runtime, System.Private.CoreLib) and project references (Core, Scripting) dynamically during compilation.
- [x] 2.4 Implement dynamic loading of compiled assembly bytes into `CollectibleAssemblyLoadContext` and invoke using reflection.
- [x] 2.5 Implement unloading of the old ALC and trigger garbage collection (`GC.Collect()`, `GC.WaitForPendingFinalizers()`).

## Phase 3: CLI Non-blocking Loop
- [x] 3.1 Implement a 10 FPS non-blocking UI render loop in `src/FuriMusicConsole.CLI/Program.cs`.
- [x] 3.2 Add non-blocking console keyboard reading loop using `Console.KeyAvailable` and `Console.ReadKey`.
- [x] 3.3 Set up a debounced `FileSystemWatcher` watching `LiveTrack.cs` at the workspace root.
- [x] 3.4 Hook the file watcher to compilation and dynamic reload, ensuring playhead UI updates continuously without audio gaps.

## Phase 4: Verification
- [x] 4.1 Write xUnit tests in `tests/FuriMusicConsole.Tests/` to verify dynamic compilation of `LiveTrack.cs`.
- [x] 4.2 Write xUnit tests asserting `CollectibleAssemblyLoadContext` unloads successfully via weak references.
- [x] 4.3 Verify end-to-end hot reload by updating track values in test code and asserting changed sequencer state.
