Run from the repository root:

```powershell
dotnet run --project Tools/GripSoundTests/GripSoundTests.csproj
dotnet run --project Tools/GripRecallTests/GripRecallTests.csproj
./Tools/GripGenerationTests/Run.ps1
```

Build checks used for this change:

```powershell
dotnet build GestureSample.Maui.csproj -f net8.0-windows10.0.19041.0 --no-restore
dotnet build GestureSample.Maui.csproj -f net8.0-android --no-restore -r android-arm64 -p:RuntimeIdentifiers=android-arm64
```

The sound harness compiles the production pentatonic mapping and contact player
against the actual Plugin.Maui.Audio interfaces. It checks octave separation,
five-row repetition, simultaneous voices, glide/release ownership, caching,
delayed loads after release/reset/navigation, unavailable audio, and bundled WAVs
(pitch within 20 cents, fundamental octave, duration, headroom and silent fades).
The other harnesses cover the existing Grip input, recognition and generation.

On a touch device, open a Grip activity, hold fingers on both columns, slide
them, and lift independently. Matching rows should sound two octaves apart;
notes repeat every five rows. Demonstration-phase touches should be silent,
and resetting or navigating away should stop all notes. Device audio and real
multi-touch are separate from the headless checks.
