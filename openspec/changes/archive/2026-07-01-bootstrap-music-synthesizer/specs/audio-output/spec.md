# Spec: Audio Output

## Intent
Interface with low-latency Windows audio APIs using NAudio to stream real-time synthesizer buffer data on a dedicated high-priority background thread.

## Requirements

### Driver and Playback Interface
- `REQ-AUD-01`: The audio output module MUST use NAudio for streaming audio on Windows platforms.
- `REQ-AUD-02`: The module MUST initialize `WasapiOut` (Windows Audio Session API) or standard `WaveOutEvent` as a fallback.
- `REQ-AUD-03`: The audio playback thread MUST run as a high-priority background thread to ensure uninterrupted rendering and prevent glitches.

### Buffer Management
- `REQ-AUD-04`: The system MUST implement a pull-model using `ISampleProvider` or custom buffered streaming where the NAudio driver requests samples when its hardware buffers are low.
- `REQ-AUD-05`: The latency/buffer size SHOULD be configurable (defaulting to a latency of 50-100ms) to strike a balance between real-time responsiveness and system load.

### Control APIs
- `REQ-AUD-06`: The module MUST expose control APIs to Play, Pause, and Stop real-time audio playback.
- `REQ-AUD-07`: Setting master volume dynamically on the audio device MUST scale the playback amplitude linearly.

### Error Handling and Fallbacks
- `REQ-AUD-08`: If the default audio output device is unavailable or fails to initialize, the system MUST catch the exception and fall back to a silent output driver, reporting the error status.

## Scenarios

### Scenario 1: Successful Audio Initialization and Playback Start
- **Given** a functional Windows audio output device is present
- **When** the audio player is initialized and started
- **Then** the player state MUST transition to `Playing`
- **And** the background thread MUST begin calling the synthesizer's render logic to fill buffer packets

### Scenario 2: Pause and Resume Playback Control
- **Given** the audio player is in the `Playing` state
- **When** the Pause API is called
- **Then** the player state MUST transition to `Paused`
- **And** the audio stream MUST stop playing sound while retaining the playback state of the sequencer
- **When** the Play API is called again
- **Then** the player state MUST transition back to `Playing` and audio rendering MUST resume immediately

### Scenario 3: Falling Back on Device Unavailability
- **Given** no audio output hardware is connected or accessible
- **When** the audio player is initialized
- **Then** it MUST capture the initialization exception
- **And** it MUST fall back to `SilentAudioDevice` mode to prevent application crashes
- **And** the UI/logs MUST be notified with a warning description
