# Spec: Scripting REPL (Modified)

## Intent
Replace the interactive CLI string execution with dynamic C# compilation and execution of a whole class file (`LiveTrack.cs`) loaded into a collectible assembly context for hot-reloaded track changes.

## Requirements

### Assembly Compilation and Dynamic Loading
* **REQ-REP-MOD-01**: The system MUST compile the retrieved C# code from `LiveTrack.cs` using Microsoft Roslyn (`Microsoft.CodeAnalysis.CSharp`).
* **REQ-REP-MOD-02**: The compiled assembly MUST be loaded into a custom, collectible `AssemblyLoadContext` to allow complete unloading.
* **REQ-REP-MOD-03**: The compiler MUST target .NET 10 standards and reference required assemblies (such as the core DSP libraries).

### Reflection and Execution
* **REQ-REP-MOD-04**: The system MUST search the dynamically loaded assembly for a class named `LiveTrack`.
* **REQ-REP-MOD-05**: The `LiveTrack` class MUST implement a parameterless constructor and expose a method with the signature `void Run(SynthScriptContext context)`.
* **REQ-REP-MOD-06**: The system MUST instantiate `LiveTrack` and execute `Run`, passing the active `SynthScriptContext`.

### Resource Cleanup and Error Handling
* **REQ-REP-MOD-07**: When a reload is triggered, the previous `AssemblyLoadContext` MUST be unloaded and resources garbage collected to prevent memory leaks.
* **REQ-REP-MOD-08**: Compilation errors or runtime execution exceptions MUST be captured.
* **REQ-REP-MOD-09**: Errors MUST be reported to the CLI visualizer without stopping audio playback or crashing the application.

## Scenarios

### Scenario 1: Successful Compilation and Execution of LiveTrack
* **Given** a valid C# file containing class `LiveTrack` with `Run(SynthScriptContext context)` method
* **When** the file is parsed and compiled
* **Then** the compiled class MUST execute against the current synthesizer context
* **And** the active track configuration MUST update without stopping audio playback

### Scenario 2: Assembly Unloading and Memory Leak Prevention
* **Given** an active `LiveTrack` instance is running in a collectible `AssemblyLoadContext`
* **When** a new code update is compiled successfully
* **Then** the previous `AssemblyLoadContext` MUST be unloaded
* **And** all references to the old assembly MUST be released for garbage collection

### Scenario 3: Graceful Handling of Compilation Failures
* **Given** `LiveTrack.cs` contains syntax errors
* **When** the compilation is attempted
* **Then** the system MUST capture the compilation diagnostics and report them to the CLI visualizer
* **And** the currently playing track state MUST continue unmodified
