# Changelog

## 2.3.7

Androids with Maintenance but no Health need now use Core's age-based immunity gain and loss rates for Space Diarrhea and Food Poisoning. Rates refresh when needs change and weekly. Treatment routing, blood processing and surgical fatigue are unchanged.

Organ protection follows the installed part in any recipient. The stomach governs new Food Poisoning exposure; the intestines govern new Space Diarrhea exposure.

- Makeshift organs remain mechanical and retain normal susceptibility.
- Bionic stomachs and intestines halve exposure progress and have a 50% chance of entering each applicable story selection pool. This is not a guarantee of half as many infections. Bionic organs reduce digestive disease and Toxemia wounds by one severity level.
- A Degeneracy Reactor blocks new Food Poisoning. An After Burner blocks new Space Diarrhea. Advanced organs are protected individually from those diseases' wounds and Toxemia wounds.

Changing parts does not erase an active illness or grant permanent immunity. The update does not enable kidney toxicity simulation on Androids or change starvation, oxygen requirements or combat damage.

## 2.3.6

Added the missing Android `[L]` body sprite family, including all standing and lying directions, using the existing Android silhouette. Android body-type generation settings and saved appearance identities are unchanged.

The tested asset candidate loaded on Stardeus v0.15.27.3277 without missing-sprite warnings, and the user observed Android bodies and portraits displaying correctly. No appearance-refresh workaround or saved-data migration was added; this does not establish a neutral-sprite fallback or automatic repair of previously saved null body sprites.

## 2.3.5

Fixed surgical reinstallation of the Android Quantum Nexus. Its Brain-slot body-part definition now uses Android-specific compatibility instead of robotic-only compatibility, which rejected Androids because their species intentionally remains biological.

The separate robotic Quantum Nexus Core is unchanged. Native surgery, mind transfer, reservations, and body-state handling remain under Core control. Nexus reinstallation and save/load were confirmed in game before promotion to this release.

## 2.3.4

Updated the emergency Android raid fallback for the Stardeus v0.15.0-rc344 raid-selection changes. The compatibility hook now targets Core's `RaiderPicker.DrawSpecies` path, preserves forced-Human raids and normal weighted faction selection, and fails closed with a bounded diagnostic if Core changes the expected instruction shape again.

Automatic Install Missing Parts and Replace Bad Parts operations for Androids now respect the player's Forbidden setting on loose components. PAE retains its mixed biological and robotic compatibility rules while leaving manual part selection, reservations, delivery, cancellation, and item identity under Core control.

The repaired `2.3.3` candidate loaded cleanly on rc344 without the previous zero-replacement warning or Harmony errors, and the affected behavior was confirmed in game before promotion to this release.

## 2.3.3

Migrated Android population integration to the Stardeus v0.15.0-rc332 generation paths. New stasis sleepers, survivor groups, derelict inhabitants, selected gifts, and combat-raid fallbacks can once again include Androids at the intended share. Existing and preset stasis sleepers retain their saved identities instead of being regenerated.

Removed obsolete `BleedChance` properties from Power Hand and Entropy Exchanger definitions. Current Core derives bleeding from wound severity and damage type, so this is configuration cleanup without a gameplay balance change.

Added explicit method-signature and replacement-count checks to the remaining population transpilers so future Core changes fail visibly instead of becoming silent no-ops.

## 2.3.2

Updated the Android species definition for the Stardeus v0.15.0-rc294 mental-needs changes. Androids now explicitly receive Mental Health alongside Fun, allowing both needs to remain associated with the Android mind through body and Quantum Nexus transfers.

This removes Core's validation warning that Androids granted Fun without the required Mental Health need. Existing saves use Core's normal mind deserialization path and do not require a custom migration.

## 2.3.1

Restored Android faction raid generation for Stardeus v0.15.0-rc290. Androids remain eligible for Adventurer, Old Earth, Pirate, and Scavenger raids with the existing relative selection weight of 0.05. Core still controls raid points, equipment, and flight requirements. Forced-Human and bots-only selection paths are unchanged.

Removed the four obsolete faction JSON patches and moved the existing Android emergency fallback hook to CombatRaid.SpawnRaiders.

Android spawning in Pirate raids was confirmed in game. The other three factions use the same validated hook and selection policy, but were not separately observed in game.
