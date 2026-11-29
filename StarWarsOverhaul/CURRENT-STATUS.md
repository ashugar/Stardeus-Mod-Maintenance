# Star Wars Overhaul — current status

Updated 29 November 2026. Installed mod identity: **0.4.75**. This documentation and promotional-art refresh does not increment the version, rebuild the DLL, change gameplay or publish to Workshop.

## Installed content

- Phases 1–4 complete for the approved scope: native equipment/structure reskins, seven native robotic Being reskins, additional equipment and five additional faction structural sets.
- Phase 5 in progress: 17 organic race families / 20 organic species IDs plus Protocol Droid. Human and native robotic baselines retained. Remaining droids and pets are not installed; prior image-generation failure alone no longer excludes a droid candidate.
- Catalogued promotional selections: 76 Clothing-slot, 32 Hat-slot, 83 Helmet-slot, 121 Weapon-slot, 84 Suit-slot items, including reskinned Core counterparts. Names such as “helmet” do not override the native equipment-slot classification.
- Added race families: Wookiee, Ewok, Jawa, Gungan, Kaminoan, Twi'lek, Lasat, Geonosian, Umbaran, Trandoshan, Pau'an, Kel Dor, Zabrak, Pantoran, Kyuzo, Chiss and Bothan. Variants and candidate exclusions remain in the Phase 5 checklist.
- Neutral/default affiliation groundwork is planning metadata; full faction restrictions and raid equipment segregation remain Phases 6–7.
- Population selection and tutorial stasis safety installed in 0.4.73/0.4.74; AUMF 1.5.0 build-menu/headwear lifecycle integration installed in 0.4.75. Requires AUMF 1.5.0. Do not confuse these separate feature scopes.
- Scrollable Research Cards is a separate QoL mod which the user confirmed working. Workshop publication and making it a Workshop dependency of SWO are planned, not completed.

## Promotional artwork

User approved clothing, hats, weapons and suits collages, cleaned/accepted the helmet image, and accepted the directly composed tinted race collage. All 17 race representatives wear varied garments with exposed heads. The race composition applies palette values from the installed mod to base head/body sprites; it is not an exact runtime-rendering or fit test.

User approved the revised cover and reports copying it into SWO. It uses existing equipment/portraits, the family's purple/cyan frame, an Executor-class Super Star Destroyer backdrop and the v0.15 compatibility badge. A badge is presentation, not evidence of testing every game build.

The downloaded backdrop's provenance is recorded in the private promotional-art workspace and should be retained for future publication review. No claim of ownership of Star Wars imagery is made. Live media copies are user-managed; do not overwrite them with earlier generated drafts.

## Memory / lifecycle investigation

User-operated controlled tests completed. Collection-level retained Harmony history growth fell from 792 to 196 entries per reload; idle-adjusted private-process growth across ten reloads fell from 686.13 to 378.06 MiB. The measurements do not attribute memory bytes to any single mod. SWO still appeared in remaining contributor counts; residual memory growth and shutdown texture cleanup were not solved.

No texture/resource cleanup fix has been applied. User deferred further cleanup to Phase 11. Keep cleanup changes on hold.

## Pending validation and next work

Continue Phase 5 droids/pets when requested. Preserve candidate duplicate-family exclusions, feasibility holds, job-specific programming, neutral/faction naming and preview-before-installation workflow.

Phase 10 retains explicit garment/headwear fit and facing issues, including provisional Clan Wren views. Native-body silhouettes, all poses/body types, eyes, equipment coverage, anatomy/medical behavior, job programming, actual arrival routes, stasis hold/release, save/load and translation fluency require their recorded in-game checks. Static validation and artwork approval do not establish all these behaviors.

See ROADMAP.md for every phase. Historical README entries and installation/rollback receipts remain snapshots; old versions in them are intentional.

## Documentation refresh checks

- Current manifest ModVersion, project VersionPrefix, lifecycle ConsumerVersion and assembly identity reconciled without a version increase.
- Description remains below 8,000 characters, preserves every roadmap phase including 8B, and uses Steam-style [strike] markup for completed Phases 1–4.
- Manifest fields other than Description preserved. Code, definitions, translations, sprites and DLLs unchanged by this refresh.

