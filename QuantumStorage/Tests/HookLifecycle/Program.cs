using System;
using System.Collections.Generic;
using System.Threading;
using Game.Systems.QuantumStorage;

static partial class Program
{
    static int checks;
    static void Must(bool value, string reason) { checks++; if (!value) throw new Exception(reason); }
    static Exception Failure(Action action)
    { try { action(); } catch (Exception error) { return error; } throw new Exception("Expected refusal"); }

    static void Main()
    {
        var hooks = new ProcessHookLifecycle(); int installs = 0, removals = 0, worldResets = 0;
        var registered = new HashSet<string> { "foreign" };
        Action install = () => { installs++; registered.Add("quantum"); };
        Action rollback = () => { removals++; registered.Remove("quantum"); };
        Must(hooks.EnsureInstalled(install, rollback) && hooks.Installed, "first complete installation commits success");
        for (int i = 0; i < 10; i++)
        {
            // Hook installation and world teardown have independent lifetimes.
            worldResets++;
            Must(!hooks.EnsureInstalled(install, rollback), "reload does not install a successful process hook set again");
        }
        Must(installs == 1 && removals == 0 && worldResets == 10 && registered.SetEquals(new[] { "foreign", "quantum" }),
            "successful repeated calls do not generate install or removal callbacks; independent teardown can still run");
        Must(!hooks.EnsureInstalled(() => throw new Exception("must not execute"), () => throw new Exception("must not execute")),
            "successful install never re-enters callback even if later callbacks would fail");

        for (int failAt = 0; failAt < 3; failAt++)
        {
            var transaction = new ProcessHookLifecycle(); var own = new HashSet<int>();
            var nativeFailure = new InvalidOperationException("original install failure " + failAt);
            int attempts = 0, rollbacks = 0;
            var seen = Failure(() => transaction.EnsureInstalled(() =>
            {
                attempts++;
                for (int i = 0; i < 3; i++) { if (i == failAt) throw nativeFailure; own.Add(i); }
            }, () => { rollbacks++; own.Clear(); }));
            Must(ReferenceEquals(seen, nativeFailure), "installation preserves original exception identity");
            Must(!transaction.Installed && !transaction.CleanupUnconfirmed && own.Count == 0 && rollbacks == 1,
                "partial installation is not committed and rollback clears only fixture-owned hooks");
            Must(Failure(() => transaction.EnsureInstalled(() => attempts++, () => rollbacks++)) is InvalidOperationException &&
                attempts == 1 && rollbacks == 1, "failed transaction cannot retry later in the same process");
        }

        var damaged = new ProcessHookLifecycle(); var first = new Exception("install sentinel");
        var cleanup = new Exception("rollback sentinel"); int retries = 0;
        Must(ReferenceEquals(first, Failure(() => damaged.EnsureInstalled(() => throw first, () => throw cleanup))),
            "rollback failure does not replace original installation exception");
        Must(!damaged.Installed && damaged.CleanupUnconfirmed, "unconfirmed cleanup cannot be marked installed");
        Failure(() => damaged.EnsureInstalled(() => retries++, () => retries++));
        Must(retries == 0, "unconfirmed cleanup stays refused without additional hook mutation");

        var reentrant = new ProcessHookLifecycle(); int nestedInstalls = 0, nestedRollback = 0;
        var refused = Failure(() => reentrant.EnsureInstalled(() => reentrant.EnsureInstalled(() => nestedInstalls++, () => nestedRollback++),
            () => nestedRollback++));
        Must(refused is InvalidOperationException && !reentrant.Installed && nestedInstalls == 0 && nestedRollback == 1,
            "recursive install is refused and enclosing transaction rolls back once");
        var parallel = new ProcessHookLifecycle(); int parallelInstalls = 0, firstCalls = 0, errors = 0;
        using var entered = new ManualResetEventSlim(); using var release = new ManualResetEventSlim();
        using var started = new CountdownEvent(8);
        void Ensure() { try { if (parallel.EnsureInstalled(() => { Interlocked.Increment(ref parallelInstalls); entered.Set(); release.Wait(); }, () => { })) Interlocked.Increment(ref firstCalls); } catch { Interlocked.Increment(ref errors); } }
        var firstThread = new Thread(Ensure); firstThread.Start(); entered.Wait();
        var contenders = new Thread[8];
        for (int i = 0; i < contenders.Length; i++) { contenders[i] = new Thread(() => { started.Signal(); Ensure(); }); contenders[i].Start(); }
        started.Wait(); release.Set(); firstThread.Join(); foreach (var thread in contenders) thread.Join();
        Must(parallel.Installed && parallelInstalls == 1 && firstCalls == 1 && errors == 0,
            "concurrent first callers serialize one transaction; all later callers reuse installed hooks");
        CensusChecks();
        Console.WriteLine("Actual process hook transaction/census helpers passed: " + checks + " checks. Callback/metadata substitutes; not Harmony/Unity lifecycle or memory/FPS proof.");
    }
}
