## Exploration: file-watcher-live-coding

### Current State
- The CLI console application (`FuriMusicConsole.CLI`) currently uses a blocking `Console.ReadLine()` loop to receive C# expressions from standard input, compile them using Roslyn scripting APIs, and run them.
- Because `Console.ReadLine()` blocks the main thread, the Spectre.Console screen rendering (including the timeline and synthesizer status) does not update in real time. It only updates when the user enters a command and presses Enter.
- Live coding is done directly inside the console prompt, lacking proper IDE syntax highlighting, definition jumping, or autocomplete.

### Affected Areas
- `src/FuriMusicConsole.CLI/Program.cs` — The REPL loop will be replaced by a non-blocking `AnsiConsole.Live` render loop running at 10 FPS, with keyboard inputs checked via `Console.KeyAvailable`.
- `bootstrap-music-synthesizer.slnx` — Will be modified to include the new `LiveTrack` project for IDE autocomplete.
- `LiveTrack.cs` (New) — Root live-coding entry point class containing a `public static void Run(SynthScriptContext context)` method.
- `LiveTrack.csproj` (New) — A minimal project file at the root to provide autocomplete.
- `src/FuriMusicConsole.Scripting/ScriptEngine.cs` (or a new compiler class) — Modified or added to support parsing a full C# file using `CSharpSyntaxTree`, compiling it as a dynamic DLL with `CSharpCompilation`, loading it in a collectible `AssemblyLoadContext`, running the entry method, and unloading it to prevent memory leaks.

### Approaches
1. **Approach A: Separate Root Project (`LiveTrack.csproj`) for Autocomplete** — Place `LiveTrack.cs` and a minimal `LiveTrack.csproj` at the root. The project references the core/scripting DLLs and is registered in `.slnx`. The CLI application monitors changes to `LiveTrack.cs`, compiles it in memory, executes its static `Run` method, and unloads it.
   - Pros:
     - Full IDE autocomplete and error checking for `LiveTrack.cs` out-of-the-box.
     - Separates the static compilation unit from the CLI, meaning syntax errors in `LiveTrack.cs` during live editing will not break CLI builds or prevent the CLI from starting.
     - Extremely clean and simple structure.
   - Cons:
     - Adds a new `.csproj` file at the root folder of the repository.
   - Effort: Low/Medium

2. **Approach B: File Linking and Custom Target Exclusions** — Keep `LiveTrack.cs` at the root but link it inside the `FuriMusicConsole.CLI.csproj` as a linked item, manually excluding it from CLI's compile target using MSBuild configuration.
   - Pros:
     - Avoids adding a new `.csproj` file to the root of the repository.
   - Cons:
     - Brittle MSBuild configuration in `FuriMusicConsole.CLI.csproj` to ensure the file is exposed to the IDE for Intellisense but not statically built into the final executable.
     - IDE autocomplete support is less reliable in some editor setups for files excluded from compilation.
   - Effort: High

### Recommendation
We recommend **Approach A (Separate Root Project)** because it is the most robust and standard method in .NET to sandbox dynamic files, ensuring 100% reliable IDE autocomplete/Intellisense without brittle build configurations that could break the CLI's static compilation.

### Risks
- **Memory leaks from re-compilation**: Loading assembly after assembly dynamically will leak memory unless compiled and loaded inside a collectible `AssemblyLoadContext` that is immediately unloaded after execution.
- **File locking on save**: Editors often keep files locked briefly while saving, or fire multiple save events. This must be solved using a 100ms debounce timer and a robust file read loop that retries on `IOException` up to 5 times (with 20ms delays).
- **Infinite loops in user scripts**: Since the `Run` method executes on the main/background thread, a user script containing an infinite loop could freeze the application. The design should document this risk or run compilation executions with a timeout mechanism.

### Ready for Proposal
Yes — The orchestrator should proceed to define the proposal for introducing the non-blocking 10 FPS visualizer, file watching on `LiveTrack.cs`, dynamic compilation using Roslyn, and autocomplete via the `LiveTrack.csproj` at the root.
