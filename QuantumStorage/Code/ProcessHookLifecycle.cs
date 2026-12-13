using System;

namespace Game.Systems.QuantumStorage
{
    // Hook code belongs to the process; runtime networks and reservations do not.
    // A failed first transaction is refused until restart, even after successful rollback.
    internal sealed class ProcessHookLifecycle
    {
        private readonly object sync = new object();
        private bool installing, failed;
        internal bool Installed { get; private set; }
        internal bool CleanupUnconfirmed { get; private set; }
        internal bool EnsureInstalled(Action install, Action rollback)
        {
            lock (sync)
            {
                if (Installed) return false;
                if (installing || failed) throw new InvalidOperationException("Hook installation requires a fresh process after failure.");
                installing = true;
                try { install(); Installed = true; return true; }
                catch
                {
                    failed = true;
                    try { rollback(); } catch { CleanupUnconfirmed = true; }
                    throw;
                }
                finally { installing = false; }
            }
        }
    }
}
