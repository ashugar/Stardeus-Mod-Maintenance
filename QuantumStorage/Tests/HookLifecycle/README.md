# Process hook installation fixture

Run `dotnet run --project QuantumStorage/Tests/HookLifecycle/HookLifecycle.Tests.csproj -c Release`.

Links the actual production `ProcessHookLifecycle` helper. Controlled callbacks test one successful installation across repeated calls, partial failures at several installation points, original-exception identity, successful and failed rollback, sticky refusal after failure, recursive initialization and concurrent first callers. World cleanup is represented only by an independent callback counter: this does not execute game systems, inventory/reservation teardown, Harmony wrapper generation, Unity, saves, memory retention or FPS.

Also links the actual `ProcessHarmonyCensus` helper against inert public metadata substitutes. It checks missing/duplicate/changed own hook identity, priority, insertion index and order directives; enumeration order; and exclusion of a separately managed optional integration. This is an own-membership census, not validation of foreign hook ordering, effective Harmony sorting or detour behavior.
