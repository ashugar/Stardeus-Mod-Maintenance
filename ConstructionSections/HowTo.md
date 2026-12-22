# Integrating with Construction Sections 1.1.0

Automatic grouping needs no code. Leave buildings in their usual construction categories. Choose JSON for fixed layouts or C# when your layout depends on runtime state. Use one registration path for each feature.

## Set up your mod

For a required integration, append `ConstructionSections` to the existing `Dependencies` array in your own `ModInfo.json`. Preserve other dependencies. A mod with no other requirements would use this fragment.

```json
{ "Dependencies": ["ConstructionSections"] }
```

Enable the framework, Construction Sections and your mod. Use your manifest’s stable mod ID as the owner. Labels may be translated or renamed. Keep IDs stable so player preferences still match.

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

Reference the installed `Libraries/ConstructionSections.dll` from the consumer project alongside your usual Stardeus references. Set the MSBuild property `ConstructionSectionsRoot` to the provider folder on your build machine.

```xml
<ItemGroup>
  <Reference Include="ConstructionSections">
    <HintPath>$(ConstructionSectionsRoot)/Libraries/ConstructionSections.dll</HintPath>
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
4. Load another colony without exiting. Confirm each registration appears once and the player’s saved layout survives. Test an optional integration with the provider absent too.
