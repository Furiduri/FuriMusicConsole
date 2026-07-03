# Delta Spec: Web GUI (frontend-editor-instant-validation)

## Intent
Enhance the Web UI Live Editor component to provide instant feedback and validate/save DSL content trigger-by-trigger, styling the editor appropriately on validation errors.

## Modified Requirements

* **REQ-WEB-16** (MODIFIED): The Web UI MUST provide a live editor component to view/edit this text and display validation errors returned by the server.
  * **REQ-WEB-16-A** (ADDED): The live editor textarea MUST submit and compile the DSL content to the server when the textarea loses focus (blur).
  * **REQ-WEB-16-B** (ADDED): The live editor textarea MUST submit and compile the DSL content to the server when the user presses Enter (without the Shift key held). Pressing Shift+Enter MUST instead insert a newline.
  * **REQ-WEB-16-C** (ADDED): If validation errors are present in the editor state, the textarea MUST be styled with a red border to visually indicate the error condition.

---

## Scenarios

### Scenario 13: Instant Validation on Focus Loss (Blur)
* **Given** the Live Editor is open in the Web UI
* **When** the user edits the DSL content and clicks outside the textarea (triggering blur)
* **Then** the Web UI MUST send a `POST` request to `/api/live` with the updated DSL content to validate and compile

### Scenario 14: Instant Validation on Enter Key
* **Given** the Live Editor is focused in the Web UI
* **When** the user presses Enter without holding Shift
* **Then** the Web UI MUST intercept the keypress, prevent default newline insertion, and send a `POST` request to `/api/live` with the updated DSL content to validate and compile
* **When** the user presses Shift+Enter
* **Then** a newline MUST be inserted into the textarea, and NO `POST` request is sent

### Scenario 15: Validation Error Styling
* **Given** the Live Editor has invalid DSL content and validation errors are returned by the server
* **When** the Web UI processes the validation error state
* **Then** the Live Editor textarea MUST be styled with a red border
* **When** the user fixes the errors and successfully compiles the DSL
* **Then** the red border styling MUST be removed from the textarea
