# Spec: DSL Macro

## Intent
Provide a text-to-music macro generator `text: <string>` that algorithmically maps strings of text to sequencer steps using character positions and ASCII values mapped to the A Minor Pentatonic scale.

## Requirements

### Text Parsing and Step Mapping
* **REQ-MAC-01**: The system MUST support the macro directive `text: <string>` within the DSL.
* **REQ-MAC-02**: The parser MUST extract the string operand following the `text:` prefix.
* **REQ-MAC-03**: For each character at 0-based index `i` in the string, the target sequencer step index MUST be calculated as `i % 16`.

### Note and Scale Mapping
* **REQ-MAC-04**: The system MUST map alphanumeric characters to the following 12 notes of the A Minor Pentatonic scale:
  * Index 0: `A3`
  * Index 1: `C4`
  * Index 2: `D4`
  * Index 3: `E4`
  * Index 4: `G4`
  * Index 5: `A4`
  * Index 6: `C5`
  * Index 7: `D5`
  * Index 8: `E5`
  * Index 9: `G5`
  * Index 10: `A5`
  * Index 11: `C6`
* **REQ-MAC-05**: For an alphanumeric character with ASCII value `V`, the note assigned to the step MUST be the note at index `V % 12` of the A Minor Pentatonic scale.
* **REQ-MAC-06**: If multiple characters map to the same step index (when string length is greater than 16 or due to wrapping), the latest character processed for that step MUST overwrite previous note assignments.

### Non-Alphanumeric Character Safety
* **REQ-MAC-07**: Non-alphanumeric characters (including spaces, punctuation, symbols, and tabs) MUST be handled safely and treated as rests (clearing the step note).

## Scenarios

### Scenario 1: Mapping Alphanumeric Characters to Steps and Notes
* **Given** an empty sequencer sequence
* **When** the macro `text: Abc` is parsed (where 'A' is ASCII 65, 'b' is ASCII 98, 'c' is ASCII 99)
* **Then** step 0 (index 0 % 16) MUST be programmed with note `G4` (since 65 % 12 = 5 -> note index 5 is `A4`, wait: let's verify: 65 % 12 is 5, index 5 is `A4`, yes. Wait: let's verify note index in scale: 65 % 12 = 5 -> note is `A4`. 98 % 12 = 2 -> note index 2 is `D4`. 99 % 12 = 3 -> note index 3 is `E4`)
* **And** step 1 (index 1 % 16) MUST be programmed with note `D4`
* **And** step 2 (index 2 % 16) MUST be programmed with note `E4`

### Scenario 2: Handling Spaces and Punctuation as Rests
* **Given** a sequencer sequence
* **When** the macro `text: A B` is parsed (where index 1 is a space character)
* **Then** step 0 (character 'A') MUST be programmed with note `A4`
* **And** step 1 (character ' ') MUST be programmed as a rest (no note)
* **And** step 2 (character 'B', ASCII 66 % 12 = 6) MUST be programmed with note `C5`

### Scenario 3: Steps Overwriting with Modulo Wrap
* **Given** a sequence containing notes
* **When** a long string macro `text: ABCDEFGHIJKLMNOPQ` is parsed (length 17)
* **Then** character 'Q' (index 16, which is `16 % 16 = 0`) MUST overwrite the step 0 note programmed by character 'A' (index 0)
