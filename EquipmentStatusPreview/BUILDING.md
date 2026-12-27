# Building Equipment Status Preview

Copy the mod folder to a separate development directory before building. Use the .NET 10 SDK, PowerShell 7 and the .NET Framework 4.8.1 targeting pack. Each target needs its own Stardeus managed assemblies. Run these commands from this directory with the two environment variables pointing to the respective Stardeus_Data/Managed directories.

```powershell
dotnet build mod.csproj -c Release -p:Branch=0.15 "-p:StardeusManagedPath=$env:STARDEUS_MANAGED_015" -p:BaseIntermediateOutputPath=obj/0.15/
dotnet build mod.csproj -c Release -p:Branch=1.0 "-p:StardeusManagedPath=$env:STARDEUS_MANAGED_100" -p:BaseIntermediateOutputPath=obj/1.0/
```

Keep both versioned Libraries folders in one package with the root manifest, cover, Workshop ID, README and changelog. Include this guide, mod.csproj and the three C# files in Code. Exclude build intermediates, game assemblies and private files. The project maps source paths in embedded symbols to a neutral location when built standalone with these commands.

For each branch, hover over an equipped item, a replacement, a mixed-quality stack and an expanded color choice. Check empty slots, armor, cooldowns, lost bonuses, cancellation and equip orders. Switch wearers and reopen the picker after a reload to check tooltip cleanup.
