# Technical Design: Sync Slot Layout Flattener and WAV Export

This document outlines the technical design for adding delegate-driven WAV export, recursive slot flattening for text sequence export, step-boundary tracking, and frontend control improvements.

## 1. Technical Approach

### 1.1 Delegate-Driven WAV Export
Instead of driving WAV export solely by reading directly from a `Mixer` instance (which bypasses parent sequencer configurations, envelopes, and state inside the active audio player), we will introduce a delegate-based input to `WavExporter.cs`. This allows the exporter to draw samples from any source matching `Action<float[], int, int>` (buffer, offset, count), specifically the audio loop provider.

```mermaid
graph TD
    A[WebGuiServer /api/export?type=wav] --> B[Reset & Play AudioPlayer]
    B --> C[WavExporter.Export]
    C --> D[Action delegate: AudioPlayer.Read]
    D --> E[BinaryWriter writes WAV stream]
    E --> F[Stop AudioPlayer]
```

### 1.2 Recursive Slot Flattener
To output a fully expanded text track representation of the sequence, the text export option must resolve nested slot references (`slot(X)`) to raw notes, adjusting step offsets dynamically relative to parent step positions. We will implement a depth-first traversal of the nested structures while tracking visited nodes to prevent cyclic references.

## 2. Architecture Decisions

* **Decision 1: Overload in `WavExporter`**: We add `Export(string, Action<float[], int, int>, double, WavBitDepth)` to decouple file output logic from concrete DSP implementations.
  * *Rationale*: Keeps the IO layer clean and enables direct rendering from the `AudioPlayer`.
* **Decision 2: Depth-First Recursion with Visited Tracker for Flattening**: A helper method in `WebGuiServer` resolves slots recursively.
  * *Rationale*: Avoids infinite loops if Slot A contains `slot(A)` or transitive cycles (e.g., Slot A -> Slot B -> Slot A).

## 3. Data Flow

### 3.1 Text Macro Generation with Slot Target
1. User chooses target (Master or Slot 0-7) in `TextMacro.vue`.
2. Input string posted to `/api/state` with payload `{"text": "...", "target": "slot_0"}`.
3. Backend parses text. If targeting a slot, formats steps as a block of DSL script and updates that slot using `SetSlot`. Otherwise, updates the master sequencer.

## 4. Proposed File Changes

### `src/FuriMusicConsole.Core/IO/WavExporter.cs`
* Add `Export` overload:
  ```csharp
  public static void Export(string filePath, Action<float[], int, int> sampleReader, double durationSeconds, WavBitDepth bitDepth)
  ```

### `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs`
* In `Read`, calculate step bounds dynamically based on the first and last non-empty steps in the sequencer.
* If `_currentStepIndex` goes out of bounds, reset it to the first programmed step index.

### `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`
* Update `HandleExport`:
  * Drive the `_audioPlayer` using the new delegate overload:
    ```csharp
    _audioPlayer.Reset();
    _audioPlayer.Play();
    WavExporter.Export(tempFile, (buf, off, cnt) => _audioPlayer.Read(buf, off, cnt), 4.0, WavBitDepth.Bits16);
    _audioPlayer.Stop();
    ```
  * Implement recursive `FlattenSteps(string?[] steps, int baseOffset, HashSet<string> visitedKeys, Dictionary<int, string> flatNotes)` to resolve step offsets for text format.
* Update `/api/state` handler to support `target` metadata parameter from text macro generation.

### `src/FuriMusicConsole.CLI/Web/client/src/components/TextMacro.vue`
* Add target select dropdown/select box mapping to `"master"` or `"slot_0"` through `"slot_7"`.
* Pass the selected target to `store.generateMacro(text, target)`.
* Remove the `Export` dropdown completely.

### `src/FuriMusicConsole.CLI/Web/client/src/components/StepSequencer.vue`
* Integrate "Clear" and "Export" (WAV & DSL/Text dropdown) button UI at the same level as Playback controls.
* Update the CSS/Inline styles grid representation of columns to dynamically construct column templates matching `steps.length`.

## 5. Testing Strategy

* **Unit Tests**:
  * Verify `WavExporter` delegate overload writes expected stream length and headers.
  * Verify `FlattenSteps` correctly resolves offset indices and detects circular loops.
  * Verify `AudioPlayer` step bounds correctly loops only between the first and last programmed steps.
