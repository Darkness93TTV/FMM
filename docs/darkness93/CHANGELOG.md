# Changelog

## 1.1.1

### Fixed

- Launch crash with `XamlParseException: Set connectionId threw an exception` once
  mods were applied. The move-to-top/middle/bottom context menu was defined inside a
  `Style` `Setter.Value`, which triggers a WPF XAML code-generator bug that casts the
  `MenuItem` to the wrong type. The menu now lives on the list itself and only opens
  when the cursor is over a mod. Thanks to a clear crash report from the first 1.1.0
  build.

## 1.1.0 - Darkness93_TTV build

Based on `CadeEvs/FrostyToolsuite` `v1.0.6.3` source, commit `e400dcb`.

### Fixed

- Launching Battlefront II after reordering mods crashed. Cause: the experimental
  "reuse existing ModData" fast path, which skipped the rebuild after a reorder.
  It has been removed, so `FrostyModSupport` is identical to upstream and a
  changed mod order always rebuilds ModData.
- The old `Select:` dropdown duplicated shift-click; replaced by `Enabled:` / `Disabled:`.

### Added

- Multi-mod drag reordering in the Applied Mods list. Shift-click or Ctrl-click to
  select, then drag the selection; block order is preserved.
- Right-click move actions for a single mod: Move to Top, Move to Middle, Move to
  Bottom.
- `Enabled:` and `Disabled:` dropdowns (All, Top Half, Middle Half, Bottom Half, None)
  that tick or untick the enable checkboxes for that part of the list.
- `Made by Darkness93_TTV` toolbar button opening a branding window with Twitch link.
- `TwitchLink` toolbar button.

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
