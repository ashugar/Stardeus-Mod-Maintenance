# Auto Factory dual-version checks

Use one disposable save copy per branch. Keep the originals outside the test.
Never load the 1.0 copy back into 0.15. Production Goals Tables live in shared
player settings. Test with a new, uniquely named table and leave existing
tables untouched.

## Before each run

1. Enable Auto Utilities Mod Framework 1.5.0 and Auto Factory on that branch.
   Confirm one Auto Factory entry. Use the same mod list for repeats.
2. Confirm Player.log names the expected game and Auto Factory 1.5.17.
   Check the DLL path contains the branch's Libraries folder. The root
   Libraries folder must contain no AutoFactory.dll.
3. Load the copy and unpause. Check the Auto Factory panel, shortcut,
   category expansion, scrolling and Goal/Priority edits. Save and reload
   the temporary table. Check Clear unloads it without changing that table.

## Version-specific checks

- 0.15 — Confirm Nano Smelting, Nano Fabrication and Nano Cloning use the
  original research materials, including Synthetic and Energy where applicable.
  Check available organ recipes follow the native Cloning Pod. Repeat on a
  second world load to check registration and duplicate orders.
- 1.0 — Confirm Nano Smelting uses Basic and High-Tech, Nano Fabrication
  uses High-Tech and Nano Cloning uses Biotic and High-Tech. Confirm no
  legacy Datoid notice names Auto Factory. Disposal-only routes must not
  appear in production. If upgrading a spare old save containing an obsolete
  recipe, check Core cancels it and returns delivered ingredients once.

## On both versions

- Replace a Furnace, Fabricator and Cloning Pod with their corresponding Nano
  facilities. Check construction, rotation, Nanobot refill and one eligible
  order per facility. Empty fuel should stall progress. Refill and verify
  production resumes. Keep a locked goal and a feasible goal, then verify the
  unlocked one proceeds. Test a manual order and a room-scoped machine.
- Inspect Owned for a stored coreless chassis, a live friendly robot and
  friendly/neutral versus hostile spare minds. Confirm a completed batch
  awaiting delivery does not trigger an extra order.
- Save while an eligible order is in progress. Reload, unpause, verify the
  goal, priority, order ownership and scope persist, then watch it finish once.
  With Planning Overhaul enabled, check a material request reaches a compatible
  machine and clears when the plan no longer requires it.
- Exit normally. Before relaunching, preserve Player.log, the three generated
  Patched/Core/Definitions/Objects/Devices JSON files (Furnace, Fabricator,
  CloningPod), and any new private Auto Factory refusal log. Note the actions
  tested and the outcome. A silent guard is normal. Keep save files private.
