$ErrorActionPreference = 'Stop'
$sourceRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$gameplay = [IO.File]::ReadAllText((Join-Path $sourceRoot 'Models/PartPartWholeGameplay/BitArrayGamePlay.cs'))
$gameConfig = [IO.File]::ReadAllText((Join-Path $sourceRoot 'Models/Config/GameConfig.cs'))

function Get-Section([string] $source, [string] $start, [string] $end) {
    $from = $source.IndexOf($start, [StringComparison]::Ordinal)
    if ($from -lt 0) { throw "Missing source marker: $start" }
    $to = $source.IndexOf($end, $from, [StringComparison]::Ordinal)
    if ($to -lt 0) { throw "Missing source marker: $end" }
    return $source.Substring($from, $to - $from)
}

# Compile the actual production methods, without initializing the MAUI app or database.
# Fail on moved markers instead of silently testing an old copy of a generator.
$sections = @(
    (Get-Section $gameplay 'private bool[]? _sequenceMemorizeFirstPinch;' 'public bool IsPrimaryColorAssignedToLeft'),
    (Get-Section $gameplay 'private int MaximumGripInterval' 'private (int from, int length) ChooseFromAndLength'),
    (Get-Section $gameplay 'private bool TryTransformOneHandForCopyMemorize(' 'private void ResolveSequenceMemorizeQuestion('),
    (Get-Section $gameplay 'private int? _preferredCombinationLeftSize;' 'public bool ShouldAnimateTwoHandCombinationTransition()'),
    (Get-Section $gameplay 'private string GetBothUpperActionText()' 'public string GetTwoHandTransformationActionText()'),
    (Get-Section $gameplay 'private static bool HasDisallowedTwoHandCombinationGap(' 'public bool IsSequenceMemorizeFirstResponse()'),
    (Get-Section $gameplay 'private void TransformPrecisionCopyQuestion(' 'private void RefreshPrecisionPinchesByChance('),
    (Get-Section $gameplay 'private int[] GetPrecisionSideActiveIndices(' 'private void GenerateGroupByColorExercise(')
)
$missingTargets = Get-Section $gameConfig 'public enum MissingValueTargetFlags' 'public enum MissingValueConstraintFlags'
# The final attribute belongs to the next enum, which is outside the extracted section.
$missingTargets = $missingTargets.Substring(0, $missingTargets.LastIndexOf('[Flags]'))
$generated = "using GestureSample.Maui; using GestureSample.Maui.Models;`nnamespace GestureSample.Maui { $missingTargets }`ninternal partial class Generator {`n" + ($sections -join "`n") + "`n}"
$outputDirectory = Join-Path $PSScriptRoot 'obj'
[IO.Directory]::CreateDirectory($outputDirectory) | Out-Null
[IO.File]::WriteAllText((Join-Path $outputDirectory 'ProductionGenerators.cs'), $generated)
dotnet run --project (Join-Path $PSScriptRoot 'GripGenerationTests.csproj') --verbosity quiet
if ($LASTEXITCODE -ne 0) { throw 'Grip generation checks failed.' }
