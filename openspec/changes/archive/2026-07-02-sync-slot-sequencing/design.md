# Technical Design - Sync Slot Sequencing

This document describes the architectural changes required to introduce synchronized step progression gating based on the active state of triggered sample or nested sequencer players.

## 1. Technical Approach

We will define a common interface `IActivePlayer` for elements representing active voice generation. Players (`SamplePlayer` and `NestedSequencerPlayer`) will implement this interface. When a player is triggered from a sequencer step slot, the trigger method will return the player instance. `AudioPlayer` will intercept this instance and halt step progression until the triggered player transitions to inactive (`IsActive == false`).

## 2. Interface Definition

A new interface `IActivePlayer` will be introduced in `src/FuriMusicConsole.Core/DSP/IActivePlayer.cs`:

```csharp
namespace FuriMusicConsole.Core.DSP;

public interface IActivePlayer
{
    bool IsActive { get; }
}
```

Both `SamplePlayer` and `NestedSequencerPlayer` already have a public `bool IsActive => _isActive;` property. They will be declared to implement `IActivePlayer`.

## 3. Mixer Interface Updates

Modify `Mixer.cs` trigger methods to return the specific player or `null` if no player was available (polyphony limit reached):

```csharp
public SamplePlayer? TriggerSample(float[] wavBuffer, float speed, bool reverse, bool highPass)
{
    for (int i = 0; i < SamplePlayers.Length; i++)
    {
        if (!SamplePlayers[i].IsActive)
        {
            SamplePlayers[i].Trigger(wavBuffer, speed, reverse, highPass);
            return SamplePlayers[i];
        }
    }
    return null;
}

public NestedSequencerPlayer? TriggerNested(DslParseResult dslData, double parentBpm, float speed, bool reverse, bool highPass, TriggerNestedDelegate triggerNested, int nestingLevel, string identifier)
{
    for (int i = 0; i < NestedPlayers.Length; i++)
    {
        if (!NestedPlayers[i].IsActive)
        {
            NestedPlayers[i].Trigger(dslData, parentBpm, speed, reverse, highPass, triggerNested, nestingLevel, identifier);
            return NestedPlayers[i];
        }
    }
    return null;
}
```

## 4. AudioPlayer Updates

### 4.1 State Management
We introduce a private field to track the currently active gated player:
```csharp
private IActivePlayer? _activeTriggeredPlayer;
```

In `AudioPlayer.Reset()`, reset this field:
```csharp
_activeTriggeredPlayer = null;
```

### 4.2 Return Type Changes
Update the signature and logic of trigger helper methods to return the triggered interface:

```csharp
public IActivePlayer? TriggerNested(string directive, double parentBpm, int currentNestingLevel)
{
    // ... logic parses and calls TriggerSlot ...
    // returns TriggerSlot(...) output or null
}

private IActivePlayer? TriggerSlot(SoundSlot slot, double parentBpm, float speed, bool reverse, bool highPass, int currentNestingLevel, string identifier)
{
    // ... triggers sample/nested via mixer and returns the resulting player or null
}
```

### 4.3 Progression Gating in Read Loop
In the `Read` loop:
```csharp
bool shouldCheckStep = true;
if (_activeTriggeredPlayer != null)
{
    if (_activeTriggeredPlayer.IsActive)
    {
        shouldCheckStep = false;
    }
    else
    {
        _activeTriggeredPlayer = null;
    }
}

if (shouldCheckStep && _stepSampleCounter >= stepDuration)
{
    // ...
    if (!string.IsNullOrEmpty(note))
    {
        if (note.StartsWith("slot(", StringComparison.OrdinalIgnoreCase) || note.StartsWith("file(", StringComparison.OrdinalIgnoreCase))
        {
            _activeTriggeredPlayer = TriggerNested(note, _sequencer.BPM, 1);
            _noteIsTriggered = false;
        }
        // ...
    }
}
```

## 5. Testing Strategy

1. **Unit Tests**:
   - Verify `SamplePlayer` and `NestedSequencerPlayer` implement `IActivePlayer`.
   - Verify `Mixer.TriggerSample` and `Mixer.TriggerNested` return the player.
   - Verify `AudioPlayer` step progression holds when a long-running sample or nested sequencer is triggered, and resumes after it becomes inactive.
