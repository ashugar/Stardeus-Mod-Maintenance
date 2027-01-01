$ErrorActionPreference = 'Stop'
$manifest = Get-Content "$PSScriptRoot/ModInfo.json" -Raw | ConvertFrom-Json
if ($manifest.DLLFiles -or (Test-Path "$PSScriptRoot/Libraries/*.dll")) {
    throw 'Unexpected file override or stale root DLL'
}
foreach ($target in '0.15','1.0') {
    $order = if ($target -eq '1.0') { 'CommonPre','1.0','0.15' } else { 'CommonPre','0.15' }
    $selected = $order | Where-Object { Test-Path "$PSScriptRoot/$_/Libraries" -PathType Container } | Select-Object -First 1
    if ($selected -ne $target) { throw "Unexpected library selection for $target" }
    $files = @(Get-ChildItem "$PSScriptRoot/$selected/Libraries" -File)
    if ($files.Count -ne 1 -or $files[0].Name -cne 'RememberFacilityUpgrades.dll') { throw "Invalid $target payload" }
    $assembly = [Reflection.AssemblyName]::GetAssemblyName($files[0].FullName)
    if ($assembly.Name -ne $manifest.Id -or $assembly.Version.ToString(3) -ne $manifest.ModVersion) { throw "Invalid $target identity" }
    "$target $assembly $((Get-FileHash $files[0]).Hash)"
}
