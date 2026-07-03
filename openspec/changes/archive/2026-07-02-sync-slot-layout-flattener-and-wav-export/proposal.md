# Change Proposal: Sync Slot Layout Flattener and WAV Export

## Intent
Reposition UI buttons, enable slot-targeted macro generation, implement recursive slot flattening on TXT exports, support dynamic sequence loop lengths, and fix silent WAV exports.

## Scope
* **In Scope**:
  * Move **Export** and **Clear** buttons to the sequencer card header.
  * Add target selection in `TextMacro.vue` (Master or Slot 0-7).
  * Recursively flatten `slot(X)` calls in `WebGuiServer.cs` TXT exports.
  * Calculate active loop boundaries dynamically in `AudioPlayer.cs`.
  * Add `Action` callback overload to `WavExporter.cs` to resolve silent exports.
* **Out of Scope**:
  * Real-time MIDI recordings.

## Capabilities
* **Modified Capabilities**:
  * `web-gui`: Frontend layout updates, targeted macro controls, flattened exports, dynamic looping, and reliable WAV generation.

## Approach
1. **Frontend Refactoring**:
   * Relocate the Export and Clear buttons in the sequencer components.
   * Add a target dropdown/selection to `TextMacro.vue` enabling the user to direct the macro string to Master or specific Slots (0-7).
2. **Backend Export & Layout Flattening**:
   * Update the TXT export handler in `WebGuiServer.cs` to parse and recursively expand `slot(X)` directives.
3. **Playback & Wav Export Fix**:
   * Adjust active loop boundaries computation in `AudioPlayer.cs`.
   * Add the required callback/overload signature to `WavExporter.cs` to guarantee audio buffer flushing, resolving the silence issue.

## Affected Areas
* `src/FuriMusicConsole.CLI/Web/client/src/components/*`
* `src/FuriMusicConsole.CLI/Web/client/src/store.ts`
* `src/FuriMusicConsole.CLI/Web/WebGuiServer.cs`
* `src/FuriMusicConsole.CLI/Audio/AudioPlayer.cs`
* `src/FuriMusicConsole.Core/IO/WavExporter.cs`

## Risks
* **Recursion Loop**: Deep/circular slot nesting could cause stack overflows during flattening.
  * *Mitigation*: Cap recursive depth parsing in C# layout flattener.
* **UI Real Estate**: Card header might get crowded on smaller viewports.
  * *Mitigation*: Use compact button styles or icons.

## Rollback Plan
Revert changes using Git:
```powershell
git checkout HEAD -- src/ FuriMusicConsole.CLI/ WebGuiServer.cs AudioPlayer.cs WavExporter.cs
```

## Dependencies
None.

## Success Criteria
* Export/Clear buttons function from the card header.
* Macros target Master or Slots 0-7 correctly.
* TXT exports do not contain unexpanded `slot(X)` calls.
* Loop bounds adapt dynamically.
* WAV files contain the synthesized audio (verified non-silent).
