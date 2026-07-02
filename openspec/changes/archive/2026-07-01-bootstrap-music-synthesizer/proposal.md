# Proposal: Bootstrap Music Synthesizer

## Intent
Build a C# .NET 10 console-based music synthesizer engine that supports real-time execution, interactive CLI control, live C# scripting via Roslyn, and high-quality offline WAV exports.

## Scope

### In Scope
- Setup of modern .NET 10 solution structure with xUnit unit tests.
- Core DSP engine (Sine, Square, Triangle, Sawtooth, ADSR envelope, Mixer, Sequencer).
- C# Roslyn Scripting integration for compiling and evaluating scripts at runtime.
- Interactive CLI (Spectre.Console) with step visualizer and script input terminal.
- NAudio player output for Windows real-time audio playback.
- Offline WAV exporter (24-bit/32-bit stereo WAV generation).

### Out of Scope
- Desktop GUI (WPF, WinForms, or MAUI).
- VST plugins or MIDI hardware integration.

## Capabilities

### New Capabilities
- `music-theory-library`: Math for scales, chords, and frequency mapping.
- `dsp-engine`: C# digital signal processing nodes (oscillators, mixer, ADSR).
- `scripting-repl`: Live C# script execution altering synth parameters.
- `wav-exporter`: Stereo WAV rendering engine.
- `audio-output`: Low-latency audio player using NAudio.

### Modified Capabilities
None

## Approach
Multi-project modular architecture (.NET 10 solution). The core DSP and sequencing engine is decoupled from audio driver hardware (NAudio) to allow platform-independent unit testing via xUnit. Script compilation and execution are run on a dedicated background thread to prevent audio playback dropouts.

## Affected Areas

| Area | Impact | Description |
|------|--------|-------------|
| `FuriMusicConsole.sln` | New | Solution file |
| `src/FuriMusicConsole.Core/` | New | Class library for DSP, Sequencer, and WAV Exporter |
| `src/FuriMusicConsole.Scripting/` | New | Class library wrapping Roslyn Scripting API |
| `src/FuriMusicConsole.CLI/` | New | Console UI and real-time audio playback |
| `tests/FuriMusicConsole.Tests/` | New | xUnit unit tests |

## Risks

| Risk | Likelihood | Mitigation |
|------|------------|------------|
| GC pauses or Roslyn compile lag causing audio glitches | Medium | Run compilations on background tasks; avoid heap allocations inside the hot audio render path. |
| Roslyn startup warmup lag | Low | Pre-compile a dummy script in the background at app startup. |

## Rollback Plan
Delete solution and project folders and clean the git working tree.

## Dependencies
- Microsoft.CodeAnalysis.CSharp.Scripting
- NAudio (Windows playback)
- Spectre.Console (CLI visualization)

## Success Criteria
- [ ] Solution compiles cleanly on .NET 10.
- [ ] xUnit tests pass for wave math and scripting evaluation.
- [ ] Live scripting changes synth parameters without audio dropouts.
- [ ] Synthesizer exports valid stereo WAV files.
