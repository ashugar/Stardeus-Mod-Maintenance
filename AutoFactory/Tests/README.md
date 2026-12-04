# Goal viewport geometry regression checks

Run with .NET 10:

```powershell
dotnet run --project AutoFactory/Tests/GoalViewportRange.csproj -c Release
```

The harness compiles the actual production `GoalViewportRange` helper. An independent linear intersection oracle checks exact boundaries, partially visible rows, header gaps, empty/short lists, changing viewport positions/heights, and randomized catalogs. A 100,000-product case verifies that the active row range stays bounded by a 620-pixel viewport.

These checks validate range geometry only. They do not run Unity layout, pooled controls, input focus, gamepad text input, gameplay or FPS. Those remain separate runtime acceptance checks.
