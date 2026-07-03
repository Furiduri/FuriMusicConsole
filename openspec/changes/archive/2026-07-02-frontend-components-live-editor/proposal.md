# Proposal: Frontend Components & Live Editor

## Intent
Refactor the monolithic `App.vue` into a clean modular component architecture and introduce a web-based Live DSL editor to edit `live.txt` in real time.

## Scope
### In Scope
- Setup shared store at `src/FuriMusicConsole.CLI/Web/client/src/store.ts` using Vue 3 reactive API.
- Extract 6 modular components from the existing monolithic `App.vue` interface.
- Add `GET /api/live` and `POST /api/live` endpoints in `WebGuiServer.cs`.
- Validate DSL syntax on `POST /api/live` using the Core DSL parser and return the error list to the editor UI.
- Implement file locking during reads and writes of `live.txt` to prevent concurrent write corruption.

### Out of Scope
- Live audio recording.
- Client-side syntax highlighting parser in JavaScript.

## Capabilities
### Modified Capabilities
- `web-gui`: Support real-time web-based editing of `live.txt` with validation feedback, backed by a modular frontend component architecture.

## Approach
- **Frontend Modularization**: Break `App.vue` into 6 single-file components under `src/FuriMusicConsole.CLI/Web/client/src/components/` and synchronize their state using a central store at `src/store.ts`.
- **API and Validation**: Expose `GET /api/live` to load current code and `POST /api/live` to submit updates. The server will validate the DSL using the core engine parser. If validation fails, it returns a `400 Bad Request` with structured error details; if validation passes, it writes the file.
- **Concurrency & Self-Write Loop Prevention**: Use file locking for all file access. Ensure `FileSystemWatcher` ignores the write by utilizing the existing hash checking mechanism (`LastWriteHash`).

## Affected Areas
- `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`
- `src/FuriMusicConsole.CLI/Web/client/src/App.vue`
- `src/FuriMusicConsole.CLI/Web/client/src/components/*`
- `src/FuriMusicConsole.CLI/Web/client/src/store.ts`

## Risks
- Concurrency issues: Concurrent edits via external editors and the Web GUI. *Mitigation: Implement strict file locking on reads/writes.*

## Rollback Plan
- Revert all changed frontend and backend code using `git checkout` / `git restore`.

## Dependencies
- Core DSL parser assembly for validation.

## Success Criteria
- The project builds without warning or error.
- Monolithic `App.vue` is refactored into 6 separate Vue components.
- The web editor successfully reads from and writes to `live.txt`.
- Invalid DSL changes return errors to the UI and do not update the file.
