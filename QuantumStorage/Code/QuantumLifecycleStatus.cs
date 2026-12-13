using System;

namespace Game.Systems.QuantumStorage
{
    internal static class QuantumLifecycleStatus
    {
        // D.Log is conditional and omitted from release builds. These bounded
        // setup/arm confirmations must remain observable without query logging.
        internal static void Report(string format, params object[] args)
        {
            try { UnityEngine.Debug.Log(args.Length == 0 ? format : string.Format(format, args)); }
            catch (Exception) { } // Logging must never disable a working world.
        }
    }
}
