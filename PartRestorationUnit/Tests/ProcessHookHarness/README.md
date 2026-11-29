# Compiled production callback checks

This isolated desktop harness loads the actual candidate DLL and installed Core
types, then invokes all seven production wrappers with null/uninitialized native
instances. It checks actual-instance plumbing and inactive native fallthrough.
No Harmony installation, game tick, Unity world or save is executed.

Build outside the checkout and run with candidate DLL, installed Managed
directory, and installed AUMF Libraries directory as the three arguments.

The actual compiled system/world ownership gates are also exercised with two
uninitialized native worlds and their own Nanobot systems. A sentinel tracked
record proves late A wrappers, Ready, unload and Reset do not clear B. Matching
B Reset clears empty-operation records. Owner fields are supplied by reflection:
this does not execute actual world initialization, active reservation cleanup,
successful save recovery, Quantum ordering or gameplay. The companion registry
fixture covers hook installation/failure handling without native detours.

Recovery-phase checks distinguish loading, recovered-but-inactive delivery, and
ready delivery. Disabled recovery cannot report completion or activate. Actual
compiled Save writes the existing zero-operation count key through real
ComponentData even while delivery is paused after successful recovery.
