# Changelog

## 1.1.0 - Darkness93_TTV build

Based on `CadeEvs/FrostyToolsuite` `v1.0.6.3` source, commit `e400dcb`.

### Added

- Multi-mod drag reordering in the Applied Mods list. Shift-click or Ctrl-click to
  select, then drag the selection; block order is preserved.
- Right-click move actions for a single mod: Move to Top, Move to Middle, Move to
  Bottom.
- `Select:` dropdown with Select all, Select top half, Select middle half, Select
  bottom half and Select none.
- `Made by Darkness93_TTV` toolbar button opening a branding window with Twitch link.
- `TwitchLink` toolbar button.
- Outcome signature (`mods.signature`) that lets a launch reuse existing ModData when
  a reorder cannot change the applied result.

### Changed

- `FrostyPack` gained `MoveModsToIndex`, the order-preserving block move used by both
  drag and drop and the single-mod actions.
- Assembly version bumped to `1.1.0.0`.

### Files

- `FrostyModManager/FrostyPack.cs`
- `FrostyModManager/Windows/MainWindow.xaml`
- `FrostyModManager/Windows/MainWindow.xaml.cs`
- `FrostyModManager/Windows/BrandingWindow.xaml` (new)
- `FrostyModManager/Windows/BrandingWindow.xaml.cs` (new)
- `FrostyModManager/FrostyModManager.csproj`
- `FrostyModManager/Properties/AssemblyInfo.cs`
- `FrostyModSupport/FrostyModExecutor.cs`
- `FrostyModSupport/ModOutcomeSignature.cs` (new)
- `FrostyModSupport/FrostyModSupport.csproj`
