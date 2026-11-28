Run from the repository root with PowerShell:

```powershell
./Tools/GripGenerationTests/Run.ps1
```

The script extracts the current production generators into `obj/ProductionGenerators.cs` before compiling the test harness. It uses the production keyboard configuration, grip preferences, distance rules, and Easy introduction directly. Only the app/database owner and platform preference storage are replaced.

Checks cover the disabled-by-default settings, distances from 1 through the keyboard's full range, both hands, bottom anchoring, continued practice, opting out of queued shrinking questions, and the Easy/Hard distinction.
