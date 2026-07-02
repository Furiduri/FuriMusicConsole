# Spec: Scripting REPL (Modified)

## Intent
Adapt the existing live-compilation environment to watch a raw text file `live.txt` at the root, parse custom DSL lines to configure the synthesizer parameters, and handle legacy code or invalid lines gracefully without throwing unhandled exceptions.

## Requirements

### File Watching and Hot Reloading
* **REQ-REP-DSL-01**: The system MUST watch the file `live.txt` at the application root for file changes.
* **REQ-REP-DSL-02**: Upon detecting a change, the system MUST parse the file asynchronously to avoid blocking the main audio thread.

### Custom DSL Parser Directives
* **REQ-REP-DSL-03**: The DSL parser MUST support configuring the following synthesizer parameters:
  * `bpm <value>`: Configure tempo (beats per minute).
  * `oscillator <type>`: Set the oscillator wave type (`sine`, `square`, `triangle`, `sawtooth`).
  * `adsr <attack> <decay> <sustain> <release>`: Define envelope parameters.
  * `clear`: Clear all sequence steps.
  * `step <index> <note>`: Set note names (e.g. `A4`, `C5`) on sequencer steps (indices 0 to 15).
* **REQ-REP-DSL-04**: Directives MUST be case-insensitive and ignore leading/trailing whitespace.

### Backward Compatibility and Exception Safety
* **REQ-REP-DSL-05**: If the parser encounters lines that are not valid DSL directives (such as legacy C# scripts), the system MUST ignore those lines and continue parsing valid lines.
* **REQ-REP-DSL-06**: The system MUST NOT throw unhandled exceptions due to invalid commands, format mismatches, or system file locks.
* **REQ-REP-DSL-07**: Parsing errors MUST be captured and reported to the user-visible logger while retaining the last valid synthesizer configuration.

## Scenarios

### Scenario 1: Parsing Valid DSL Directives
* **Given** the synthesizer is running with default settings
* **When** a valid directive line `bpm 128` is written to `live.txt`
* **Then** the system MUST update the synthesizer's BPM to 128
* **And** the audio playback tempo MUST adjust dynamically

### Scenario 2: Handling Sequential Step Programming and Clear
* **Given** a sequencer sequence containing multiple programmed notes
* **When** `live.txt` contains `clear` followed by `step 0 A4` and `step 4 E4`
* **Then** the sequencer MUST clear all previous notes
* **And** the sequencer MUST program step 0 with `A4` and step 4 with `E4`

### Scenario 3: Graceful Failure on Legacy C# Code
* **Given** a user writes legacy C# code (e.g., `var x = 12;`) or random text to `live.txt`
* **When** the file watcher triggers a reload
* **Then** the system MUST report parsing errors to the console output
* **And** the synthesizer MUST continue executing the last valid state without crashing or stopping audio playback
