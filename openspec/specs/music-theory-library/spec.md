# Spec: Music Theory Library

## Intent
Provide a robust and testable library of music theory calculations, including MIDI note-to-frequency conversions, scale intervals, chord formulations, and note name parsing.

## Requirements

### Note to Frequency Conversion
- `REQ-MT-01`: The library MUST convert MIDI note numbers to frequencies in Hertz.
- `REQ-MT-02`: The frequency conversion formula MUST be $f = 440 \cdot 2^{(n-69)/12}$, where $A4$ (MIDI note 69) is defined as exactly 440.0 Hz.
- `REQ-MT-03`: The library MUST reject MIDI note values outside the valid range of `[0, 127]` with an `ArgumentOutOfRangeException`.

### Note Name Parsing
- `REQ-MT-04`: The library MUST parse string representations of notes (e.g., "C4", "A#4", "Gb3") into their corresponding MIDI note numbers.
- `REQ-MT-05`: Case-insensitive parsing MUST be supported (e.g., "a#4" matches "A#4").
- `REQ-MT-06`: Out-of-range octaves or invalid note names MUST throw a `FormatException`.

### Scale and Chord Interval Generators
- `REQ-MT-07`: The library MUST generate scale steps given a root MIDI note and a scale type (at minimum Major and Natural Minor).
- `REQ-MT-08`: The library MUST generate chord note sequences given a root MIDI note and a chord type (at minimum Major triad and Minor triad).

## Scenarios

### Scenario 1: Successful MIDI Note to Frequency Mapping
- **Given** the music theory library is initialized
- **When** MIDI note number 69 (A4) is converted to frequency
- **Then** the result MUST be 440.0 Hz (within 0.001 Hz tolerance)
- **When** MIDI note number 60 (C4) is converted to frequency
- **Then** the result MUST be 261.626 Hz (within 0.001 Hz tolerance)

### Scenario 2: Out of Range MIDI Note Rejection
- **Given** the music theory library is initialized
- **When** MIDI note number 128 is converted to frequency
- **Then** the library MUST throw an `ArgumentOutOfRangeException`
- **When** MIDI note number -1 is converted to frequency
- **Then** the library MUST throw an `ArgumentOutOfRangeException`

### Scenario 3: Parsing Valid and Invalid Note Names
- **Given** the music theory library is initialized
- **When** parsing the note name "C4"
- **Then** the result MUST be MIDI note 60
- **When** parsing the note name "a#4" (case-insensitive)
- **Then** the result MUST be MIDI note 70
- **When** parsing an invalid note name "H9"
- **Then** the library MUST throw a `FormatException`

### Scenario 4: Scale Note Generation
- **Given** a root note of MIDI 60 (C4) and Major scale type
- **When** generating the scale notes
- **Then** the scale notes MUST be `[60, 62, 64, 65, 67, 69, 71, 72]`
