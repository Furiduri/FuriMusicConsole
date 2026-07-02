# Tasks: Bootstrap Music Synthesizer

## Review Workload Forecast

| Field | Value |
|-------|-------|
| Estimated changed lines | 800 - 1200 |
| 400-line budget risk | High |
| Chained PRs recommended | Yes |
| Suggested split | PR 1 (Projects Setup & Math Lib) → PR 2 (DSP Engine) → PR 3 (Roslyn Scripting) → PR 4 (CLI & NAudio Player) |
| Delivery strategy | ask-on-risk |
| Chain strategy | feature-branch-chain |

Decision needed before apply: No
Chained PRs recommended: Yes
Chain strategy: feature-branch-chain
400-line budget risk: High

### Suggested Work Units

| Unit | Goal | Likely PR | Notes |
|------|------|-----------|-------|
| 1 | Setup dotnet solution structure & FuriMusicConsole.Core projects, write NoteConverter with xUnit tests | PR 1 | Base branch; tests/docs included |
| 2 | Implement DSP oscillators, mixer, envelope, and offline WAV exporter with xUnit tests | PR 2 | Depends on PR 1 |
| 3 | Implement Roslyn dynamic compilation module in FuriMusicConsole.Scripting with tests | PR 3 | Depends on PR 2 |
| 4 | Implement FuriMusicConsole.CLI project with Spectre.Console visual UI & NAudio output | PR 4 | Final integration, depends on PR 3 |

## Phase 1: Foundation / Infrastructure
- [x] 1.1 Create solution file `FuriMusicConsole.sln` and folder structures `src` and `tests`.
- [x] 1.2 Create `src/FuriMusicConsole.Core/FuriMusicConsole.Core.csproj` targeting .NET 10.
- [x] 1.3 Create `tests/FuriMusicConsole.Tests/FuriMusicConsole.Tests.csproj` targeting .NET 10 with xUnit references.
- [x] 1.4 Add project references: FuriMusicConsole.Tests references FuriMusicConsole.Core.
- [x] 1.5 Implement `src/FuriMusicConsole.Core/Theory/NoteConverter.cs` (frequency conversion, note parsing, scale/chord generation).
- [x] 1.6 Implement `tests/FuriMusicConsole.Tests/NoteConverterTests.cs` (verify conversions, validation boundaries).

## Phase 2: Core DSP & Exporter
- [x] 2.1 Implement `src/FuriMusicConsole.Core/DSP/IOscillator.cs` and waveform oscillators (Sine, Square, Triangle, Sawtooth).
- [x] 2.2 Implement `src/FuriMusicConsole.Core/DSP/AdsrEnvelope.cs` volume envelope logic.
- [x] 2.3 Implement `src/FuriMusicConsole.Core/DSP/Mixer.cs` supporting stereo playback and clipping prevention.
- [x] 2.4 Implement `src/FuriMusicConsole.Core/DSP/Sequencer.cs` tracking steps, BPM, and note trigger scheduling.
- [x] 2.5 Implement `src/FuriMusicConsole.Core/IO/WavExporter.cs` for offline stereo WAV rendering.
- [x] 2.6 Implement `tests/FuriMusicConsole.Tests/DspTests.cs` (verify wave math, ADSR states, and mixer).

## Phase 3: Roslyn Scripting
- [x] 3.1 Create `src/FuriMusicConsole.Scripting/FuriMusicConsole.Scripting.csproj` adding Microsoft.CodeAnalysis.CSharp.Scripting package.
- [x] 3.2 Implement `src/FuriMusicConsole.Scripting/ScriptEngine.cs` wrapper compile-and-run API.
- [x] 3.3 Implement `tests/FuriMusicConsole.Tests/ScriptingTests.cs` testing scripting engine on dummy variables.

## Phase 4: CLI Presentation & NAudio Real-time Playback
- [x] 4.1 Create `src/FuriMusicConsole.CLI/FuriMusicConsole.CLI.csproj` adding NAudio and Spectre.Console.
- [x] 4.2 Add FuriMusicConsole.Core and FuriMusicConsole.Scripting references to FuriMusicConsole.CLI.
- [x] 4.3 Implement `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs` (NAudio ISampleProvider implementation reading Core engine).
- [x] 4.4 Implement `src/FuriMusicConsole.CLI/Program.cs` console REPL loop, script entry, and Spectre.Console visualization.
- [x] 4.5 Verify end-to-end flow: running script updates active synth parameters without real-time sound dropouts.
