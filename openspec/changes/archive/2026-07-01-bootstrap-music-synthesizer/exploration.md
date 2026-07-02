## Exploration: Bootstrap C# .NET 10 modular music synthesizer console application with live C# scripting (Roslyn) and high-quality WAV exporting (using NAudio)

### Current State
The workspace is currently empty (containing only the `.atl` directory and `openspec/config.yaml`). There is no solution structure, source code, or testing framework established.

### Affected Areas
- `FuriMusicConsole.sln` — Solution file to coordinate the project assembly references.
- `src/FuriMusicConsole.Core/` — Class library containing core DSP classes (oscillators, envelopes, filters, mixers), sequencer, and offline WAV exporter.
- `src/FuriMusicConsole.Scripting/` — Class library wrapping Roslyn Scripting API for script compilation and loading.
- `src/FuriMusicConsole.CLI/` — Console application implementing the Spectre.Console interactive interface and the NAudio real-time output player.
- `tests/FuriMusicConsole.Tests/` — Unit tests using xUnit, testing DSP components and script evaluation.

### Approaches
1. **Multi-Project Modular Architecture** — Separates the synthesizer into logical layers: Core DSP, Roslyn Compilation, CLI Presentation, and Unit Tests.
   - Pros: Clean separation of concerns; simplifies strict TDD-driven testing of DSP math without UI/host dependencies; makes DSP core reusable; isolated threads for UI, audio, and compilation.
   - Cons: Higher initial boilerplate structure to set up.
   - Effort: Medium

2. **Monolithic Single Console Application** — Combines UI, script compiler, audio playback, and DSP into one project.
   - Pros: Simplest setup phase; script compiler can load the running assembly context with no disk path lookup.
   - Cons: Spaghetti architecture risks coupling UI rendering with audio generation math; harder to isolate units for testing; violates clean design principles.
   - Effort: Low

### Recommendation
Option 1 (Multi-Project Modular Architecture). It ensures we maintain a clean separation between critical, real-time sound engine mathematics (`FuriMusicConsole.Core`) and interactive CLI presentation/audio output (`FuriMusicConsole.CLI`). This separation is critical for fulfilling the `testing.strict_tdd = true` constraint, as we can test pure DSP nodes in isolation.

### Risks
- **Audio Thread Latency & Glitches**: Garbage collection or blocking scripting compilation on the active playback thread will cause audio dropouts (pops/clicks). We must run compilation on a background task and run sound loop math without runtime allocations.
- **NAudio OS Dependencies**: NAudio uses Windows API hooks for output playback. The core synthesis engine and WAV file exporter must be kept platform-independent, leaving only the real-time audio out loop specific to the Windows CLI target.
- **Roslyn Warmup**: Compilation of scripts has a slow start time on first execution. We should perform a background warmup compilation when booting.

### Ready for Proposal
Yes — the orchestrator should tell the user that the exploration of the modular architecture is complete and we are ready to proceed with generating the formal specification.
