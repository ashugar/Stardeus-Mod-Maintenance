# Versioned package layout checks

Run `node --test AutoHauling/Tests/VersionLayout/version-layout.test.cjs` from the
repository root after both target builds. Set `AH_PACKAGE_ROOT` to an absolute
prepared or extracted package directory to check that exact payload instead.
The default points to this checkout's AutoHauling folder. No game dependencies,
settings, saves or network access are used.

The portable selector mirrors the inspected Core `Consts.ModDirLoadOrder` and
`ModInfo.ModFilePath` directory/file lookup contract for v0.15.27.3277 and
v1.0.0-rc20.3293. It does **not** execute Core. Independent exact-assembly loader
inspection supplies the parity evidence; these checks exercise the package and
synthetic precedence/fallback/non-merging cases. Missing content returns the
root candidate, as native ModFilePath does. Temporary cases use unique OS-temp
directories and remove only those fixture directories.

The actual package checks preserve the root Workshop identity, verify complete
0.15 and 1.0 Libraries with one distinct own PE DLL each, reject a stale root DLL
or CommonPre shadow, and keep compatible artwork/docs shared. AH has no DLLFiles
declaration; adding one requires explicit file-level loading coverage. These
tests do not prove binary API compatibility, UI/gameplay, save safety or runtime
selection. The compiled CompatibilityHarness checks each target's assembly
metadata, native references and isolated behavior separately; fresh game logs
must still establish the selected path and exercised features in each branch.
