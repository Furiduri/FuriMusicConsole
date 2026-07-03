# Spec Delta: Web GUI (sync-slot-layout-flattener-and-wav-export)

## Modified Requirements

* **REQ-WEB-20 (MODIFIED)**: The Step Sequencer card header MUST house the playback control buttons (play, pause, stop) as well as the Export (WAV / DSL) and Clear controls.

## Added Requirements

* **REQ-WEB-21**: The Text-to-Sound Macro control MUST support a target selection interface allowing the user to select either "Master" or a specific SoundSlot (from 0 to 7) as the macro's target.
* **REQ-WEB-22**: The system MUST support recursive pattern flattening. When exporting DSL, any step triggers referencing a nested slot (e.g. `slot(X)`) MUST be recursively expanded into their corresponding standard notes based on that slot's programmed steps.
* **REQ-WEB-23**: The sequencer playback MUST loop dynamically. The loop start and end boundaries MUST be determined based on the first and last programmed steps in the sequencer grid.
* **REQ-WEB-24**: The WAV export function MUST render the actual sequencer audio output corresponding to the programmed pattern and save it, ensuring it contains generated synthesizer audio and not silence.

## Scenarios

### Scenario 1: Repositioned Controls in Sequencer Header
* **Given** the Web UI is loaded
* **When** viewing the Step Sequencer card
* **Then** the Export (WAV / DSL) and Clear buttons MUST be rendered inside the card header next to the playback controls

### Scenario 2: Text-to-Sound Macro Target Selection
* **Given** the Text-to-Sound Macro modal or control panel is open
* **When** a user selects "Slot 3" as the target and enters a text macro
* **Then** the system MUST apply the generated synthesizer parameters to SoundSlot 3 instead of the Master parameters

### Scenario 3: Recursive Pattern Flattening during DSL Export
* **Given** the step sequencer pattern has a step triggering `slot(1)` at step 4
* **And** `slot(1)` has standard notes programmed
* **When** the user triggers a DSL export
* **Then** the exported DSL text MUST expand the `slot(1)` trigger at step 4 recursively into its underlying standard note sequence

### Scenario 4: Dynamic Loop Playback
* **Given** a sequence where the first active trigger is at step 4 and the last active trigger is at step 12
* **When** sequencer playback is running
* **Then** the sequencer MUST loop dynamically between step 4 and step 12

### Scenario 5: WAV Export Generates Audio
* **Given** a programmed sequencer pattern with active note triggers
* **When** the user clicks the WAV Export button
* **Then** the server MUST render the synthesizer audio output matching the pattern
* **And** the downloaded WAV file MUST contain the rendered audio waveforms and MUST NOT be silence
