# PowerShell 7. Run in the canonical checkout or a linked worktree.
# Only the private queue is written. Git and GitHub changes belong to the caller.
[CmdletBinding()]
param(
 [Parameter(Mandatory)][ValidateSet('status','join','ready','hold','claim','release','finish','withdraw')][string]$Action,
 [ValidatePattern('^[a-zA-Z0-9_-]{1,80}$')][string]$Task,
 [string]$Batch, [string]$Note, [string]$Commit
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$common = git rev-parse --path-format=absolute --git-common-dir
if ($LASTEXITCODE -ne 0 -or !$common) { throw 'Run inside the verified repository' }
$file = Join-Path $common 'stardeus-council-queue-v1.json'
$lock = $null
if ($Action -ne 'status') {
 if (!$Task) { throw 'Specify a unique task ID' }
 for ($i=0; $i -lt 100; $i++) {
  try { $lock=[IO.File]::Open("$file.lock",'OpenOrCreate','ReadWrite','None'); break }
  catch [IO.IOException] { Start-Sleep -Milliseconds 100 }
 }
 if (!$lock) { throw 'Queue busy. Retry without bypassing the queue.' }
}
try {
 $q = @{batches=@()}
 if ([IO.File]::Exists($file)) {
  $q = [IO.File]::ReadAllText($file) | ConvertFrom-Json -AsHashtable
  if (!$q -or $q.batches -isnot [array]) { throw 'Invalid queue' }
 }
 if ($Action -eq 'status') { $q | ConvertTo-Json -Depth 10; return }
 $active=@($q.batches | Where-Object { $_.state -ne 'closed' })
 if ($Action -eq 'join') {
  if (!$Note) { throw 'Include mod, branch, scope and evidence location' }
  foreach ($x in $active) { if ($x.members.Contains($Task)) { throw 'Already registered. Read status.' } }
  $b = $active | Where-Object { $_.state -eq 'open' } | Select-Object -Last 1
  if (!$b) {
   $b=@{id=[guid]::NewGuid().ToString();state='open';owner='';members=@{};history=@()}
   $q.batches += $b
  }
  $b.members[$Task]=@{state='working';scope=$Note;commit='';note=''}
 } else {
  $b=$active | Where-Object { $_.id -eq $Batch }
  if (!$b -or !$b.members.Contains($Task)) { throw 'Unknown active batch or task' }
  $m=$b.members[$Task]
  if ($Action -in 'release','finish') {
   if ($b.state -ne 'claimed' -or $b.owner -cne $Task -or !$Note) { throw 'Claim owner and outcome note required' }
   $b.state=if ($Action -eq 'finish') {'closed'} else {'sealed'}
   $b.owner=''
  } elseif ($Action -eq 'claim') {
   if ($active[0].id -ne $Batch -or $b.owner -or $m.state -ne 'ready' -or
       @($b.members.Values | Where-Object { $_.state -notin 'ready','withdrawn' }).Count) {
     throw 'Wait for prior batch, claim owner or unfinished tasks'
   }
   $b.state='claimed'
   $b.owner=$Task
  } else {
   if ($b.owner -or $m.state -eq 'withdrawn' -or !$Note) { throw 'Frozen task or missing evidence note' }
   if ($Action -eq 'ready') {
    if ($Commit -notmatch '^[a-fA-F0-9]{40}$' -or (git rev-parse --verify 'HEAD^{commit}') -cne $Commit) { throw 'Pin exact task HEAD' }
    $m.commit=$Commit
    $m.state='ready'
   } elseif ($Action -eq 'withdraw') {
    $m.state='withdrawn'
    if (!@($b.members.Values | Where-Object { $_.state -ne 'withdrawn' }).Count) { $b.state='closed' }
   } else { $m.state='blocked' }
   $m.note=$Note
  }
 }
 $b.history += @{at=[DateTime]::UtcNow.ToString('o');task=$Task;action=$Action;note=$Note;commit=$Commit}
 $tmp="$file.$([guid]::NewGuid()).tmp"
 [IO.File]::WriteAllText($tmp,($q | ConvertTo-Json -Depth 10))
 [IO.File]::Move($tmp,$file,$true)
 $b | ConvertTo-Json -Depth 10
} finally { if ($lock) { $lock.Dispose() } }
