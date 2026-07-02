# FuriMusicConsole: Program Your Music in C#

FuriMusicConsole is a lightweight, high-performance .NET 10 console-based music synthesizer. It allows developers to create, live-code, and synthesize electronic beats and sounds in real time using C# hot-reloading, interactive visual timelines (Spectre.Console), and Windows low-latency playback (NAudio) with automatic headless/silent driver fallback.

---

## Quick Path

To get the synthesizer running and hear your first loop:

1. **Build the solution:**
   ```bash
   dotnet build bootstrap-music-synthesizer.slnx
   ```
2. **Run the CLI visualizer:**
   ```bash
   dotnet run --project src/FuriMusicConsole.CLI
   ```
3. **Play the sequence:**
   Press the **Spacebar** in your console window. The playhead cursor (`●`) will start moving on the grid.
4. **Live edit the music:**
   Open the [LiveTrack.cs](file:///c:/Repos/FuriMusicConsole/LiveTrack.cs) file in your IDE (VS Code, Rider, or Visual Studio). Change the BPM or oscillator settings:
   ```csharp
   context.Bpm = 140;
   ```
   Save the file (`Ctrl + S`). The CLI console will automatically detect, recompile, and hot-swap the sound engine in real time without audio glitches!

---

## Project Structure

| Component | Location / Project | Responsibility | Key Technologies |
| :--- | :--- | :--- | :--- |
| **`LiveTrack`** | [LiveTrack.csproj](file:///c:/Repos/FuriMusicConsole/LiveTrack.csproj) (Root) | Holds the active live-coding script. Used by IDEs to provide full autocomplete. | C# 10 |
| **`FuriMusicConsole.Core`** | `src/FuriMusicConsole.Core` | Decoupled DSP engine, music theory math, and WAV offline file writer. | C# 10 |
| **`FuriMusicConsole.Scripting`** | `src/FuriMusicConsole.Scripting` | Compiles and executes C# files dynamically in a collectible `AssemblyLoadContext`. | Roslyn, System.Reflection |
| **`FuriMusicConsole.CLI`** | `src/FuriMusicConsole.CLI` | Non-blocking 10 FPS UI, keyboard polling, and NAudio driver playback. | NAudio, Spectre.Console |
| **`FuriMusicConsole.Tests`** | `tests/FuriMusicConsole.Tests` | xUnit suite containing 66 unit tests validating the DSP math, scripting, and hot-reload. | xUnit, Strict TDD |

---

## Live-Coding Tutorial

When you run the CLI, you enter a visual dashboard displaying the **Synthesizer State**, the **Sequencer Pattern**, and an animated **Timeline**.

### 1. Live Controls (Console Keyboard)
Since the UI loop is non-blocking, you can press these hotkeys directly in the terminal:
* `[Spacebar]` - Toggle Play / Pause.
* `[S]` - Stop the sequencer and reset the playhead to step `00`.
* `[Q]` - Safe exit (frees NAudio hardware resources).

---

### 2. Autocomplete & Live Scripting
By opening the repository in your IDE, the compiler binds `LiveTrack.csproj` to reference the core assemblies. This gives you **100% full autocomplete, parameter hints, and compile warnings** inside `LiveTrack.cs`!

Every time you save the file, the engine hot-reloads your modifications.

#### Modifying the Sequencer (16-Step Pattern)
To clear the pattern and program a custom baseline:
```csharp
context.ClearSteps();
context.SetStep(0, "E3");
context.SetStep(3, "E3");
context.SetStep(5, "G3");
context.SetStep(7, "E3");
context.SetStep(9, "D3");
context.SetStep(11, "C3");
context.SetStep(13, "B2");
```

#### Altering Synthesis & Waveforms
To change the active oscillator waveform (supports `Sine`, `Square`, `Triangle`, `Sawtooth`):
```csharp
context.SetOscillatorType(OscillatorType.Sawtooth);
```

To modify the ADSR (Attack, Decay, Sustain, Release) envelope of the voices:
```csharp
// Parameters: Attack (sec), Decay (sec), Sustain (0.0 - 1.0), Release (sec)
context.SetAdsr(0.02f, 0.15f, 0.4f, 0.1f);
```

#### Example LiveTrack
```csharp
using FuriMusicConsole.Scripting;
using FuriMusicConsole.Core.DSP;

public class LiveTrack
{
    public void Run(SynthScriptContext context)
    {
        context.Bpm = 124;
        context.SetOscillatorType(OscillatorType.Triangle);
        context.SetAdsr(0.03f, 0.08f, 0.6f, 0.15f);
        
        context.ClearSteps();
        context.SetStep(0, "E3");
        context.SetStep(3, "E3");
        context.SetStep(5, "G3");
        context.SetStep(7, "E3");
        context.SetStep(9, "D3");
        context.SetStep(11, "C3");
        context.SetStep(13, "B2");
    }
}
```

---

## Advanced: Exporting to WAV File

The core DSP engine supports offline rendering. To export a programmed sequencer track to a high-quality 24-bit stereo WAV file, you can utilize the `WavExporter` API programmatically:

```csharp
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Core.IO;

var sequencer = new Sequencer();
var mixer = new Mixer();
var envelope = new AdsrEnvelope { AttackTime = 0.05f, ReleaseTime = 0.2f };

// Program steps...
sequencer.Steps[0] = "C3";
sequencer.Steps[4] = "G3";

// Render 10 seconds of audio to disk in 24-bit PCM at 44.1kHz
WavExporter.ExportToWav(
    "output_track.wav", 
    sequencer, 
    mixer, 
    envelope, 
    durationSeconds: 10.0, 
    sampleRate: 44100, 
    bitsPerSample: 24
);
```

---

## Verification & Testing

The repository runs in strict Test-Driven Development (TDD) mode. To run the full test suite and confirm mathematical and scripting correctness:

```bash
dotnet test bootstrap-music-synthesizer.slnx
```

All 66 tests must pass, confirming:
* Note conversions and frequency mappings ($A4 = 440$ Hz).
* Pure oscillator waveforms (Sine, Square, Triangle, Saw) output bounds `[-1.0, 1.0]`.
* ADSR state transition interpolations.
* Mixer summation and master volume clipping protection.
* Safe background-threaded script evaluations and exception handling.
* Dynamic Roslyn class file compilation and collectible `AssemblyLoadContext` unloading.
