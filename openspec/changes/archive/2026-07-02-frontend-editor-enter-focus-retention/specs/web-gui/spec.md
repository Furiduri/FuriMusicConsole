# Delta Spec: Web GUI - Frontend Editor Enter Focus Retention

## Capability: web-gui

### Requirements

#### MODIFIED Requirements
* **REQ-WEB-16-B**: The live editor textarea MUST submit and compile the DSL content to the server when the user presses Enter (without the Shift key held). Pressing Shift+Enter MUST instead insert a newline. Additionally, when Enter (without Shift) is pressed, the textarea MUST NOT lose focus (focus MUST be retained).

---

### Scenarios

#### MODIFIED Scenarios

##### Scenario 14: Instant Validation on Enter Key
* **Given** the Live Editor is focused in the Web UI
* **When** the user presses Enter without holding Shift
* **Then** the Web UI MUST intercept the keypress, prevent default newline insertion, and send a `POST` request to `/api/live` with the updated DSL content to validate and compile
* **And** the Live Editor textarea MUST NOT lose focus (it MUST retain input focus)
* **When** the user presses Shift+Enter
* **Then** a newline MUST be inserted into the textarea, and NO `POST` request is sent
