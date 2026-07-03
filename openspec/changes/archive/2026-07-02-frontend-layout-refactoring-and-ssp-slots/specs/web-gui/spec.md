# Spec Delta: Web GUI

## Added Requirements

* **REQ-WEB-17**: The Step Sequencer Pattern MUST support programming slots (slot(0) through slot(7)) in addition to notes.
* **REQ-WEB-18**: The Web UI MUST display a reactive SSE connection indicator reflecting active, connecting, and closed states.

## Modified Requirements

None.

## Added Scenarios

### Scenario 10: Programming Step Sequencer Slots
* **Given** the step sequencer interface is loaded in the Web UI
* **When** a user programs a step using a slot from `slot(0)` through `slot(7)`
* **Then** the Step Sequencer Pattern MUST store and transmit the slot value instead of a standard note.

### Scenario 11: Reactive SSE Connection Status Indicator
* **Given** the Web UI is open in a browser
* **When** the SSE stream connection status changes between active, connecting, and closed
* **Then** the Web UI MUST display the corresponding state on the connection indicator reactively.
