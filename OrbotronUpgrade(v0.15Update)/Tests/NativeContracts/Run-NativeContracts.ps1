#requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$CandidateDll,
    [Parameter(Mandatory)][string]$ManagedRoot,
    [Parameter(Mandatory)][string]$CecilAssemblyPath,
    [switch]$AgeContracts,
    [Parameter(Mandatory)][string]$OutputRoot
)
$ErrorActionPreference='Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
function Absolute([string]$path) {
    if(-not [IO.Path]::IsPathFullyQualified($path)){throw 'absolute-path-required'}
    return [IO.Path]::GetFullPath($path).TrimEnd([char[]]@('/','\'))
}
function Within([string]$path,[string]$root) {
    return $path.Equals($root,[StringComparison]::OrdinalIgnoreCase) -or $path.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)
}
function NoLinks([string]$path) {
    $cursor=$path
    while($cursor){
        if((Test-Path -LiteralPath $cursor) -and ((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'reparse-path-refused'}
        $cursor=[IO.Path]::GetDirectoryName($cursor)
    }
}
function Sha([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}
$candidate=Absolute $CandidateDll
$managed=Absolute $ManagedRoot
$cecil=Absolute $CecilAssemblyPath
$output=Absolute $OutputRoot
$modRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$repoRoot=[IO.Path]::GetFullPath((Join-Path $modRoot '..'))
$gameRoot=[IO.Path]::GetFullPath((Join-Path $managed '../..'))
$testProfileRoot=[Environment]::GetFolderPath('UserProfile')
$playerRoot=if($env:STARDEUS_USER_ROOT){Absolute $env:STARDEUS_USER_ROOT}else{Join-Path $testProfileRoot 'AppData\LocalLow\Kodo Linija\Stardeus'}
foreach($path in @($candidate,$managed,$cecil,$output)){NoLinks $path}
foreach($protectedRoot in @($repoRoot,$gameRoot,$playerRoot,[IO.Path]::GetDirectoryName($candidate),[IO.Path]::GetDirectoryName($cecil))){
    if((Within $output $protectedRoot) -or (Within $protectedRoot $output)){throw 'output-must-be-separate-private-storage'}
}
if($output -eq [IO.Path]::GetPathRoot($output).TrimEnd('\') -or (Test-Path -LiteralPath $output)){throw 'new-output-directory-required'}
foreach($file in @($candidate,$cecil,(Join-Path $managed 'Game.dll'),(Join-Path $managed 'KLUnityUtils.dll'))){
    if(-not (Test-Path -LiteralPath $file -PathType Leaf)){throw 'required-input-missing'}
}
$null=New-Item -ItemType Directory -Path $output
$footprints=@(foreach($file in @($candidate,$cecil,(Join-Path $managed 'Game.dll'),(Join-Path $managed 'KLUnityUtils.dll'))){[pscustomobject]@{Path=$file;SHA256=(Sha $file)}})
$sourceFootprints=@(Get-ChildItem -LiteralPath $PSScriptRoot -File | ForEach-Object {[pscustomobject]@{Path=$_.FullName;SHA256=(Sha $_.FullName)}})
$probeBuild=Join-Path $output 'probe-build'
$mutatorBuild=Join-Path $output 'mutator-build'
& dotnet build (Join-Path $PSScriptRoot 'Probe.csproj') --disable-build-servers --artifacts-path (Join-Path $output 'probe-artifacts') -c Release -o $probeBuild --nologo --verbosity quiet "-p:TargetMod=$candidate" "-p:ManagedRoot=$managed" -noAutoResponse -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -p:ImportDirectoryPackagesProps=false
if($LASTEXITCODE -ne 0){throw 'probe-build-failed'}
& dotnet build (Join-Path $PSScriptRoot 'Mutator.csproj') --disable-build-servers --artifacts-path (Join-Path $output 'mutator-artifacts') -c Release -o $mutatorBuild --nologo --verbosity quiet "-p:CecilAssemblyPath=$cecil" -noAutoResponse -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -p:ImportDirectoryPackagesProps=false
if($LASTEXITCODE -ne 0){throw 'mutator-build-failed'}
$cases=@('current','mvid','harmless-rebuild','priority','level','owner','hit-reference','hit-write','missing-add','ambiguous-add','static-add','generic-add','slot-internal','ability-any','affinity-precedence','coordinated-affinity-enum','skill-refresh','skill-wrong-stat','attack-refresh','action-availability','action-index','extra-effect','tryjob-indirect-owner','add-indirect-owner','owner-after-level','foreign-symbol','signal-delivery','signal-stale-count','callback-after-refresh','contains-early-false','diagnostic-wrong-overload','diagnostic-foreign','diagnostic-callee-effect')
if($AgeContracts){$cases+=@('age-admission','age-access','age-flag','work-age','baby-owner','combat-work')}
$rows=@(foreach($case in $cases){
    $folder=Join-Path $output ('cases/'+$case)
    $null=New-Item -ItemType Directory -Path $folder
    Get-ChildItem -LiteralPath $probeBuild -File | Copy-Item -Destination $folder
    if($case -ne 'current'){
        $filename=if($case.StartsWith('signal-') -or $case -eq 'diagnostic-callee-effect'){'KLUnityUtils.dll'}else{'Game.dll'}
        # The mutator refuses an existing output; remove only the just-copied scratch file.
        $fixturePath=Join-Path $folder $filename
        if(Test-Path -LiteralPath $fixturePath){Remove-Item -LiteralPath $fixturePath}
        $fixtureText=& dotnet (Join-Path $mutatorBuild 'Mutator.dll') (Join-Path $managed $filename) $fixturePath $case 2>&1
        $fixtureExit=$LASTEXITCODE
        $fixtureText|Set-Content -LiteralPath (Join-Path $folder 'fixture-console.txt')
        if($fixtureExit -ne 0){throw ('fixture-generation-failed '+$case)}
    }
    $expected=$case -in @('current','mvid','harmless-rebuild')
    $text=& dotnet (Join-Path $folder 'OrbotronRecovery.Validation.dll') $folder ($expected.ToString().ToLowerInvariant()) $managed 2>&1
    $probeExit=$LASTEXITCODE
    $text|Set-Content -LiteralPath (Join-Path $folder 'console.txt')
    $reportPath=Join-Path $folder 'independent-contract-probe.json'
    $report=if(Test-Path -LiteralPath $reportPath){Get-Content -LiteralPath $reportPath -Raw|ConvertFrom-Json}else{$null}
    [pscustomobject]@{Case=$case;ExpectedSupported=$expected;ExitCode=$probeExit;Passed=($probeExit -eq 0 -and $null -ne $report -and $report.passed);Reason=if($report){$report.reason}else{($text -join ' ')};ReportPath=$reportPath}
})
foreach($file in @($footprints)+@($sourceFootprints)){if((Sha $file.Path) -cne $file.SHA256){throw 'input-or-test-source-changed'}}
$result=[ordered]@{
    Kind='OrbotronNativeContractRegression';CreatedUtc=[DateTime]::UtcNow.ToString('O')
    CandidateSHA256=(Sha $candidate);Inputs=$footprints;TestSources=$sourceFootprints
    Cases=$rows;Passed=(@($rows|Where-Object {-not $_.Passed}).Count -eq 0)
    Limits='Isolated native/candidate metadata and synthetic-state tests. No game launch, Harmony detours, Unity UI, arbitrary real listeners, save files, deployment or publication.'
}
$result|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $output 'results.json')
[pscustomobject]@{Cases=$rows.Count;PassedCases=@($rows|Where-Object Passed).Count;Passed=$result.Passed;ReportPath=(Join-Path $output 'results.json')}|ConvertTo-Json
if(-not $result.Passed){exit 1}
