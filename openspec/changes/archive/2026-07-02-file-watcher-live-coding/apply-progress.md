# Implementation Progress: File Watcher Live Coding Engine

This document outlines the progress of implementing the non-blocking terminal playback loop and dynamic hot-reloading mechanism using a collectible assembly load context.

## Changed Files

| File | Action | Description |
|---|---|---|
| `LiveTrack.csproj` | Created | Targeted to .NET 10 with disabled recursive folder compilation to prevent subfolder conflicts. |
| `LiveTrack.cs` | Created | Template user track containing initial sequencing steps. |
| `bootstrap-music-synthesizer.slnx` | Modified | Registered `LiveTrack.csproj` under the solution root. |
| `src/FuriMusicConsole.Scripting/CollectibleAssemblyLoadContext.cs` | Created | Collectible `AssemblyLoadContext` enabling metadata unloading. |
| `src/FuriMusicConsole.Scripting/ScriptEngine.cs` | Modified | Integrated Roslyn compiler stream creation, collectible ALC loading, reflection invocation, and unloading. |
| `src/FuriMusicConsole.CLI/Program.cs` | Modified | Replaced blocking CLI REPL with a 10 FPS async loop, non-blocking key reader, and debounced watcher. |
| `tests/FuriMusicConsole.Tests/HotReloadTests.cs` | Created | Added unit tests verifying dynamic compilation, collectible ALC memory cleanup, and sequencer hot-reloading. |
| `openspec/changes/file-watcher-live-coding/tasks.md` | Modified | Checked off completed tasks. |

## TDD Cycle Evidence

All production code modifications were driven by first writing failing tests in `HotReloadTests.cs` (RED phase) and then writing the minimum required implementation to pass the assertions (GREEN phase).

| Step | Phase | Test Case | Target Code / Method | Status | Notes |
|---|---|---|---|---|---|
| 1 | **RED** | `CollectibleAssemblyLoadContext_LoadsAndUnloadsCleanly` | `ScriptEngine.LoadAndRunTrack` | Expected Failure | Compiles failed because `LoadAndRunTrack` was not defined. |
| 2 | **RED** | `HotReload_UpdatesSequencerStepValuesDynamically` | `ScriptEngine.LoadAndRunTrack` | Expected Failure | Compiles failed because `LoadAndRunTrack` was not defined. |
| 3 | **GREEN** | `CollectibleAssemblyLoadContext_LoadsAndUnloadsCleanly` (Iteration 1) | `ScriptEngine.LoadAndRunTrack` | Expected Failure | Test compiled but failed on unloading assertion due to the strong reference in `ScriptEngine._currentAlc`. |
| 4 | **GREEN** | `CollectibleAssemblyLoadContext_LoadsAndUnloadsCleanly` (Iteration 2) | `ScriptEngine.UnloadCurrentAlc` | **PASSED** | Added `UnloadCurrentAlc` to clear the strong reference and trigger GC collections; ALC successfully collected. |
| 5 | **GREEN** | `HotReload_UpdatesSequencerStepValuesDynamically` | `ScriptEngine.LoadAndRunTrack` | **PASSED** | Sequencer BPM and steps were verified to update dynamically after first load and second hot-reload. |

## Verification Command Output
```
Serie de pruebas para C:\Repos\FuriMusicConsole\tests\FuriMusicConsole.Tests\bin\Debug\net10.0\FuriMusicConsole.Tests.dll (.NETCoreApp,Version=v10.0)
1 archivos de prueba en total coincidieron con el patrón especificado.

Correctas! - Con error:     0, Superado:    66, Omitido:     0, Total:    66, Duración: 2 s - FuriMusicConsole.Tests.dll (net10.0)
```
