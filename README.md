# FuriMusicConsole: Program Your Music in Real-Time

FuriMusicConsole is a lightweight, high-performance .NET 10 console-based music synthesizer. It allows developers to create, live-code, and synthesize electronic beats and sounds in real time using a custom DSL text file (`live.txt`), an embedded Web GUI, and Windows low-latency playback (NAudio) with automatic headless/silent driver fallback.

---

## Quick Path

To get the synthesizer running and hear your first loop:

1. **Build the solution:**
   ```bash
   dotnet build bootstrap-music-synthesizer.slnx
   ```
   The build also compiles the Web GUI client, so Node.js (with `npm`) must be on your `PATH`. On the first build it runs `npm ci` in `src/FuriMusicConsole.CLI/Web/client` to install the client dependencies.
2. **Run the CLI visualizer & web server:**
   ```bash
   dotnet run --project src/FuriMusicConsole.CLI
   ```
3. **Play the sequence:**
   Press the **Spacebar** in your console window. The playhead cursor (`●`) will start moving on the grid.
4. **Access the Web GUI:**
   Open [http://localhost:5080/](http://localhost:5080/) in your web browser. You'll see a premium glassmorphic dark-mode step sequencer and synth control dashboard.
5. **Live edit the music:**
   Open the [live.txt](file:///c:/Repos/FuriMusicConsole/live.txt) file in the root of the repository. Change parameters or note sequences. For example:
   ```text
   bpm 128
   oscillator triangle
   text: Hello World
   ```
   Save the file. The console and Web GUI will automatically sync in real-time without audio glitches!

---

## Project Structure

| Component | Location / Project | Responsibility | Key Technologies |
| :--- | :--- | :--- | :--- |
| **`live.txt`** | [live.txt](file:///c:/Repos/FuriMusicConsole/live.txt) (Root) | The active live-coding file using our custom musical DSL. | Custom Text DSL |
| **`FuriMusicConsole.Core`** | `src/FuriMusicConsole.Core` | Decoupled DSP engine, music theory math, DSL Parser, and WAV offline exporter. | C# 10 |
| **`FuriMusicConsole.CLI`** | `src/FuriMusicConsole.CLI` | Non-blocking 10 FPS UI, keyboard polling, NAudio driver, and embedded Web GUI Server. | NAudio, HttpListener, SSE, Spectre.Console |
| **`FuriMusicConsole.Tests`** | `tests/FuriMusicConsole.Tests` | xUnit suite containing unit and integration tests validating DSL parsing, DSP math, and web API sync. | xUnit, Strict TDD |

---

## Live-Coding Tutorial

When you run the CLI, you enter a visual dashboard displaying the **Synthesizer State**, the **Sequencer Pattern**, and an animated **Timeline**.

### 1. Live Controls (Console Keyboard)
Since the UI loop is non-blocking, you can press these hotkeys directly in the terminal:
* `[Spacebar]` - Toggle Play / Pause. (Features a smooth ~5ms fade-out to prevent clicks and pops!)
* `[S]` - Stop the sequencer and reset the playhead to step `00`.
* `[Q]` - Safe exit (frees NAudio hardware resources).

---

### 2. The Custom DSL Parser (`live.txt`)

You can edit [live.txt](file:///c:/Repos/FuriMusicConsole/live.txt) directly. The syntax is case-insensitive and line-based:

* **BPM (Beats Per Minute)**:
  `bpm 124`
* **Oscillator Type** (supports `sine`, `square`, `triangle`, `sawtooth`):
  `oscillator triangle`
* **ADSR Envelope** (Attack, Decay, Sustain, Release):
  `adsr 0.03 0.08 0.6 0.15`
* **Master Volume** (0.0 to 1.0):
  `volume 0.85`
* **Clear Sequence** (cls or clear):
  `clear`
* **Step Note Programming** (format: `<step_index>: <note>` or `step <step_index> <note>`):
  `0: E3`  
  `3: G3`  
  `7: A3`
* **Text Sound Macro** (algorithmic text-to-music pentatonic loop generator):
  `text: Hello World`

#### Example `live.txt`
```text
bpm 124
oscillator triangle
volume 0.8
adsr 0.03 0.08 0.6 0.15
clear
0: E3
3: E3
5: G3
7: E3
9: D3
11: C3
13: B2
```

---

### 3. Text-to-Sound Macro (`text: <string>`)

The macro translates any string value into a musical sequencer loop:
* **Step Indices**: String characters are mapped to steps `0` to `15` using `charIndex % 16`.
* **A Minor Pentatonic Scale**: Alphanumeric characters are converted to their ASCII values and mapped to the A Minor Pentatonic scale (`A3`, `C4`, `D4`, `E4`, `G4`, `A4`, `C5`, `D5`, `E5`, `G5`, `A5`, `C6`) ensuring a harmonious loop.
* **Silences**: Punctuation and spaces are converted to rests/silences (`null`), creating organic rhythmic spacing.

---

### 4. Web GUI Dashboard (`http://localhost:5080`)

The embedded Web GUI hosts a Single Page Application:
* **Sequencer Grid**: Click to toggle steps for each scale note.
* **Synth Settings**: Live sliders for BPM, Volume, ADSR envelope parameters, and waveform selection.
* **Real-time Bidirectional Sync**:
  * Changing values on the webpage instantly rewrites [live.txt](file:///c:/Repos/FuriMusicConsole/live.txt) and updates the DSP engine.
  * Saving edits directly to `live.txt` immediately pushes updates to the browser using Server-Sent Events (SSE).
  * An MD5 hash verification checks incoming updates to prevent recursive file-watcher feedback loops.

---

## Verification & Testing

The repository runs in strict Test-Driven Development (TDD) mode. To run the full test suite and confirm correctness:

```bash
dotnet test bootstrap-music-synthesizer.slnx
```

All 80 tests must pass, confirming:
* Note conversions and frequency mappings ($A4 = 440$ Hz).
* Pure oscillator waveforms (Sine, Square, Triangle, Saw) output bounds `[-1.0, 1.0]`.
* ADSR state transition interpolations.
* Mixer summation and master volume clipping protection.
* Custom DSL Parser keyword parsing, note mapping, and exception safety.
* Web API endpoints, HTML asset serving, and file-write MD5 collision matching.
* Smooth fade-out on pause execution.
