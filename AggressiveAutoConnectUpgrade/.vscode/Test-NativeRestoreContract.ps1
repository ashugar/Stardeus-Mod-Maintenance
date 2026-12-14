param(
    [Parameter(Mandatory)][string] $ManagedPath,
    [Parameter(Mandatory)][string] $CandidateDll
)

$ErrorActionPreference = 'Stop'
$managedDirectory = (Resolve-Path -LiteralPath $ManagedPath).Path
$resolver = [System.Runtime.Loader.AssemblyLoadContext]::Default
$resolveManaged = {
    param($context, $name)
    $assemblyPath = Join-Path $managedDirectory ($name.Name + '.dll')
    if (Test-Path -LiteralPath $assemblyPath) {
        return $context.LoadFromAssemblyPath($assemblyPath)
    }
    return $null
}.GetNewClosure()
$resolver.add_Resolving($resolveManaged)
try {
    $candidate = $resolver.LoadFromAssemblyPath((Resolve-Path -LiteralPath $CandidateDll).Path)
    $game = $resolver.LoadFromAssemblyPath((Join-Path $managedDirectory 'Game.dll'))
    $harmony = $resolver.LoadFromAssemblyPath((Join-Path $managedDirectory '0Harmony.dll'))
    $node = $game.GetType('Game.Components.ElectricNodeComp', $true)
    $original = $node.GetMethod('TryRestoreConnections', [Reflection.BindingFlags]'Instance,NonPublic,DeclaredOnly')
    $contract = $candidate.GetType('AggressiveAutoConnectUpgrade.NativeRestoreContract', $true)
    $matches = $contract.GetMethod('Matches', [Reflection.BindingFlags]'Static,NonPublic')
    $matchesInstructions = $contract.GetMethod('MatchesInstructions', [Reflection.BindingFlags]'Static,NonPublic')
    $readOriginal = $contract.GetMethod('ReadInstructions', [Reflection.BindingFlags]'Static,NonPublic')
    if (!$matches.Invoke($null, @($original))) { throw 'Installed native restore contract refused.' }
    $code = $readOriginal.Invoke($null, @($original))
    if (!$matchesInstructions.Invoke($null, (, $code))) { throw 'Original instruction list refused.' }

    $instructionType = $harmony.GetType('HarmonyLib.CodeInstruction', $true)
    $nop = [Activator]::CreateInstance($instructionType, @([Reflection.Emit.OpCodes]::Nop, $null))
    $code.Insert(0, $nop)
    if (!$matchesInstructions.Invoke($null, (, $code))) { throw 'Harmless NOP rebuild refused.' }
    $code.RemoveAt(0)

    $branch = $code | Where-Object { $_.opcode -eq [Reflection.Emit.OpCodes]::Brtrue_S } | Select-Object -First 1
    $branch.opcode = [Reflection.Emit.OpCodes]::Brfalse_S
    if ($matchesInstructions.Invoke($null, (, $code))) { throw 'Changed null branch was accepted.' }
    $branch.opcode = [Reflection.Emit.OpCodes]::Brtrue_S

    $clear = $code | Where-Object { $_.opcode -eq [Reflection.Emit.OpCodes]::Stfld } | Select-Object -First 1
    $clear.opcode = [Reflection.Emit.OpCodes]::Ldfld
    if ($matchesInstructions.Invoke($null, (, $code))) { throw 'Missing consume store was accepted.' }
    $clear.opcode = [Reflection.Emit.OpCodes]::Stfld

    $data = $game.GetType('Game.Components.ComponentData', $true)
    $remove = $data.GetMethod('RemoveIntSet', [type[]]@([string]))
    if (!$remove) { throw 'Native cleanup fixture could not resolve ComponentData.RemoveIntSet.' }
    $insertAt = $code.IndexOf($clear) + 1
    $getData = $node.GetProperty('Data').GetGetMethod()
    $code.Insert($insertAt++, [Activator]::CreateInstance($instructionType, @([Reflection.Emit.OpCodes]::Ldarg_0, $null)))
    $code.Insert($insertAt++, [Activator]::CreateInstance($instructionType, @([Reflection.Emit.OpCodes]::Call, $getData)))
    $code.Insert($insertAt++, [Activator]::CreateInstance($instructionType, @([Reflection.Emit.OpCodes]::Ldstr, 'ReconnectAfterBuild')))
    $code.Insert($insertAt, [Activator]::CreateInstance($instructionType, @([Reflection.Emit.OpCodes]::Callvirt, $remove)))
    if ($matchesInstructions.Invoke($null, (, $code))) { throw 'Native cleanup call was accepted.' }
    'PASS installed native restore IL, harmless NOP rebuild, changed branch, missing consume store and native cleanup refusal.'
}
finally {
    $resolver.remove_Resolving($resolveManaged)
}
