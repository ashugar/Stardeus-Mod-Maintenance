param(
    [Parameter(Mandatory)][ValidateSet('0.15','1.0')][string]$Target,
    [Parameter(Mandatory)][string]$Managed,
    [Parameter(Mandatory)][string]$FrameworkRoot,
    [Parameter(Mandatory)][string]$Cecil,
    [string]$Root = (Split-Path $PSScriptRoot)
)
# Run once per target in a fresh pwsh process. No world or Unity initialization.
$ErrorActionPreference = 'Stop'
# Keep the native order initializer and lookup intact in an in-memory copy.
# Skip unrelated subsequent Unity-only initialization in this isolated test.
Add-Type -Path $Cecil
$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($Managed)
$params = [Mono.Cecil.ReaderParameters]::new()
$params.AssemblyResolver = $resolver
$core = [Mono.Cecil.AssemblyDefinition]::ReadAssembly("$Managed/Game.dll", $params)
$ctor = $core.MainModule.GetType('Game.Constants.Consts').Methods.Where({$_.Name -eq '.cctor'})[0]
$body = $ctor.Body.Instructions
$stores = @($body | Where-Object { $_.OpCode.Name -eq 'stsfld' -and $_.Operand.Name -eq 'ModDirLoadOrder' })
if ($stores.Count -ne 1) { throw 'Ambiguous folder order' }
while ($body[$body.Count-1] -ne $stores[0]) { $body.RemoveAt($body.Count-1) }
$ctor.Body.GetILProcessor().Emit([Mono.Cecil.Cil.OpCodes]::Ret)
$stream = [IO.MemoryStream]::new()
$core.Write($stream)
$stream.Position = 0
[void][Runtime.Loader.AssemblyLoadContext]::Default.LoadFromStream($stream)
foreach ($name in 'KLUnityUtils','Game.Utils','Game.CodeGen','Game.Constants','UnityEngine.CoreModule','UnityEngine.MathematicsModule','Unity.Mathematics','UnityEngine.UI','Unity.TextMeshPro','Unity.InputSystem','Newtonsoft.Json') {
    if (!(Test-Path "$Managed/$name.dll")) { continue }
    [void][Reflection.Assembly]::LoadFrom((Join-Path $Managed "$name.dll"))
}
$id = 'ReconnectTeleporterConnections'
$manifest = Get-Content "$Root/ModInfo.json" -Raw | ConvertFrom-Json
if ($manifest.Id -ne $id -or $manifest.DLLFiles -or
    'AutoUtilitiesModFramework' -notin $manifest.Dependencies -or
    (Get-Content "$Root/SteamWorkshopItemId" -Raw).Trim() -ne '3785027459') {
    throw 'Unexpected manifest, dependency, DLL selection or Workshop identity'
}
$info = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Game.Data.ModInfo])
$info.FullPath = (Resolve-Path $Root).Path
$library = $info.ModFilePath('Libraries', $true, $true)
$actual = $info.ModFilePath('Libraries', "$id.dll", $false, $true)
$expected = (Resolve-Path "$Root/$Target/Libraries/$id.dll").Path
if ($actual -ne $expected -or $library -ne (Split-Path $expected) -or
    @(Get-ChildItem $library -File -Recurse).Count -ne 1 -or
    (Test-Path "$Root/Libraries/$id.dll")) { throw 'Wrong payload or fallback' }
$dll = Get-Item $actual
$version = "$($manifest.ModVersion).0"
if ([Reflection.AssemblyName]::GetAssemblyName($actual).Version.ToString() -ne $version -or
    $dll.VersionInfo.FileVersion -ne $version -or $dll.VersionInfo.ProductVersion -ne $manifest.ModVersion) {
    throw 'Version mismatch'
}
$info.FullPath = (Resolve-Path $FrameworkRoot).Path
$framework = Join-Path ($info.ModFilePath('Libraries', $true, $true)) 'AutoUtilitiesModFramework.dll'
Get-FileHash $actual, $framework | Select-Object Hash, Path
