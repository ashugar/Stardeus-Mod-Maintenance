param([string]$ModRoot = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$manifest = Get-Content -LiteralPath (Join-Path $ModRoot 'ModInfo.json') -Raw | ConvertFrom-Json
if ($manifest.Id -ne 'PartRestorationUnit' -or @($manifest.DLLFiles).Count -ne 1 -or $manifest.DLLFiles[0] -ne 'PartRestorationUnit.dll') { throw 'Unexpected manifest identity or DLLFiles contract.' }
$files = @(Get-ChildItem -LiteralPath $ModRoot -File -Recurse | ForEach-Object { [IO.Path]::GetRelativePath($ModRoot, $_.FullName).Replace('\','/') })
function Resolve-Library([string]$Target, [string[]]$Available) {
    $order = if ($Target -eq '1.0') { @('CommonPre','1.0','0.15','0.14','0.13','0.12','0.11','CommonPost','') } else { @('CommonPre','0.15','0.14','0.13','0.12','0.11','CommonPost','') }
    foreach ($prefix in $order) {
        $relative = if ($prefix) { "$prefix/Libraries/PartRestorationUnit.dll" } else { 'Libraries/PartRestorationUnit.dll' }
        if ($Available -ccontains $relative) { return $relative }
    }
    return $null
}
if ($files -contains 'Libraries/PartRestorationUnit.dll') { throw 'Stale root runtime DLL remains.' }
foreach ($target in '0.15','1.0') {
    $expected = "$target/Libraries/PartRestorationUnit.dll"
    if ((Resolve-Library $target $files) -cne $expected) { throw "$target selects a fallback or shadow DLL." }
    $version = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $ModRoot $expected)).Version.ToString(3)
    if ($version -ne $manifest.ModVersion) { throw "$target binary/manifest version mismatch." }
    foreach ($directory in 'Definitions','Graphics','Translations') {
        if (!(Test-Path -LiteralPath (Join-Path $ModRoot $directory) -PathType Container)) { throw "Missing shared $directory." }
        foreach ($prefix in 'CommonPre','0.15','1.0','CommonPost') {
            if (Test-Path -LiteralPath (Join-Path $ModRoot "$prefix/$directory")) { throw "Unexpected shared-data override: $prefix/$directory" }
        }
    }
}
# Regression: explicit DLLFiles resolve per file, even when a version directory exists.
$missingV1 = @($files | Where-Object { $_ -cne '1.0/Libraries/PartRestorationUnit.dll' })
if ((Resolve-Library '1.0' $missingV1) -cne '0.15/Libraries/PartRestorationUnit.dll') { throw 'Fallback regression fixture did not exercise the documented hazard.' }
Write-Output 'PASS: both exact versioned binaries selected; versions agree; shared data has no shadow; missing-v1 fallback detected.'
