# Design: Bootstrap Music Synthesizer

## Technical Approach
Implement a multi-project .NET 10 solution splitting code into FuriMusicConsole.Core (for math, synthesis, and file operations), FuriMusicConsole.Scripting (for Roslyn compilation), and FuriMusicConsole.CLI (for user REPL interface and real-time audio playback using NAudio).

## Architecture Decisions

### Decision: Decoupled DSP Nodes
- **Choice**: Pure C# math classes with zero dependency on NAudio.
- **Alternatives considered**: Directly inheriting from NAudio's ISampleProvider or WaveStream inside Core.
- **Rationale**: Isolating the math allows running unit tests under any OS environment (Linux/macOS CI) and makes it trivial to write tests for oscillators, mixer, and ADSR envelopes.

### Decision: Double-Buffered NAudio Integration
- **Choice**: In FuriMusicConsole.CLI, implement an `ISampleProvider` wrapper that reads from the Core's Mixer / Sequencer state using a pre-allocated float buffer.
- **Alternatives considered**: Passing samples via files or network.
- **Rationale**: Real-time playback requires sub-millisecond feeding of audio buffers. Decoupling Core from NAudio while implementing NAudio's sample interface in the CLI project gives us both high performance and platform independence.

### Decision: Asynchronous Script Compilation
- **Choice**: Compile scripts using Roslyn C# Scripting on a separate background Thread/Task, and swap the active synth callback reference atomically.
- **Alternatives considered**: Compiling scripts inline on the audio callback thread.
- **Rationale**: Roslyn scripting compilation takes 100ms+ to compile, which would block the audio thread and cause massive audio buffer under-runs (clicks and pops).

## Data Flow
```
[User REPL input (CLI)] ──→ [Roslyn Scripting Engine (Scripting)]
                                       │ (Compiles & evaluates)
                                       ▼ (Updates variables)
[Audio Playback / Exporter] ──→ [DSP Mixer / Sequencer (Core)] ──→ [Oscillators / ADSR]
           │
           ▼
[Speaker Output (NAudio) / WAV Exporter]
```

## File Changes

| File | Action | Description |
|------|--------|-------------|
| `FuriMusicConsole.sln` | Create | Root solution file |
| `src/FuriMusicConsole.Core/FuriMusicConsole.Core.csproj` | Create | Core DSP class library |
| `src/FuriMusicConsole.Core/Theory/NoteConverter.cs` | Create | MIDI note conversions, scale/chord calculations |
| `src/FuriMusicConsole.Core/DSP/IOscillator.cs` | Create | Interface for oscillators |
| `src/FuriMusicConsole.Core/DSP/SineOscillator.cs` | Create | Sine wave math |
| `src/FuriMusicConsole.Core/DSP/SquareOscillator.cs` | Create | Square wave math |
| `src/FuriMusicConsole.Core/DSP/TriangleOscillator.cs` | Create | Triangle wave math |
| `src/FuriMusicConsole.Core/DSP/SawtoothOscillator.cs` | Create | Sawtooth wave math |
| `src/FuriMusicConsole.Core/DSP/AdsrEnvelope.cs` | Create | Attack, Decay, Sustain, Release volume modifier |
| `src/FuriMusicConsole.Core/DSP/Mixer.cs` | Create | Stereo voice mixing with clipping protection |
| `src/FuriMusicConsole.Core/DSP/Sequencer.cs` | Create | Track steps, BPM clock, and trigger events |
| `src/FuriMusicConsole.Core/IO/WavExporter.cs` | Create | Offline rendering to WAV |
| `src/FuriMusicConsole.Scripting/FuriMusicConsole.Scripting.csproj` | Create | Script compilation wrapper project |
| `src/FuriMusicConsole.Scripting/ScriptEngine.cs` | Create | Wrapper for Microsoft.CodeAnalysis.CSharp.Scripting |
| `src/FuriMusicConsole.CLI/FuriMusicConsole.CLI.csproj` | Create | Console executable project |
| `src/FuriMusicConsole.CLI/Program.cs` | Create | Main CLI loop, Spectre.Console UI, and NAudio host |
| `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs` | Create | NAudio playback wrapper feeding from Sequencer/Mixer |
| `tests/FuriMusicConsole.Tests/FuriMusicConsole.Tests.csproj` | Create | Unit test project |
| `tests/FuriMusicConsole.Tests/NoteConverterTests.cs` | Create | Tests for note-to-frequency conversions |
| `tests/FuriMusicConsole.Tests/DspTests.cs` | Create | Tests for oscillators and ADSR math |
| `tests/FuriMusicConsole.Tests/ScriptingTests.cs` | Create | Tests for dynamic script parameter changes |

## Interfaces / Contracts

```csharp
namespace FuriMusicConsole.Core.DSP;

public interface IOscillator
{
    float Frequency { get; set; }
    float GenerateSample(double time);
}

public class AdsrEnvelope
{
    public float AttackTime { get; set; } // seconds
    public float DecayTime { get; set; }  // seconds
    public float SustainLevel { get; set; } // 0.0 to 1.0
    public float ReleaseTime { get; set; } // seconds

    public float GetEnvelopeLevel(double timeSinceTrigger, double timeSinceRelease, bool isTriggered);
}

public class Mixer
{
    public float MasterVolume { get; set; } // 0.0 to 1.0
    public List<IOscillator> Voices { get; } = new();
    public void Read(float[] buffer, int offset, int count, double sampleRate);
}
```

## Testing Strategy

| Layer | What to Test | Approach |
|-------|-------------|----------|
| Unit | `NoteConverter.NoteToFrequency` mapping and validation | Verify A4 = 440Hz, check octave boundary conditions |
| Unit | Oscillator waveform sample limits | Check that output of Sine, Triangle, Saw, Square is bounded between [-1, 1] |
| Unit | ADSR math interpolation values | Verify Attack peaks at 1.0, Decay goes to Sustain, Release goes to 0.0 |
| Unit | Mixer audio combination | Confirm stereo mixing and check that mixer prevents arithmetic clipping |
| Unit | Script compilation & execution | Test loading a string script and updating parameters on an instance of a synth state |

## Migration / Rollout
No migration required.

## Open Questions
None.
