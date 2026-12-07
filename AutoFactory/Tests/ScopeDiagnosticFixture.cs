using System;
using System.Collections.Generic;
using System.Reflection;

// An ordinary PE loaded from bytes by the diagnostic harness. Metadata reads
// must not execute either this initializer or this attribute's constructor.
[FixtureMarker]
public static class HarmonySharedState
{
    public static Dictionary<MethodBase, byte[]> state;
    public static Dictionary<MethodInfo, MethodBase> originals;
    public static int version;
    static HarmonySharedState()
    {
        Environment.SetEnvironmentVariable("AF_SCOPE_TEST_CCTOR", "executed");
    }
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class FixtureMarkerAttribute : Attribute
{
    public FixtureMarkerAttribute()
    {
        Environment.SetEnvironmentVariable("AF_SCOPE_TEST_ATTRIBUTE", "executed");
    }
}
