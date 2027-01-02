# PNG asset footprint review

Read build/ModMaintenance/PngOptimization.README.md and adjacent Oxipng.tool.json; verify the checkout if moved. Use stardeus-png-maintenance when available. Keep detailed options and installation pins in that maintained guide rather than duplicating them here.

Coordinator: distinguish tool setup, copy-only audit, named asset edits, hook changes, deployment and publication. Do not infer later stages from setup authorization. Preserve live/private-source boundaries and SWO mirroring policy.

Asset auditor/Implementer: inventory exact files and before sizes, preserve originals, use pinned conservative options on private copies, inspect exit codes and retain per-file provenance. Only apply independently verified smaller results within authorized development scope.

Validator: independently compare original-precision decoded samples including alpha/hidden RGB, dimensions and required colour/other metadata. Review animation/special chunks separately; reject unsupported coverage. Preview relevant texture edges/atlases and distinguish pixel checks from runtime rendering. Check partial staging and existing privacy hooks are preserved.

Closure/Release Auditor: check installed tool pin/version/hash and license, scope, measured savings and preservation evidence. Do not claim synthetic fixtures establish real-asset savings, texture-memory reduction, loader compatibility or publication. No hook is installed by setup; future integration needs separate review of final staged bytes and failure handling.
