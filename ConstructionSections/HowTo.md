# Integrating with Construction Sections 1.6.0

Automatic grouping needs no code. Leave buildings in their usual construction categories. Choose JSON for fixed layouts or C# when your layout depends on runtime state. Use one registration path for each feature.

## Set up your mod

For a required integration, append `ConstructionSections` to the existing `Dependencies` array in your own `ModInfo.json`. Preserve other dependencies. A mod with no other requirements would use this fragment.

```json
{ "Dependencies": ["ConstructionSections"] }
```

Enable the framework, Construction Sections and your mod. Use your manifest’s stable mod ID as the owner. Labels may be translated or renamed. Keep IDs stable so player preferences still match.

## Choose a compatible version

The C# API remains at version 4. Check each feature with `SectionApi.Supports` before calling its methods. For JSON, use the lowest schema that supports every field in the file.

| Author option | Minimum provider | Minimum JSON schema | C# capability |
| --- | --- | --- | --- |
| Open a lone section by default | 1.1.0 | 4 | `SingleVisibleExpansion` |
| Add a section insignia | 1.2.0 | 5 | `SectionIcons` |
| Add a department tab icon | 1.2.0 | 5 | `TabIcons` |
| Group child sections under a parent | 1.3.0 | 6 | `NestedSections` |
| Decorate a heading or parent | 1.4.0 | 7 | `HeaderArtwork` |
| Stack a tab icon above its caption | 1.5.0 | 8 | `StackedTabIcons` |

For example, a tab with an icon, nested sections and heading artwork needs schema 7. Supply a separate compatible declaration for older providers. A `When` condition cannot make an unsupported schema readable. Version 1.4.2 includes the full-width artwork layout and tab icon cleanup fixes without changing the schema.

Players can use your defaults with the Edit toolbar closed. Leave room for player overrides and keep the same IDs when adjusting labels or decoration.

## JSON quick start

Place one UTF-8 file named `ConstructionSections.json` alongside your mod’s `ModInfo.json`. These examples are separate files for different scenarios. JSON is declarative. You do not need to compile a DLL.

### Group buildings in their native category

Replace the sample path with the full definition ID of a buildable object in your own mod. A folder name or translated building name alone will not work.

```json
{
  "SchemaVersion": 1,
  "Sections": [
    {
      "Id": "Garden",
      "Fallback": "Garden",
      "Definitions": ["Furniture/GardenPack/Planter"]
    }
  ]
}
```

The Planter appears under Garden in its original category. Keep variant families together. Use distinct numeric `Order` values to sort headings within your mod, lowest first.

### Expand a lone heading

Construction Sections 1.1.0 adds schema 4. The following example starts Garden closed alongside other headings and opens it when it is the only nonempty heading after eligibility and player layout changes. The synthetic Pinned heading does not count. Saved fold choices take priority. Temporary searches leave them untouched. The Edit toolbar can stay closed throughout.

```json
{
  "SchemaVersion": 4,
  "Sections": [
    {
      "Id": "Garden",
      "Fallback": "Garden",
      "Definitions": ["Furniture/GardenPack/Planter"],
      "DefaultCollapsed": true,
      "SingleVisibleExpansion": true
    }
  ]
}
```

The flag defaults to false and works on native, tab and contribution sections. For older providers distribute a separate schema 1–3 declaration without the new field. A conditional block cannot make schema 4 readable by 1.0.0.

For C# check `SectionApi.Supports("SingleVisibleExpansion")` before invoking the new calls in a separate helper. Keep the existing API 4 registration alone on older providers. After registration use `SectionApi.SetSingleVisibleExpansion(state, owner, id, true, tabId)` with a null tab ID for native sections. Set the ordinary fallback via `SetSectionDisplay`. For your own contribution use `SectionApi.SetContributionExpansion(state, contributor, host, tabId, id, true, defaultCollapsed: true)`. Each setter returns false if the matching code registration cannot be found. Use stable IDs and repeat configuration with each world's registrations. The JSON capability is `JsonSchema4`.

### Decorate a heading

Construction Sections 1.4.0 accepts `HeaderArtwork` on schema 7 section records, including group headings and contributed sections. Each image comes from the declaring mod. The following example uses two files under its own Art folder.

```json
{
  "SchemaVersion": 7,
  "Tabs": [{
    "Id": "Habitat",
    "Title": "Habitat",
    "Sections": [
      {
        "Id": "Quarters", "GroupOnly": true, "Fallback": "Crew quarters",
        "HeaderArtwork": "Art/Orbit.png"
      },
      {
        "Id": "Beds", "ParentId": "Quarters", "Fallback": "Sleeping quarters",
        "HeaderArtwork": "Art/Night.png",
        "Definitions": ["Objects/Furniture/BedSteel", "Objects/Furniture/BedWood"]
      }
    ]
  }]
}
```

Use the same relative path and PNG rules as icons. A transparent 256 × 24 strip is a good starting point. Keep the subject on the right and keep text out of the image. The renderer preserves aspect ratio, crops from the left, fades the leading edge, and reserves space for the label, count and insignia. From 1.4.1, artwork fills the remaining width after a 14-unit gap. Wide headings alternate original and mirrored strips, keeping the rightmost copy upright and fading only once. Height is capped at 48 UI units. Use patterns that work in both directions. Heading color and opacity affect the artwork. The player can hide it globally under Edit.

An unsafe path can reject the declaration. A missing image or insufficient space leaves a plain heading. The world cache shares identical owner/path requests with icons and permits 32 additional artwork requests, including failed lookups. Assets are released on world cleanup.

For API 4 clients, check `SectionApi.Supports("HeaderArtwork")` before entering a helper that references the new methods. After registering your section use either of these calls.

- `SectionApi.SetSectionArtwork(state, owner, id, path, tabId, parent: false)`. Use a null tab ID for native sections.
- `SectionApi.SetContributionArtwork(state, contributor, host, tabId, id, path, parent: false)` affects the contributor's own heading.

To decorate a group, assign its parent relationship first, pass the child section ID and set `parent: true`. All siblings share that parent. Pass a null path to clear a code-owned decoration. A missing registration or parent, ownership mismatch or invalid path returns false. A code child cannot override an existing JSON parent's artwork. Otherwise true accepts the declaration ahead of image loading. Reapply after replacing a registration. An artwork conflict by itself leaves the group intact with a plain background.

The schema capability is `JsonSchema7`. For older providers use a supported schema and omit HeaderArtwork. Schemas 1–6 retain their previous behavior.

### Nest sections under one heading

Construction Sections 1.3.0 adds JSON schema 6. The following tab starts with Sleeping quarters open and Storage folded unless the player has chosen otherwise.

```json
{
  "SchemaVersion": 6,
  "Tabs": [{
    "Id": "Habitat",
    "Title": "Habitat",
    "Sections": [
      { "Id": "Quarters", "GroupOnly": true, "Fallback": "Crew quarters", "ShowCount": true },
      {
        "Id": "Beds", "ParentId": "Quarters", "Fallback": "Sleeping quarters",
        "Definitions": ["Objects/Furniture/BedSteel", "Objects/Furniture/BedWood"]
      },
      {
        "Id": "Cabinets", "ParentId": "Quarters", "Fallback": "Storage",
        "Order": 10, "DefaultCollapsed": true, "Definitions": ["Objects/Furniture/Cabinet"]
      }
    ]
  }]
}
```

Declare the parent and children in the same `Sections` array. Native sections, shortcut tabs and shared contributions each support this format. A contributor can only group its own entries. A parent is a heading with no direct buildings and cannot have a parent. Give it a unique stable ID and a fallback title. In schema 6 its optional fields are `TranslationKey`, `DefaultCollapsed`, `ShowCount` and `When`. Schema 7 also allows `HeaderArtwork` on the parent. Keep conditions consistent so every active child has a parent. Missing references, duplicate IDs and unsupported fields can reject the entire file.

The first eligible child determines the group's default position. Child order follows the ordinary section order. The player can pin or reorder a branch among top-level headings and a child among its siblings. A child keeps its existing preference keys when grouped. Single-visible expansion applies among siblings. Counts follow grouped buttons after player visibility and pinning. Search includes the parent title and uses the ordinary flat results list. Empty parents produce no UI or building registration.

For C# keep the existing API 4 section registrations. After successful registration call the following methods from a helper gated by `SectionApi.Supports("NestedSections")`.

- `SectionApi.SetSectionParent(state, owner, id, parentId, translationKey, fallback, tabId, defaultCollapsed: false, showCount: true)`. Omit tabId or pass null for native sections.
- `SectionApi.SetContributionParent(state, contributor, host, tabId, id, parentId, translationKey, fallback, defaultCollapsed: false, showCount: true)`.

Use the same parent ID, localization and defaults for siblings. A null parent ID clears the relationship. A missing registration, invalid name or conflicting parent returns false. Registering a building section with an existing parent ID can return `InvalidSection`. Reapply the relationship after replacing a section. An ambiguous parent from overlapping sources falls back to separate sections. A parent has no separate unregister call.

For older versions keep a flat declaration that omits the parent records and ParentId fields. Schema 6 support is discoverable via `SectionApi.Supports("JsonSchema6")`. Schemas 1–5 retain their previous meaning.

### Add a department icon or section insignia

Construction Sections 1.2.0 accepts an optional `Icon` on schema 5 tab and section objects. A tab icon goes beside the department name. A section icon goes beside the heading, leaving the disclosure, count and click target intact. The two choices are independent. For example, a fictional habitat mod can place two PNGs under its own `Icons` folder.

```json
{
  "SchemaVersion": 5,
  "Tabs": [{
    "Id": "Habitat",
    "Title": "Habitat",
    "Icon": "Icons/Habitat.png",
    "Sections": [{
      "Id": "Beds",
      "Fallback": "Sleeping quarters",
      "Icon": "Icons/Moon.png",
      "Definitions": ["Objects/Furniture/BedSteel", "Objects/Furniture/BedWood"]
    }]
  }]
}
```

A native section can use the same field. A contributor sets it on its own section inside `Contributions` and supplies the PNG in its own mod. Only the host supplies the tab artwork. Use the declaring mod's stable manifest ID for C# registration.

- Supply a static PNG up to 256 × 256 pixels and 256 KiB. Compact icons fit an 18-unit box without stretching. Use a simple silhouette with a contrasting outline for light and dark themes. Keep translated text in the label.
- Use up to 160 characters relative to the folder containing ModInfo.json. Separate folders with forward slashes. Use letters, digits, dots, hyphens and underscores. Match case exactly. Avoid spaces, leading or trailing dots and reserved device names. Absolute paths, links, URLs and traversal are unsupported.
- An invalid declaration can reject the file. A missing or unreadable image leaves text in place. Each world caches up to 128 distinct owner/path requests including failures. Reopen the world after replacing artwork. A narrow tab can omit its icon to preserve the label.
- For older providers keep a separate schema 1–4 variant without icon fields. A capability condition inside a schema 5 file cannot make it readable by older versions.

For C# use the existing API 4 registrations first. Check `SectionApi.Supports("SectionIcons")` or `SectionApi.Supports("TabIcons")` before entering a helper that references the matching new methods. The JSON capability is `JsonSchema5`.

| Capability | Call after successful registration |
|---|---|
| SectionIcons | `SectionApi.SetSectionIcon(state, owner, id, "Icons/Moon.png", tabId)` (omit tabId for native headings) |
| SectionIcons | `SectionApi.SetContributionIcon(state, contributor, host, tabId, id, "Icons/Moon.png")` |
| TabIcons | `SectionApi.SetTabIcon(state, owner, tabId, "Icons/Habitat.png")` |

Pass null for the path to clear artwork. A false result means the code registration was missing, ownership did not match or the path was invalid. A true result accepts the declaration. The image loads separately when the menu is built. Repeat registrations and configuration per world.

### Stack a department icon above its caption

Construction Sections 1.5.0 adds schema 8. A tab owner can request `"IconLayout": "Stacked"` on a `Tabs` entry. The only accepted strings are `Compact` and `Stacked`, with exact casing. Omission means Compact. The field is invalid on headings and contributions. Only the host controls a shared tab.

```json
{
  "SchemaVersion": 8,
  "Tabs": [{
    "Id": "Habitat",
    "Title": "Habitat",
    "Icon": "Icons/Habitat.png",
    "IconLayout": "Stacked",
    "Sections": [{
      "Id": "Beds", "Fallback": "Sleeping quarters",
      "Definitions": ["Objects/Furniture/BedSteel", "Objects/Furniture/BedWood"]
    }]
  }]
}
```

Use the same PNG rules as compact icons. Stacked icons fit a 36-unit square, preserving aspect ratio. A transparent 96 × 96 PNG works well. Leave the localized title in the caption. The player can override the author layout under **Edit → Edit layout → Tabs**. Automatic follows the author's choice. If there is insufficient room the renderer falls back to inline or text-only display without changing the saved choice.

For C# API 4, check `SectionApi.Supports("StackedTabIcons")` before entering a helper that calls `SectionApi.SetTabIconLayout(state, owner, tabId, "Stacked")`. Call it after registering the tab. Set the image separately with `SetTabIcon`. Pass `"Compact"` to undo the request. False means the layout is invalid or there is no matching code-owned tab in that world. True stores a preference and does not guarantee an image will be shown. Repeat setup per world.

The JSON capability is `JsonSchema8`. For older providers use a separate compatible schema without `IconLayout`. Schemas 1–7 keep their original behavior. Test the selected and idle states, mixed iconless tabs, pinned rows and both scrollbar positions after resizing.

### Create a shared shortcut tab

For this example the host mod ID is `CSHabitat`. Schema 3 allows other mods to contribute. Remove `AllowContributions` for a private tab. Schema 2 also supports multiple ordinary tabs and selectors. Schema 1 covers basic sections or one simple shortcut tab.

```json
{
  "SchemaVersion": 3,
  "When": {
    "RequiresCapabilities": [
      "SharedTabs"
    ]
  },
  "Tabs": [
    {
      "Id": "Habitat",
      "Title": "Habitat",
      "AllowContributions": true,
      "InsertAfter": "Furniture",
      "Sections": [
        {
          "Id": "Beds",
          "Order": 10,
          "Fallback": "Sleeping quarters",
          "Definitions": [
            "Objects/Furniture/BedSteel",
            "Objects/Furniture/BedWood"
          ]
        }
      ]
    }
  ]
}
```

With an eligible bed, look for Habitat after Furniture. The shortcut uses the original building. It grants no unlocks. Empty headings can disappear, and a tab with no eligible buildings may have no button.

### Contribute from a second mod

Put this file in a different mod, such as `CSGalley`. Match the host’s owner and tab IDs exactly. If you renamed the host, update `TargetTab.Owner` too.

```json
{
  "SchemaVersion": 3,
  "When": {
    "RequiresCapabilities": [
      "SharedTabs"
    ]
  },
  "Contributions": [
    {
      "TargetTab": {
        "Owner": "CSHabitat",
        "Id": "Habitat"
      },
      "Sections": [
        {
          "Id": "Facilities",
          "Order": 20,
          "Fallback": "Dining",
          "Definitions": [
            "Objects/Furniture/ChairSteel",
            "Objects/Furniture/ChairWood",
            "Objects/Furniture/TableSteel1x2",
            "Objects/Furniture/TableWood1x2",
            "Objects/Devices/Fridge"
          ]
        }
      ]
    }
  ]
}
```

The second mod adds Dining to Habitat. The capability condition checks provider support. The host must also exist and accept contributions. A contribution can wait for its host. Register each definition once within a tab.

## C# quick start

Reference the matching `0.15/Libraries/ConstructionSections.dll` or `1.0/Libraries/ConstructionSections.dll` alongside the game assemblies for that target. Set `StardeusTarget` to `0.15` or `1.0`. The root library mirrors the legacy build for packaging compatibility. Keep the provider DLL out of your consumer package. Set the MSBuild property `ConstructionSectionsRoot` to the provider folder on your build machine.

```xml
<ItemGroup>
  <Reference Include="ConstructionSections">
    <HintPath>$(ConstructionSectionsRoot)/$(StardeusTarget)/Libraries/ConstructionSections.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>
```

Ship only your own library. The provider’s [source](Code/) is for reference. The following complete game system assumes a required dependency. Replace `CabinPack`, the system ID and the fictional locker path with your own values. Register on the main thread for each world and release only your own entries.

```csharp
using Game.Data;
using Game.Utils;
using KL.Utils;
using Game.Systems.ConstructionSections;

namespace Game.Systems.CabinPack
{
    public sealed class CabinMenu : GameSystem
    {
        private const string Owner = "CabinPack";
        private const string SystemId = "CabinPackMenu";
        public override string Id => SystemId;

        [SelfInit]
        private static void Install() => GameSystems.Register(SystemId, () => new CabinMenu());

        protected override void OnInitialize()
        {
            if (!SectionApi.Register(S, Owner, "Storage", 10, null, "Cabin storage",
                new[] { "Furniture/CabinPack/Locker" }))
                UnityEngine.Debug.LogWarning("[CabinPack] Native section rejected.");

            if (!SectionApi.RegisterTab(S, Owner, "Sleep", "Sleeping cabins", 10) ||
                !SectionApi.RegisterTabSection(S, Owner, "Sleep", "Beds", 10, null, "Beds",
                    new[] { "Objects/Furniture/BedSteel", "Objects/Furniture/BedWood" }) ||
                !SectionApi.RegisterTabSection(S, Owner, "Sleep", "Storage", 20, null, "Storage",
                    new[] { "Furniture/CabinPack/Locker" }))
                UnityEngine.Debug.LogWarning("[CabinPack] Check Sleeping cabins registrations.");

            if (!SectionApi.RegisterTab(S, Owner, "Kitchen", "Galley", 20) ||
                !SectionApi.RegisterTabSection(S, Owner, "Kitchen", "Storage", 10, null, "Storage",
                    new[] { "Furniture/CabinPack/Locker", "Objects/Devices/Fridge" }))
                UnityEngine.Debug.LogWarning("[CabinPack] Check Galley registrations.");
        }

        private void Clear()
        {
            SectionApi.UnregisterTabs(S, Owner);
            SectionApi.Unregister(S, Owner);
        }

        public override void OnDeactivate() => Clear();
        public override void Unload() => Clear();
    }
}
```

`Register` groups native buildings. `RegisterTab` creates a shortcut tab and `RegisterTabSection` populates it. Check each return value. A later failure can leave earlier registrations active. Use `UnregisterTabSection` or `UnregisterTab` for selective removal. The example clears all entries for its owner during teardown.

For shared tabs, the host calls `SetTabSharing` after creating its tab. The following helpers belong to two different mods. Use them as an alternative to the JSON host and contributor.

```csharp
using Game.Data;
using Game.Systems.ConstructionSections;

public static class HabitatExample
{
    // These methods represent independent consumers. Do not run together with the JSON demos.
    public static bool Host(GameState s) =>
        SectionApi.RegisterTab(s,"CSHabitat","Habitat","Habitat") &&
        SectionApi.SetTabSharing(s,"CSHabitat","Habitat",true) &&
        SectionApi.RegisterTabSection(s,"CSHabitat","Habitat","Beds",10,null,"Sleeping quarters",
            new[]{"Objects/Furniture/BedSteel","Objects/Furniture/BedWood"});

    public static RegistrationResult Contribute(GameState s) =>
        SectionApi.TryContributeTabSection(s,"CSWashroom","CSHabitat","Habitat","Facilities",
            30,null,"Washroom",new[]{"Objects/Devices/Shower","Objects/Devices/Toilet"});

    public static ContributionStatus Inspect(GameState s) =>
        SectionApi.GetContributionStatus(s,"CSWashroom","CSHabitat","Habitat","Facilities");

    public static bool Place(GameState s) =>
        SectionApi.RegisterTab(s,"CSWashroom","Supplies","Habitat supplies") &&
        SectionApi.RegisterTabSection(s,"CSWashroom","Supplies","Storage",10,null,"Storage",
            new[]{"Objects/Furniture/Cabinet"}) &&
        SectionApi.SetExternalTabPlacement(s,"CSWashroom","Supplies","CSHabitat","Habitat",false,"Furniture");

    public static bool RemoveOne(GameState s) =>
        SectionApi.UnregisterContribution(s,"CSWashroom","CSHabitat","Habitat","Facilities");
    public static void ContributorUnload(GameState s)
    {
        SectionApi.UnregisterContributions(s,"CSWashroom");
        SectionApi.UnregisterTabs(s,"CSWashroom");
    }
    public static void HostUnload(GameState s) => SectionApi.UnregisterTabs(s,"CSHabitat");
}
```

Check `GetContributionStatus` when troubleshooting. Remove contributions separately from owned tabs. For optional integration, isolate provider references in code loaded only after confirming the assembly is present. A direct call to `SectionApi.IsAvailable` requires that assembly to load. Check `SectionApi.Supports("SharedTabs")` before using sharing features on older versions.

## Verify the integration

1. Restart Stardeus after changing declarations. Confirm the owner mod loaded and inspect the diagnostics path announced in Player.log.
2. Test an unlocked building, a locked one, a collapsed heading and a user-hidden tab. Check the original category and ordinary search.
3. If an entry is missing, check filename case, schema, complete IDs, duplicate claims, host permission and research. C# registrations can override JSON defaults.
4. Compare a lone section with several visible sections. Close the lone section manually, search, then clear the search. Check that your choice survives. Fold and reopen a group with one child closed.
5. Check icons on selected and idle tabs. Reopen Construction several times and resize through tab overflow. Toggle counts and artwork, then check the heading text, click area and label spacing.
6. Load another colony without exiting. Confirm each registration appears once and the player’s saved layout survives. Test an optional integration with the provider absent too.
