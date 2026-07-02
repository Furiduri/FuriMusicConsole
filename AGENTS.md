# Agent Instructions & Project Conventions

This repository follows strict architectural guidelines and developer patterns. Any AI agent modifying or extending this codebase **MUST** adhere to these rules.

---

## 1. Project Stack & Structure

The project is built on **C# .NET 10** using a modular, multi-project solution structure:

```
c:/Repos/FuriMusicConsole/
├── bootstrap-music-synthesizer.slnx  <- .NET 10 Solution file
├── AGENTS.md                         <- This file (Agent instructions)
├── openspec/                         <- SDD specifications, proposals, and designs
├── src/
│   ├── FuriMusicConsole.Core/        <- Pure DSP engine, sequencer, and WAV exporter
│   ├── FuriMusicConsole.Scripting/   <- Roslyn C# Scripting engine compilation
│   └── FuriMusicConsole.CLI/         <- CLI UI (Spectre.Console) and audio player (NAudio)
└── tests/
    └── FuriMusicConsole.Tests/       <- xUnit tests for all components
```

---

## 2. Core Architectural Decisions

### 2.1 Decoupled DSP Engine (Core)
* The `FuriMusicConsole.Core` library **MUST NOT** reference any audio hardware API or platform-specific audio driver libraries (like `NAudio`).
* All oscillator math, mixer algorithms, envelope shapers, and sequencer clock ticks must remain pure C# computations.
* This ensures that the DSP engine remains 100% platform-independent and can be unit-tested in headless CI environments (Linux, macOS, Windows).

### 2.2 Non-Blocking Scripting Execution (Scripting)
* Script compilation using Microsoft Roslyn (`Microsoft.CodeAnalysis.CSharp.Scripting`) takes substantial CPU time (100ms+).
* Script evaluations **MUST** run asynchronously on background thread-pool tasks (`Task.Run`).
* Once compilation succeeds, parameters or active synthesizer voices must be swapped atomically and thread-safely to prevent audio thread under-runs (which cause clicks, pops, and audio dropouts).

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
* **Nullable Reference Types:** Enabled project-wide. Always handle potential nulls, especially when parsing user scripts.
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
4. **Assertion visibility:** Assertions must target user-visible or API-visible behavior, not internal class fields or Tailwind/CSS style class strings.

---

## 5. Development CLI Commands

* **Build Solution:**
  ```powershell
  dotnet build
  ```
* **Execute Tests:**
  ```powershell
  dotnet test
  ```
* **Run CLI Interactive Terminal:**
  ```powershell
  dotnet run --project src/FuriMusicConsole.CLI
  ```
