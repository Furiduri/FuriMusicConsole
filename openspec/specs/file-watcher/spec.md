# Spec: File Watcher

## Intent
Monitor the user-editable `LiveTrack.cs` file at the root of the repository for changes and coordinate hot-reload compilation thread-safely.

## Requirements

### File Monitoring and Debouncing
* **REQ-FW-01**: The system MUST watch the single file named `LiveTrack.cs` located at the root of the repository.
* **REQ-FW-02**: The file watcher MUST ignore changes to other files or directories in the workspace.
* **REQ-FW-03**: The file watcher MUST implement a debounce window of at least 100ms to consolidate multiple filesystem events into a single compilation trigger.
* **REQ-FW-04**: The system MUST use thread-safe locking or atomic flags to prevent concurrent reload compilations when multiple file events are queued.

### File Locking and Retry Mechanism
* **REQ-FW-05**: If the target file is locked or inaccessible during a read attempt, the system MUST retry reading the file.
* **REQ-FW-06**: The retry mechanism MUST execute at least 3 attempts before reporting a failure, and it SHOULD use exponential backoff or short delays (e.g., 50ms, 100ms, 200ms).

## Scenarios

### Scenario 1: File Change Event Triggers Debounced Reload
* **Given** the file watcher is active and monitoring `LiveTrack.cs` at the root
* **When** multiple write events for `LiveTrack.cs` occur within a 50ms window
* **Then** the file watcher MUST consolidate the events
* **And** the file watcher MUST trigger exactly one reload/compilation callback after the 100ms debounce period expires

### Scenario 2: Retrying Locked File Reads
* **Given** a filesystem event triggers for `LiveTrack.cs`
* **When** the file is temporarily locked by an IDE or editor on the first read attempt
* **Then** the file watcher MUST retry reading the file up to the configured limit
* **And** the file watcher MUST successfully load the contents once the lock is released

### Scenario 3: Limit Exceeded on Locked File Reads
* **Given** a filesystem event triggers for `LiveTrack.cs`
* **When** the file remains locked for all retry attempts
* **Then** the file watcher MUST report a file read failure to the CLI visualizer
* **And** the system MUST NOT stop playback or crash the application
