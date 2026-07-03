# Spec Delta: DSP Engine

## Added Requirements

* **REQ-DSP-12**: The system MUST define a unified interface `IActivePlayer` to track the state of active sound components, exposing a boolean property indicating whether playback is active.
* **REQ-DSP-13**: Both `SamplePlayer` and `NestedSequencerPlayer` MUST implement `IActivePlayer` to report their active playback status.
* **REQ-DSP-14**: When the main sequencer triggers a sound slot (either a WAV sample player or a nested DSL sequence player) on a given step, the sequencer's step progression MUST pause and wait at the current step.
* **REQ-DSP-15**: The main sequencer MUST NOT advance to the next step until the triggered `IActivePlayer` reports that its playback is complete (i.e. is no longer active).
* **REQ-DSP-16**: When the active player completes playback, the main sequencer MUST immediately resume step progression.

## Modified Requirements

None.

## Added Scenarios

### Scenario 4: Sequencer Gating on Active Sound Slot Playback
* **Given** a main sequencer playing a pattern with a sound slot triggered on Step 2
* **When** Step 2 triggers the sound slot and returns an active `IActivePlayer`
* **Then** the main sequencer MUST gate step progression and remain on Step 2
* **And** the main sequencer MUST NOT increment the step index even if the elapsed samples exceed the standard step duration

### Scenario 5: Sequencer Resumes After Sound Slot Playback Finishes
* **Given** the main sequencer is gated on Step 2 waiting for an active `IActivePlayer`
* **When** the active player completes playback and its active state transitions to false
* **Then** the main sequencer MUST resume step progression
* **And** the main sequencer MUST advance to Step 3 on the subsequent clock tick
