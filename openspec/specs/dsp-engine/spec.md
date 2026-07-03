# Spec: DSP Engine

## Intent
Define digital signal processing components for audio generation, including wave oscillators, ADSR envelopes, a mixing node, and sequencer timing.

## Requirements

### Waveform Oscillators
- `REQ-DSP-01`: The engine MUST support four basic oscillator types: Sine, Square, Triangle, and Sawtooth.
- `REQ-DSP-02`: Oscillator nodes MUST output samples in the range `[-1.0, 1.0]` for a given frequency and sample rate.
- `REQ-DSP-03`: The oscillator math for a sample index $i$ at sample rate $SR$ and frequency $f$ (with phase accumulation $\phi_i = 2\pi f / SR$) MUST be:
  - **Sine**: $y_i = \sin(\text{phase})$
  - **Square**: $y_i = \text{phase} < \pi ? 1.0 : -1.0$ (assuming phase in $[0, 2\pi)$)
  - **Sawtooth**: $y_i = 2.0 \cdot (\text{phase} / 2\pi) - 1.0$
  - **Triangle**: $y_i = 2.0 \cdot |2.0 \cdot (\text{phase} / 2\pi) - 1.0| - 1.0$

### ADSR Envelope
- `REQ-DSP-04`: The ADSR envelope MUST scale amplitude across four stages: Attack, Decay, Sustain, and Release.
- `REQ-DSP-05`: Attack, Decay, and Release parameters MUST represent durations in seconds, while Sustain represents a target amplitude level `[0.0, 1.0]`.
- `REQ-DSP-06`: Triggering a note release MUST transition the envelope to the Release stage from its current active level.

### Mixer
- `REQ-DSP-07`: The mixer MUST combine multiple audio input channel streams by summing sample values.
- `REQ-DSP-08`: The mixer MUST apply a Master Volume scaling factor `[0.0, 1.0]` to the final mixed output.
- `REQ-DSP-09`: The mixer MUST prevent hard digital clipping by clamping the output samples to `[-1.0, 1.0]`.

### Sequencer Timing
- `REQ-DSP-10`: The sequencer MUST schedule notes based on Beats Per Minute (BPM) and division steps.
- `REQ-DSP-11`: Step duration in samples MUST follow: $\text{step\_samples} = (60 / (\text{BPM} \cdot \text{steps\_per\_beat})) \cdot \text{sample\_rate}$.
- `REQ-DSP-12`: The system MUST define a unified interface `IActivePlayer` to track the state of active sound components, exposing a boolean property indicating whether playback is active.
- `REQ-DSP-13`: Both `SamplePlayer` and `NestedSequencerPlayer` MUST implement `IActivePlayer` to report their active playback status.
- `REQ-DSP-14`: When the main sequencer triggers a sound slot (either a WAV sample player or a nested DSL sequence player) on a given step, the sequencer's step progression MUST pause and wait at the current step.
- `REQ-DSP-15`: The main sequencer MUST NOT advance to the next step until the triggered `IActivePlayer` reports that its playback is complete (i.e. is no longer active).
- `REQ-DSP-16`: When the active player completes playback, the main sequencer MUST immediately resume step progression.

## Scenarios

### Scenario 1: Sine Oscillator Sample Generation
- **Given** a Sine oscillator with frequency 440 Hz at sample rate 44100 Hz
- **When** generating the first sample (time = 0.0s, phase = 0)
- **Then** the output value MUST be 0.0 (within 1e-5 tolerance)
- **When** generating the sample at phase = $\pi/2$
- **Then** the output value MUST be 1.0 (within 1e-5 tolerance)

### Scenario 2: ADSR State Transition
- **Given** an ADSR envelope with Attack=0.1s, Decay=0.1s, Sustain=0.5, Release=0.2s, at sample rate 44100 Hz
- **When** a note is triggered (Gate On)
- **Then** the envelope multiplier MUST ramp up from 0.0 to 1.0 over exactly 4410 samples (Attack stage)
- **When** 4410 samples have passed
- **Then** the envelope MUST transition to Decay and ramp down to 0.5 over the next 4410 samples
- **When** 8820 samples have passed
- **Then** the envelope MUST maintain the Sustain level of 0.5
- **When** the note is released (Gate Off)
- **Then** the envelope MUST ramp down from 0.5 to 0.0 over 8820 samples (Release stage)

### Scenario 3: Mixer Master Gain and Clipping Prevention
- **Given** a mixer with Master Volume set to 0.8
- **When** Channel 1 outputs 0.5 and Channel 2 outputs 0.5 (sum = 1.0)
- **Then** the mixer output sample MUST be exactly 0.8
- **When** Channel 1 outputs 0.9 and Channel 2 outputs 0.9 (sum = 1.8)
- **Then** the raw scaled sample is $1.8 \cdot 0.8 = 1.44$, which MUST be clamped to 1.0

### Scenario 4: Sequencer Gating on Active Sound Slot Playback
- **Given** a main sequencer playing a pattern with a sound slot triggered on Step 2
- **When** Step 2 triggers the sound slot and returns an active `IActivePlayer`
- **Then** the main sequencer MUST gate step progression and remain on Step 2
- **And** the main sequencer MUST NOT increment the step index even if the elapsed samples exceed the standard step duration

### Scenario 5: Sequencer Resumes After Sound Slot Playback Finishes
- **Given** the main sequencer is gated on Step 2 waiting for an active `IActivePlayer`
- **When** the active player completes playback and its active state transitions to false
- **Then** the main sequencer MUST resume step progression
- **And** the main sequencer MUST advance to Step 3 on the subsequent clock tick
