# Agent Instructions & Project Conventions

This repository follows strict architectural guidelines and developer patterns. Any AI agent modifying or extending this codebase **MUST** adhere to these rules.

---

## 1. Project Stack & Structure

The project is built on **C# .NET 10** using a modular, multi-project solution structure:

```
c:/Repos/FuriMusicConsole/
├── bootstrap-music-synthesizer.slnx  <- .NET 10 Solution file
├── AGENTS.md                         <- This file (Agent instructions)
├── README.md                         <- User documentation & quick start
├── live.txt                          <- Active live-coding DSL script
├── openspec/                         <- SDD specifications, proposals, and designs
├── src/
│   ├── FuriMusicConsole.Core/        <- Pure DSP engine, sequencer, WavExporter, and DSL parser
│   ├── FuriMusicConsole.Scripting/   <- Collectible ALC assembly engine (legacy/testing support)
│   └── FuriMusicConsole.CLI/         <- CLI visualizer loop, NAudio audio driver, and WebGuiServer
└── tests/
    └── FuriMusicConsole.Tests/       <- xUnit tests for all components
```

---

## 2. Core Architectural Decisions

### 2.1 Decoupled DSP Engine (Core)
* The `FuriMusicConsole.Core` library **MUST NOT** reference any audio hardware API or platform-specific audio driver libraries (like `NAudio`).
* All oscillator math, mixer algorithms, envelope shapers, and sequencer clock ticks must remain pure C# computations.
* This ensures that the DSP engine remains 100% platform-independent and can be unit-tested in headless CI environments (Linux, macOS, Windows).

### 2.2 Lightweight Embedded Web Server & Bidirectional DSL Sync
* The CLI application hosts a background-threaded HTTP/SSE server (`WebGuiServer.cs`) listening on `http://localhost:5080/`.
* It exposes a REST API (`POST /api/state`) and a Server-Sent Events stream (`GET /api/events`) to synchronize the synthesizer parameters, sequencer patterns, and active step cursor at 10 FPS with browser clients.
* **Feedback Loop Prevention:** To prevent infinite reload triggers when the Web UI rewrites parameters to `live.txt`, the server tracks the MD5/content hash of its writes in `LastWriteHash`. The `FileSystemWatcher` **MUST** compare the file's hash and skip hot-reloads if it matches the server's last written hash.

### 2.3 Zero-Allocation Real-time Audio Loops
* Inside `AudioPlayer.cs` and the audio sample buffer callback loop, you **MUST NOT** perform heap allocations (avoid `new`, Linq expressions, string concatenations, or dynamic resizing).
* Garbage Collection (GC) pauses on the hot audio thread will block buffer feeding and cause real-time playback stuttering.
* Pre-allocate float buffers, reuse voice references, and execute only numeric mathematical operations.

---

## 3. Coding Guidelines & Style

* **Language Version:** C# 10 / .NET 10 syntax features.
* **Namespaces:** Always use **file-scoped namespaces** to reduce nesting indentation:
  ```csharp
  namespace FuriMusicConsole.Core.DSP;
  ```
* **Naming Conventions:** Standard .NET PascalCase for class/method/property names; camelCase for local variables and parameters.
* **Nullable Reference Types:** Enabled project-wide. Always handle potential nulls, especially when parsing user input.
* **Warnings:** Treat warnings as errors. The codebase must compile with **0 warnings and 0 errors**.

---

## 4. Strict TDD & Testing Rules

The workspace runs in **Strict TDD Mode** (`strict_tdd: true` in `openspec/config.yaml`).

### 4.1 The TDD Cycle
Before adding any new feature:
1. **RED:** Write the unit/integration tests first. Ensure they fail to compile or throw a planned failure (e.g. `NotImplementedException`).
2. **GREEN:** Write the **minimum** production code necessary to make the tests pass. Fake returns are allowed temporarily to establish baseline structures.
3. **TRIANGULATE:** Add additional test cases with varying data to force generalization of the production logic (at least happy path + key edge case).
4. **REFACTOR:** Clean up, improve names, extract methods, and check that the tests still pass.

### 4.2 Assertion Quality Audit Rules
Trivial assertions are strictly banned. Every test assertion must satisfy:
1. **Tautologies are BANNED:** Never write `Assert.True(true)`, `Assert.Equal(1, 1)`, or similar tautologies.
2. **Type-Only checks must be coupled with value validation:** Asserting `Assert.NotNull(result)` alone is insufficient; you must verify properties of the returned object.
3. **Empty Collection Checks:** Checking that an array is empty is only valid if you set up specific empty-producing preconditions, and you accompany it with a test asserting a non-empty result for different input.
4. **Assertion visibility:** Assertions must target user-visible or API-visible behavior, not internal class fields or style class strings.

---

## 5. Development CLI Commands

* **Build Solution:**
  ```powershell
  dotnet build bootstrap-music-synthesizer.slnx
  ```
* **Execute Tests:**
  ```powershell
  dotnet test bootstrap-music-synthesizer.slnx
  ```
* **Run CLI Interactive Terminal & Web Server:**
  ```powershell
  dotnet run --project src/FuriMusicConsole.CLI
  ```
