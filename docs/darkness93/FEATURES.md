# Feature behaviour

All of this lives in the **Applied Mods** tab (the right-hand list) plus two toolbar
buttons. The available-mods side is unchanged.

## Multi-mod drag reordering

- Select mods the usual WPF way: click, then **Shift+click** for a range or
  **Ctrl+click** to add and remove individual mods. `SelectionMode` was already
  `Extended`, so this needed no change.
- Press and hold on any selected mod, move past the system drag threshold, and drag.
  All selected mods travel together.
- Drop between two mods: the block is inserted at the drop point. Drop above the
  first item to send it to the top, below the last to send it to the bottom.
- The block keeps its internal order, so dragging mods 3, 4 and 5 as a group leaves
  them in the order 3, 4, 5 at the new position.
- Dragging a mod that is not selected does nothing, which prevents accidental moves
  when you meant to click.
- Pressing on the enable checkbox never starts a drag, so toggling stays reliable.

The arithmetic that makes block moves correct is in `FrostyPack.MoveModsToIndex`.
It removes the block first, then compensates the insertion index for every moved mod
that was above the drop point. Without that compensation, dragging a selection
downward lands one slot short.

## Single-mod instant move

Right-click any applied mod for:

- **Move to Top**
- **Move to Middle** - centre of the list, `count / 2`
- **Move to Bottom**

The right-click selects the mod under the cursor first, so the action always targets
what you clicked rather than a stale selection. Position is visual: Top is the first
row in the list even when Load Order is set to `Priority`.

## Selection dropdown

The `Select:` combo next to the remove button applies a selection and then resets
itself, so the same option can be picked again immediately.

| Option | Selects (0-based, `n` = number of applied mods) |
| --- | --- |
| Select all | `0` to `n-1` |
| Select top half | `0` to `ceil(n/2)-1` |
| Select middle half | `n/4` to `3n/4-1` |
| Select bottom half | `n/2` to `n-1` |
| Select none | nothing |

The three window options overlap deliberately. To bisect a broken list: select and
disable the top half, launch; if the problem is gone it is in that half, otherwise
re-enable and try the bottom half. The middle half helps when the fault sits across
the boundary of the other two.

## Branding

Two buttons at the top right of the toolbar:

- `Made by Darkness93_TTV` opens a modal window with your paragraph and a hyperlink
  to the channel.
- `TwitchLink` opens `https://www.twitch.tv/Darkness93_TTV` in the default browser.

Both use the existing Frosty window chrome (`FrostyWindow`) so they match the rest of
the manager. The window is `Windows/BrandingWindow.xaml` with a small code-behind for
the hyperlink, and it is registered in `FrostyModManager.csproj`.

## Version

`AssemblyInfo.cs` is bumped from `1.0.6.3` to `1.1.0.0`, which is what the title bar
and About window display. Change it if you prefer a different release number; nothing
else depends on the value.
