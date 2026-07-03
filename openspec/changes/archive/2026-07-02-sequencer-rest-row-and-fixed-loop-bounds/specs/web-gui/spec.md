# Delta Spec: Web GUI (sequencer-rest-row-and-fixed-loop-bounds)

## Intent
Update the Web GUI and step sequencer to support fixed minimum loop bounds, a dedicated rest row in the step sequencer grid, and proper rest note trigger processing.

## Modified and Added Requirements

* **REQ-WEB-23 (MODIFIED)**: The sequencer playback MUST loop dynamically. The loop start MUST be 0 and the loop end MUST be at least 16 (or higher if the last active step exceeds index 15).
* **REQ-WEB-25 (ADDED)**: The step reader MUST process `"r"` note values as a clean rest/silence, releasing active envelopes.
* **REQ-WEB-26 (ADDED)**: The StepSequencer grid in the Web UI MUST display a "Rest" row allowing users to program rests at specific steps.

---

## Scenarios

### Scenario 19 (MODIFIED): Dynamic Loop Playback with Fixed Minimum Bounds
* **Given** a sequence where the active steps do not exceed step index 15
* **When** sequencer playback is running
* **Then** the sequencer MUST loop dynamically between step 0 and step 16
* **Given** a sequence where the last active step is at index 20
* **When** sequencer playback is running
* **Then** the sequencer MUST loop dynamically between step 0 and step 21

### Scenario 21 (ADDED): Rest Note Step Trigger Processing
* **Given** a sequencer pattern containing the rest note `"r"`
* **When** the sequencer step reader processes the step containing the `"r"` note
* **Then** the system MUST process the step as a clean rest or silence and MUST release all active voice envelopes

### Scenario 22 (ADDED): Rest Row Display and Interaction
* **Given** the StepSequencer grid is loaded in the Web UI
* **When** a user views the grid interface
* **Then** the grid MUST display a "Rest" row alongside the pitch rows
* **When** the user programs a step in the "Rest" row
* **Then** the system MUST store the value as `"r"` for that step
