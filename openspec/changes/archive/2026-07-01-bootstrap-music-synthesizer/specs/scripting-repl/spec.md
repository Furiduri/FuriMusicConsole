# Spec: Scripting REPL

## Intent
Enable real-time dynamic alteration of synthesizer parameters (e.g., BPM, oscillator frequencies, ADSR settings, sequencer track notes) using C# Roslyn Scripting API compiled and executed dynamically on a background thread.

## Requirements

### Roslyn Integration and Script Execution
- `REQ-REP-01`: The REPL library MUST execute C# script code strings at runtime.
- `REQ-REP-02`: Scripts MUST be evaluated against a custom globals class (e.g., `SynthScriptContext`) exposing synthesizer control APIs.
- `REQ-REP-03`: Script execution and compilation MUST run on a background thread separate from the audio rendering thread to prevent playback dropouts.

### Parameter Alterations
- `REQ-REP-04`: The scripting API context MUST allow modification of the sequencer BPM.
- `REQ-REP-05`: The scripting API context MUST allow changing oscillator waveform types.
- `REQ-REP-06`: The scripting API context MUST allow setting ADSR parameters dynamically.
- `REQ-REP-07`: The scripting API context MUST allow programmatic clearing and programming of sequencer steps.

### Error Handling
- `REQ-REP-08`: Compilation errors MUST be caught, and details (error list, line numbers) MUST be returned to the caller.
- `REQ-REP-09`: Runtime evaluation exceptions MUST be caught and reported, preventing any crash of the console application.

### Startup Performance Optimization
- `REQ-REP-10`: The engine SHOULD run a background pre-compilation task during initialization with a simple dummy script to warm up the Roslyn compiler.

## Scenarios

### Scenario 1: Successful Compilation and Synthesizer Modification
- **Given** a scripting context initialized with a sequencer running at 120 BPM
- **When** the script `"Bpm = 140; SetOscillatorType(OscillatorType.Sawtooth);"` is executed
- **Then** the script execution MUST report success
- **And** the sequencer's active BPM MUST be updated to 140
- **And** the active oscillator type MUST be updated to Sawtooth

### Scenario 2: Handling Script Compilation Errors
- **Given** a scripting context initialized
- **When** the script `"Bpm = invalid_value;"` (syntactically incorrect) is executed
- **Then** the script execution MUST report failure
- **And** the result MUST contain compilation error details (diagnostics)
- **And** the synthesizer parameters MUST remain unchanged

### Scenario 3: Handling Script Runtime Exceptions
- **Given** a scripting context initialized
- **When** the script `"{ string s = null; int len = s.Length; }"` (NullReferenceException) is executed
- **Then** the script execution MUST catch the exception
- **And** report a runtime error to the console logs
- **And** the application MUST NOT crash or freeze
