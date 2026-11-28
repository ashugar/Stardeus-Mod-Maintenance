param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$Compiler,
    [string]$ReferenceDirectory
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../build/LocalPaths.ps1')

# These are isolated development processes. Never write test binaries into a
# checkout, a live Mods tree, the game, or its read-only dependency directory.
if (-not [IO.Path]::IsPathRooted($OutputDirectory) -or $OutputDirectory -notmatch '^(?:[A-Za-z]:[\\/]|\\\\[^\\]+\\[^\\]+[\\/]?)') { throw 'OutputDirectory must be an explicit absolute private path.' }
$testOutput = [IO.Path]::GetFullPath($OutputDirectory).TrimEnd('\', '/')
if ($testOutput -eq [IO.Path]::GetPathRoot($testOutput).TrimEnd('\', '/')) { throw 'A drive root is not a test output directory.' }
$checkoutRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')).TrimEnd('\', '/')
$profileRoot = [Environment]::GetFolderPath('UserProfile')
$userRoot = if ($env:STARDEUS_USER_ROOT) { $env:STARDEUS_USER_ROOT } else { Join-Path $profileRoot 'AppData/LocalLow/Kodo Linija/Stardeus' }
if (-not $ReferenceDirectory) { $ReferenceDirectory = Resolve-StardeusManagedPath }
$ReferenceDirectory = [IO.Path]::GetFullPath($ReferenceDirectory)
$forbiddenRoots = @($checkoutRoot, $userRoot, $ReferenceDirectory)
if ($env:STARDEUS_GAME_ROOT) { $forbiddenRoots += $env:STARDEUS_GAME_ROOT }
# An explicitly supplied Managed directory is also sufficient to identify its
# installation, without selecting another Steam library or installation.
if ((Split-Path -Leaf $ReferenceDirectory.TrimEnd('\', '/')) -eq 'Managed') {
    $forbiddenRoots += Split-Path -Parent (Split-Path -Parent $ReferenceDirectory.TrimEnd('\', '/'))
}
foreach ($forbiddenRoot in $forbiddenRoots) {
    $fullRoot = [IO.Path]::GetFullPath($forbiddenRoot).TrimEnd('\', '/')
    if ($testOutput.Equals($fullRoot, [StringComparison]::OrdinalIgnoreCase) -or
        $testOutput.StartsWith($fullRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'OutputDirectory must be outside repository, live player data and game/dependency trees.'
    }
}
if ($testOutput -match '(?i)[\\/]steamapps[\\/](common|workshop)([\\/]|$)') { throw 'Steam installation and Workshop trees are read-only test inputs.' }
$ancestor = $testOutput
while ($ancestor) {
    if (Test-Path -LiteralPath $ancestor) {
        if ((Get-Item -LiteralPath $ancestor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Test output paths must not traverse a link or junction.' }
        if (Test-Path -LiteralPath (Join-Path $ancestor '.git')) { throw 'Test output must be outside every Git checkout.' }
    }
    $ancestor = [IO.Path]::GetDirectoryName($ancestor)
}
if (Test-Path -LiteralPath $testOutput) { throw 'Use a fresh output directory; the runner does not overwrite or delete prior evidence.' }

$referenceNames = @('mscorlib.dll', 'System.dll', 'System.Core.dll', '0Harmony.dll')
foreach ($referenceName in $referenceNames) {
    if (-not (Test-Path -LiteralPath (Join-Path $ReferenceDirectory $referenceName) -PathType Leaf)) { throw "ReferenceDirectory is missing $referenceName." }
}
if (-not $Compiler) { $Compiler = Get-StardeusSdkCompiler }
$modRoot = Split-Path -Parent $PSScriptRoot
$hookSources = @(Get-ChildItem -LiteralPath (Join-Path $modRoot 'Code/Hooks') -File -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
if ($hookSources.Count -eq 0) { throw 'Production hook-helper source is missing.' }
$testSource = Join-Path $modRoot 'Tests/ProcessHookTests.cs'
$references = @($referenceNames | ForEach-Object { '/reference:' + (Join-Path $ReferenceDirectory $_) })
New-Item -ItemType Directory -Path $testOutput | Out-Null
# Only Harmony is copied. Framework assemblies are compile-time references;
# no game, Unity, consumer, settings, or save files are copied or executed.
Copy-Item -LiteralPath (Join-Path $ReferenceDirectory '0Harmony.dll') -Destination (Join-Path $testOutput '0Harmony.dll')
$harmonyHash = (Get-FileHash -LiteralPath (Join-Path $testOutput '0Harmony.dll') -Algorithm SHA256).Hash
Write-Output "Isolated Harmony dependency SHA256: $harmonyHash"

$fakeAssembly = Join-Path $testOutput 'ProcessHookTests.exe'
& dotnet $Compiler /nologo /noconfig /nostdlib+ /langversion:latest /target:exe /platform:x64 /optimize+ "/out:$fakeAssembly" @references @hookSources $testSource
if ($LASTEXITCODE -ne 0) { throw 'Hook-registry fault-injection test compilation failed.' }
& $fakeAssembly
if ($LASTEXITCODE -ne 0) { throw 'Hook-registry fault-injection tests failed.' }

$harmonyAssembly = Join-Path $testOutput 'ProcessHookHarmonyTests.exe'
& dotnet $Compiler /nologo /noconfig /nostdlib+ /langversion:latest /target:exe /platform:x64 /optimize+ /define:HARMONY_FIXTURE "/out:$harmonyAssembly" @references @hookSources $testSource
if ($LASTEXITCODE -ne 0) { throw 'Actual-Harmony toy fixture compilation failed.' }
& $harmonyAssembly
if ($LASTEXITCODE -ne 0) { throw 'Actual-Harmony toy fixture failed; this result must not be replaced by fake-backend success.' }
Write-Output 'LIMITATION: actual production helper source and isolated toy methods only; no Unity/game startup, consumers, world lifecycle, save safety, or memory/FPS benefit validated. No forced collection or private Harmony history mutation.'
Write-Output "Private test output: $testOutput"
