# Frosty Mod Manager 1.1.1 - Darkness93_TTV build

Source changes that add the requested UI features and a second-generation load
speed improvement on top of the `v1.0.6.3` upstream source (`CadeEvs/FrostyToolsuite`,
commit `e400dcb`).

## Status: read this first

These are complete, reviewable source changes, **not a compiled build**. WPF and
.NET Framework 4.8 only build on Windows, and this workspace runs Linux, so I could
not compile the projects or run the manager against Battlefront II. Nothing here has
been executed. Treat the first build as a smoke test and follow the checklist in
`docs/BUILD.md` before you publish anything.

Everything is derived from the public upstream source, so the diff applies cleanly
and every change is auditable.

## What is included

| Path | Purpose |
| --- | --- |
| `patches/frostymm-1.1.1.patch` | One git patch against upstream `e400dcb` |
| `src/` | The same modified files, full contents, for drop-in replacement |
| `docs/FEATURES.md` | Exact behaviour of each new UI feature |
| `docs/PERFORMANCE.md` | How the faster mod re-apply works, and its limits |
| `docs/BUILD.md` | Step-by-step Windows build and test checklist |
| `CHANGELOG.md` | Change list |

## The five requests

1. **Multi-mod move on the right-hand list.** Shift-click a range (or Ctrl-click
   individual mods), then drag the selection up or down. The whole block moves and
   keeps its internal order. Dragging from the enable checkbox is ignored so you can
   still toggle mods.
2. **Single-mod instant move.** Right-click a mod for *Move to Top*, *Move to Middle*
   and *Move to Bottom*. This works on the mod under the cursor, not just the current
   selection.
3. **Faster re-apply after a change.** A new outcome signature proves when a reorder
   cannot change the applied game data, and skips the rebuild entirely in that case.
   Details and honest limits are in `docs/PERFORMANCE.md`.
4. **Quick selection dropdown.** A `Select:` box with *Select all*, *Select top half*,
   *Select middle half*, *Select bottom half* and *Select none*. Built for bisecting a
   broken mod list.
5. **Branding.** A `Made by Darkness93_TTV` button opens a window with your text and a
   Twitch link, and a `TwitchLink` button opens `https://www.twitch.tv/Darkness93_TTV`.

## Applying the change

Preferred: apply the patch to a clean checkout of `CadeEvs/FrostyToolsuite` at
`e400dcb`.

```bash
git checkout e400dcb
git apply patches/frostymm-1.1.1.patch
```

Or copy each file from `src/` over the same relative path in your checkout. The two
`.csproj` files are included because both new source files must be registered with
the old-style project format.

Then build with Visual Studio on Windows, or let GitHub build it for you: the included
workflow at `.github/workflows/build-frostymm.yml` compiles on a Windows runner and
uploads a download-ready zip. Both routes are covered in `docs/BUILD.md`.

## Two design decisions worth knowing

- **"Top / middle / bottom half"** are 50% windows: the first half, the middle 50%
  (from 25% to 75%), and the last half. They overlap on purpose, which is what makes
  them useful for narrowing down a bad mod. The alternative reading, three equal
  thirds, would leave gaps and cannot cover a list in two passes.
- **Move to Top/Middle/Bottom always means visual position** in the list, regardless
  of whether Load Order is set to `List` or `Priority`. The existing up/down arrow
  behaviour, which flips with the load order mode, is untouched.

## Attribution

Per your instruction, the in-app branding window states that this build was compiled
off the back of the Zeqablade commit and credits the ideas to you. The code itself is
derived from the upstream Frosty Toolsuite source, which is licensed under the terms
in that repository; keep its licence and credits intact when you publish.
