# Run with PowerShell 7 and ilspycmd against a checkout or extracted package.
param([string]$Root = (Split-Path $PSScriptRoot))
$ErrorActionPreference = 'Stop'
$info = Get-Content -Raw -LiteralPath "$Root/ModInfo.json" | ConvertFrom-Json
if ($info.Id -cne 'QuestRequestPreview' -or $info.DLLFiles -or
    (Get-Content -Raw "$Root/SteamWorkshopItemId").Trim() -ne '3783715878' -or
    (Test-Path "$Root/Libraries/QuestRequestPreview.dll")) { throw 'Unexpected identity or DLL selection' }
foreach ($target in '0.15','1.0') {
    $order = @('CommonPre')
    if ($target -eq '1.0') { $order += '1.0' }
    $order += '0.15','0.14','0.13','0.12','0.11','CommonPost','.'
    $selected = $order | Where-Object { Test-Path "$Root/$_/Libraries" -PathType Container } | Select-Object -First 1
    if ($selected -cne $target) { throw "Shadow or fallback for $target" }
    $files = @(Get-ChildItem "$Root/$selected/Libraries" -Force)
    if ($files.Count -ne 1 -or $files[0].Name -cne 'QuestRequestPreview.dll') { throw 'Unexpected library contents' }
    $dll = $files[0].FullName
    if ([Diagnostics.FileVersionInfo]::GetVersionInfo($dll).ProductVersion -cne $info.ModVersion) { throw 'Version mismatch' }
    $il = (ilspycmd -il $dll) -join "`n"
    if ($LASTEXITCODE -or ($il.Contains('NPCShip::HailUI') -ne ($target -eq '1.0')) -or
        ($il.Contains('ShipHailActionUI') -ne ($target -eq '1.0'))) { throw 'Wrong hail branch' }
    foreach ($symbol in 'UIUtils::AfterShowPopup','QuestTrackerHandoff::FocusTracker','GameQuery::AcceptQuest','QuestData::SetState') {
        if ([regex]::Matches($il,[regex]::Escape($symbol)).Count -ne 1) { throw "Unexpected count for $symbol" }
    }
    if ($il -notmatch '(?s)GameQuery::AcceptQuest.{1,350}::Ask\(.{1,250}Lifetime::Dispose\(\).{1,140}brtrue(\.s)?\s+IL_\w+\s+IL_\w+: ret\s+IL_\w+: ldarg.1\s+IL_\w+: call void .*?QuestTrackerHandoff::FocusTracker') {
        throw 'Review refusal path before tracker handoff'
    }
    "PASS $target selection and compiled response checks"
}
