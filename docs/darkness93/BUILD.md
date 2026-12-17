# Building and testing

## Requirements

- Windows 10 or 11, 64-bit.
- Visual Studio 2022 (or 2019) with the **.NET desktop development** workload.
- **.NET Framework 4.8** targeting pack and developer pack.
- NuGet restore access on first build.
- The Battlefront II install you already mod with, for the runtime test.

## Build

There is an optional helper, `build.ps1`, that applies the patch and calls MSBuild
via `vswhere`. It is untested on your machine and assumes the standard Visual Studio
2022 layout, so the manual steps below are the authoritative path if it errors.

```powershell
.\build.ps1 -SourceDir C:\src\FrostyToolsuite
```

Manual steps:

1. Clone or download `CadeEvs/FrostyToolsuite` and check out commit `e400dcb`
   (the `v1.0.6.3` source).
2. Apply `patches/frostymm-1.1.1.patch`, or copy the files from `src/` over the same
   paths.
3. Open `FrostyEditor/FrostyEditor.sln`. `FrostyModManager` and `FrostyModSupport`
   are both in this solution; you need both to build.
4. Set the solution configuration to **Release - Final** and platform **x64**.
5. Build the solution. If the XAML designer complains, build the whole solution
   rather than a single project, because the custom controls come from
   `FrostyControls`.
6. Output lands in `FrostyModManager/bin/Release/Final/`. The manager needs its usual
   companion DLLs and folders next to the executable, so copy the built files into a
   copy of your existing working Frosty Mod Manager folder rather than running from
   `bin` directly.

## Build with GitHub Actions (no local Visual Studio)

WPF and .NET Framework 4.8 need Windows, so the workflow in
`.github/workflows/build-frostymm.yml` runs on a `windows-2022` runner. It uses the
`Release - Final|x64` configuration, the project's own release configuration, and
outputs to `FrostyModManager\bin\Release\Final`.

Setup:

1. Put the workflow at `.github/workflows/build-frostymm.yml` in your repository.
2. Commit the Frosty source with the patch applied, so `FrostyModManager` sits at the
   repo root. If instead your repo only holds `patches/frostymm-1.1.1.patch`, the
   workflow clones upstream `e400dcb` itself and applies the patch, so both layouts
   work.
3. Push to `main`, open a pull request, or run it manually from the Actions tab.

When it finishes, download `FrostyMM-1.1.0-windows-x64` from the run's summary page.
The log prints the built file version; if it warns that the version is not `1.1.0.x`,
the patch was not applied before the build.

The runner has the v143 C++ toolset that `FrostyHash` uses for this configuration and
the .NET Framework 4.8 targeting pack, so no extra setup steps are needed. First runs
take a few minutes because the C++/CLI project compiles from scratch.

## Smoke test checklist

Run these in order. If any fails, stop and check the corresponding file in `src/`.

1. **Launch the manager.** The title bar should read `Frosty Mod Manager - 1.1.0.0
   (Star Wars Battlefront II)`. If it still says 1.0.6.3, the assembly version edit
   did not apply.
2. **Branding.** `Made by Darkness93_TTV` opens the window with your text and a
   working Twitch hyperlink. `TwitchLink` opens the channel in the default browser.
3. **Selection dropdown.** With several mods applied, try each option. Check that
   *Select top half* highlights the first half, *Select middle half* the middle 50%,
   *Select bottom half* the last half, and *Select none* clears the selection.
4. **Shift-select and drag.** Click a mod, shift-click another to select the range,
   then drag the block. Confirm the block moves together and keeps its order.
5. **Single-mod move.** Right-click a mod and use each of the three move options.
   Confirm the right-clicked mod, not a previously selected one, is the one that
   moves.
6. **Checkbox still works.** Click an enable checkbox; it must toggle without
   starting a drag.
7. **Normal apply still works.** Change the mod list in a way that really changes the
   data (add a mod or reorder two that clearly conflict), launch, and confirm the game
   loads with the expected mods. Watch `FrostyModManager.log` for
   `Applied Mods in ...`.
8. **Fast path.** Launch once so `ModData\<Pack>\Patch\mods.signature` is written.
   Then move a mod past mods it does not conflict with, launch again, and look for
   `Mod outcome unchanged - reusing existing ModData` in the log. Time both launches.
9. **Safety check.** Reorder two mods that definitely touch the same asset. The log
   must show a normal `Applied Mods` rebuild, not the reuse message.

## If something breaks

- XAML parse errors at startup usually mean a missing `x:Name` or a handler that is
  not in the code-behind. Every handler name in `MainWindow.xaml` exists in
  `MainWindow.xaml.cs`.
- A build error about `BrandingWindow` means the `.csproj` edit did not apply; the
  `Page` and `Compile` entries must both be present.
- A build error about `ModOutcomeSignature` means the `FrostyModSupport.csproj` edit
  did not apply.
- To disable the fast path without rebuilding, delete `mods.signature` next to
  `mods.json`; the manager then always rebuilds, exactly like upstream.
