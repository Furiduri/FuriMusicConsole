# Spec: Audio Output (Modified)

## Intent
Expose real-time playhead and timing details to coordinate a non-blocking 10 FPS visual playback loop in the CLI interface.

## Requirements

### Real-Time Playhead Tracking
* **REQ-AUD-MOD-01**: The audio engine/sequencer MUST expose the active step index and current playhead position (in seconds or samples).
* **REQ-AUD-MOD-02**: The playback timeline MUST be updated and redrawn at a rate of 10 frames per second (FPS).

### Non-Blocking Interactive CLI Loop
* **REQ-AUD-MOD-03**: The interactive loop MUST render UI updates without blocking or stalling on keyboard inputs.
* **REQ-AUD-MOD-04**: Keyboard controls (including spacebar to toggle play/pause, and 'q' to exit) MUST be polled using non-blocking API checks (`Console.KeyAvailable`).
* **REQ-AUD-MOD-05**: If no key is available during a loop tick, the loop MUST proceed immediately to process rendering updates.

## Scenarios

### Scenario 1: CLI Rendering at 10 FPS During Playback
* **Given** the audio player is actively playing
* **When** the visual rendering loop executes
* **Then** the system MUST retrieve the current playhead position and active step from the engine
* **And** the system MUST redraw the playback timeline at 10 FPS without dropping frames or interrupting audio

### Scenario 2: Non-Blocking Toggle Playback via Spacebar
* **Given** the player is playing and the 10 FPS loop is running
* **When** the user presses the spacebar
* **Then** `Console.KeyAvailable` MUST detect the keypress, read the key, and toggle the play/pause state
* **And** the audio engine MUST pause rendering without blocking the UI rendering

### Scenario 3: Non-Blocking Terminal Exit
* **Given** the player is running
* **When** the user presses 'q'
* **Then** the system MUST capture the 'q' key input, stop the playback thread, and exit the application cleanly
