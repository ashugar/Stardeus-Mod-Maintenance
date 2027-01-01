using System.Reflection;

[assembly: AssemblyTitle("Auto Hauling")]
[assembly: AssemblyDescription("Vanilla Store automation with Core-managed worker bidding, stale-task refresh, and cooperative ownership handoffs")]
[assembly: AssemblyCompany("jleas")]
[assembly: AssemblyProduct("Auto Hauling")]
[assembly: AssemblyVersion("1.2.2.0")]
[assembly: AssemblyFileVersion("1.2.2.0")]
[assembly: AssemblyInformationalVersion("1.2.2")]

// Evidence of which build output was selected, never a runtime feature gate.
#if STARDEUS_1_0_OR_NEWER
[assembly: AssemblyMetadata("StardeusGameTarget", "1.0")]
#else
[assembly: AssemblyMetadata("StardeusGameTarget", "0.15")]
#endif
