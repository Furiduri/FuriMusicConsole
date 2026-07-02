# Spec: WAV Exporter

## Intent
Provide a high-fidelity offline renderer to write synthesizer performance output directly to standard stereo WAV audio files in 16-bit, 24-bit, or 32-bit format at a 44.1kHz sample rate.

## Requirements

### Output Specifications
- `REQ-WAV-01`: The exporter MUST write files adhering to the standard Microsoft RIFF WAVE file format.
- `REQ-WAV-02`: The exported audio MUST be stereo (2 channels) at a sample rate of exactly 44,100 Hz.
- `REQ-WAV-03`: The exporter MUST support three bit depths: 16-bit PCM, 24-bit PCM, and 32-bit IEEE Float.

### WAV Header and Chunk Integrity
- `REQ-WAV-04`: The exported file MUST contain a valid `RIFF` header chunk of type `WAVE`.
- `REQ-WAV-05`: The `fmt ` subchunk MUST accurately detail the number of channels (2), sample rate (44100), byte rate, block align, and bits per sample.
- `REQ-WAV-06`: The `data` subchunk MUST store the audio samples in interleaved format (L, R, L, R) and specify the correct data size in its header.

### Rendering Engine Interaction
- `REQ-WAV-07`: The exporter MUST render audio samples offline from the sequencer/mixer stream for a specified duration or number of bars, rather than recording in real-time.
- `REQ-WAV-08`: Scale/amplitude conversions MUST map sample float values `[-1.0, 1.0]` to the target bit depth:
  - **16-bit PCM**: Range `[-32768, 32767]` (signed short)
  - **24-bit PCM**: Range `[-8388608, 8388607]` (3-byte signed int)
  - **32-bit Float**: Range `[-1.0, 1.0]` (IEEE float)

## Scenarios

### Scenario 1: Exporting 16-Bit Stereo WAV
- **Given** a 5-second synthesizer sequence
- **When** the sequence is exported to a 16-bit WAV file at 44.1kHz
- **Then** the resulting file size MUST be exactly $44100 \cdot 5 \text{ seconds} \cdot 2 \text{ channels} \cdot 2 \text{ bytes per sample} + 44 \text{ bytes header} = 882,044$ bytes
- **And** the first 4 bytes of the file MUST match the ASCII characters "RIFF"
- **And** the format field at byte offset 8 MUST match the ASCII characters "WAVE"
- **And** the sample bits format field at byte offset 34 MUST be 16

### Scenario 2: Sample Value Mapping Validation
- **Given** an offline render stream producing a peak sample of `1.0` (L) and `-1.0` (R)
- **When** exporting to 16-bit PCM WAV
- **Then** the output byte sequence for these samples MUST correspond to `32767` and `-32768` respectively
- **When** exporting to 32-bit Float WAV
- **Then** the output byte sequence for these samples MUST correspond to IEEE float values `1.0f` and `-1.0f` respectively
