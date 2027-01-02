#requires -Version 7.2
[CmdletBinding()]
param(
    [switch]$Write,
    [string]$Instructions = "$HOME/Documents/Codex/.agents/AGENTS.md",
    [string]$Council = "$HOME/.agents/skills/stardeus-council",
    [string]$Png = "$HOME/.codex/skills/stardeus-png-maintenance",
    [string]$Audit = "$HOME/.codex/automations/weekly-stardeus-read-only-audit/automation.toml"
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath("$PSScriptRoot/../..")
$targets = [ordered]@{}
$issues = @()
$changes = @()
function Read-Guide([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Refusing linked file' }
    return [IO.File]::ReadAllText($item.FullName).Replace("`r`n","`n")
}
function Format-Guide([string]$body) {
    $body = $body.Replace($Instructions.Replace('\','/'), 'AGENTS.md at the repository root')
    $body = $body.Replace(($HOME.Replace('\','/') + '/Documents/Codex/Stardeus-Mod-Maintenance/'),'')
    $body = $body.Replace('../Stardeus-Mod-Maintenance/','').Replace('../../../.agents/skills/','build/AI-Guidance/skills/')
    if ($body -match '(?i)\b[a-z]:[\\/]|/(home|Users)/[^$<]|-----BEGIN .*PRIVATE KEY|gh[pousr]_[a-zA-Z0-9]{20,}' -or
        $body.Contains($HOME) -or $body.Contains([char]0)) { throw 'Private or binary content requires manual review' }
    return $body.TrimEnd() + "`n"
}
$skills = [ordered]@{
    'stardeus-council' = @{source=$Council; files=@(
        'SKILL.md','agents/openai.yaml','scripts/pr-batch.ps1',
        'references/closure.md','references/github-batches.md','references/memory-churn.md',
        'references/png-assets.md','references/process-coverage.md','references/roles.md'
    )}
    'stardeus-png-maintenance' = @{source=$Png; files=@('SKILL.md')}
}
foreach ($name in $skills.Keys) {
    $spec = $skills[$name]
    $dir = Get-Item -LiteralPath $spec.source -Force
    if ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Refusing linked skill' }
    foreach ($entry in Get-ChildItem -LiteralPath $dir.FullName -Recurse -Force) {
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Refusing linked skill content' }
        $rel = [IO.Path]::GetRelativePath($dir.FullName,$entry.FullName).Replace('\','/')
        if (!$entry.PSIsContainer -and $rel -cnotin $spec.files) { $issues += "Review unlisted local file in $name" }
    }
    foreach ($rel in $spec.files) {
        $targets["build/AI-Guidance/skills/$name/$rel"] = Format-Guide (Read-Guide "$dir/$rel")
    }
}
$public = Read-Guide "$root/AGENTS.md"
$blocks = [regex]::Matches($public,'(?s)<!-- repository-only:start -->.*?<!-- repository-only:end -->')
if ($blocks.Count -ne 1) { throw 'Review repository-specific instructions' }
$guide = Format-Guide (Read-Guide $Instructions)
$guide = $guide.Replace('$HOME/.agents/skills/', 'build/AI-Guidance/skills/')
$anchor = '## PNG asset footprint'
if ([regex]::Matches($guide,$anchor).Count -ne 1) { throw 'Review changed section structure' }
$targets['AGENTS.md'] = $guide.Replace($anchor, $blocks[0].Value + "`n`n" + $anchor)
# Never export automation state, local history or a raw prompt.
if (Test-Path -LiteralPath $Audit) {
    $match = [regex]::Match((Read-Guide $Audit),'(?m)^prompt = (".*")$')
    if (!$match.Success) { throw 'Review audit format locally' }
    $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
        [Text.Encoding]::UTF8.GetBytes($match.Groups[1].Value)))
    if ($hash -ne 'D185A29B887FB5DACAFD3E6F793649070649EDC165D80149FD01CDF8898975F1') {
        $issues += 'Review changed weekly instructions and update the portable template and prompt checksum'
    }
} else { Write-Warning 'Local weekly audit unavailable. Template comparison skipped.' }
foreach ($rel in $targets.Keys) {
    $path = Join-Path $root $rel
    for ($dir = [IO.DirectoryInfo]::new((Split-Path $path)); $dir -and $dir.FullName -ne $root; $dir=$dir.Parent) {
        if ($dir.Exists -and ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Linked destination' }
    }
    if (!(Test-Path -LiteralPath $path) -or (Read-Guide $path) -cne $targets[$rel]) {
        $changes += $rel
        Write-Output "Drift: $rel"
    }
}
if ($issues.Count) { throw ($issues -join "`n") }
if ($changes.Count -and !$Write) { throw 'Guidance differs. Reconcile in a reviewed task worktree.' }
if ($Write -and $changes.Count) {
    $branch = git -C $root branch --show-current
    if ($LASTEXITCODE -or !$branch -or $branch -eq 'main') { throw 'Use a dedicated task branch' }
    $dirty = git -C $root status --porcelain=v1 --untracked-files=all --ignored -- $changes
    if ($LASTEXITCODE -or $dirty) { throw 'Preserve and reconcile pending destination edits before writing' }
    foreach ($rel in $changes) {
        $path = Join-Path $root $rel
        [IO.Directory]::CreateDirectory((Split-Path $path)) | Out-Null
        [IO.File]::WriteAllText($path,$targets[$rel])
    }
}
Write-Output "Checked $($targets.Count) guidance files. Changed: $($changes.Count)."
