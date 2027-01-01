param([Parameter(Mandatory)][string]$PackageRoot)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $PackageRoot).Path
$manifest = Get-Content -Raw -LiteralPath (Join-Path $root 'ModInfo.json') | ConvertFrom-Json
if ($manifest.Id -ne 'ColonistAndBotsAutoUpgrade' -or $manifest.DLLFiles) {
    throw 'Expected the CARAU root manifest and directory-based DLL loading.'
}

function Resolve-ContentFolder([string[]]$Order, [string]$Content) {
    foreach ($prefix in $Order) {
        $relative = if ($prefix) { "$prefix/$Content" } else { $Content }
        if (Test-Path -LiteralPath (Join-Path $root $relative) -PathType Container) {
            return $relative
        }
    }
    throw "Missing $Content."
}

if (Get-ChildItem -LiteralPath (Join-Path $root 'Libraries') -File -Filter '*.dll' -ErrorAction SilentlyContinue) {
    throw 'Remove the stale root DLL from the package.'
}

foreach ($target in @('0.15', '1.0')) {
    $order = @('CommonPre')
    if ($target -eq '1.0') { $order += '1.0' }
    $order += @('0.15', '0.14', '0.13', '0.12', '0.11', 'CommonPost', '')
    $libraries = Resolve-ContentFolder $order 'Libraries'
    if ($libraries -ne "$target/Libraries") {
        throw "Stardeus $target selected unexpected libraries: $libraries."
    }
    $files = @(Get-ChildItem -LiteralPath (Join-Path $root $libraries) -File -Recurse)
    if ($files.Count -ne 1 -or $files[0].Name -cne 'ColonistAndBotsAutoUpgrade.dll' -or
        $files[0].Directory.FullName -ne (Join-Path $root $libraries)) {
        throw "Stardeus $target must select only the CARAU library."
    }
    if ((Resolve-ContentFolder $order 'Graphics') -ne 'Graphics') {
        throw "Stardeus $target must select shared root graphics."
    }
    $assembly = [Reflection.AssemblyName]::GetAssemblyName($files[0].FullName)
    if ($assembly.Name -cne 'ColonistAndBotsAutoUpgrade' -or
        $assembly.Version.ToString(3) -ne $manifest.ModVersion) {
        throw "Stardeus $target assembly identity does not match the manifest."
    }
    Write-Output "PASS Stardeus $target selects $libraries and shared Graphics."
}
