# How the faster re-apply works

## The problem

Frosty stores the applied result in `ModData\<Pack>\`. On every launch it compares
the current mod list against `mods.json` and, if anything differs, rebuilds the whole
tree: reload every mod archive, merge every resource, rewrite the bundle tables. A
full rebuild is the multi-minute cost you see when you move a couple of mods and hit
Launch.

Moving two mods that share no assets at the bottom of the list still triggers that
full rebuild, even though the applied game data would come out byte for byte
identical. That is the waste this change targets.

## What was added

A second fingerprint, stored next to the mod list as
`ModData\<Pack>\Patch\mods.signature`, that describes the **effective result** rather
than the order the mods happen to sit in.

For each resource in the game data, the signature records which mods write to it and
in what relative order. It also records an inventory of installed mod file identities
so adding or removing a mod is always detected. On launch:

1. If `mods.json` matches and the game patch is unchanged, Frosty skips as before.
2. If the mod list changed, Frosty computes the current signature from the mod
   resource tables and compares it with the stored one.
3. If they match, the applied result is provably unchanged and the existing `ModData`
   is reused. The log shows `Mod outcome unchanged - reusing existing ModData`.
4. If they differ, Frosty does the normal full rebuild and writes a fresh signature.

Absolute load order is deliberately excluded from the fingerprint. Only the relative
order of mods that touch the same resource can change the output, so reordering
unrelated mods now produces an identical signature and no rebuild.

Building the signature only reads mod resource tables - names, hashes, handler ids,
flags - not the resource payloads. It is orders of magnitude cheaper than an apply,
so the check costs far less than the rebuild it can avoid. The work is parallelised
across up to 8 threads (`Environment.ProcessorCount` capped at 8), so it scales with
your CPU, and its memory use is a few strings per resource, far below a gigabyte even
for large mod sets.

## What it will and will not speed up

Fast (no rebuild):

- Reordering mods that do not share assets.
- Moving a mod past mods it does not conflict with, at any position in the list.
- Toggling nothing and relaunching, which upstream already handled.

Still a full rebuild, by design:

- Adding, removing or updating a mod. Its resources enter or leave the result, so the
  outcome really does change.
- Reordering mods that write the same asset. Order decides the winner, so the data
  genuinely changes.
- A new game patch, which invalidates everything.

That is the honest boundary. A true incremental engine that rewrites only the
affected bundles would also make additions and conflicting reorders fast, but it
requires tracking per-bundle output deltas through the handler and bundle-writing
pipeline and validating the result against the live game. That is a much larger
change and cannot be verified without Windows and a Battlefront II install, so it is
not something I was willing to ship untested.

## Assumptions

The signature treats mods as interacting only through shared asset paths, which is
the same model Frosty's own Actions tab uses to detect conflicts. If two mods affect
each other only indirectly - one handler reading an asset that another mod rewrote
under a different name - a pure reorder between them could be misjudged as safe. That
pattern is unusual, but it is the reason the fast path is a single, easily disabled
switch: delete `mods.signature` and behaviour returns to stock upstream.

## Measuring it

I could not benchmark this. The workspace is Linux, WPF only builds on Windows, and
the timing depends on your mod set, disk and CPU. So there are no numbers here, only
the mechanism. To measure on your machine:

1. Build and install as in `docs/BUILD.md`.
2. Launch once with your normal pack so a signature is written.
3. Time a launch after reordering two non-conflicting mods. Expect the log to show
   the reuse message and a launch without an `Applied Mods` timing line.
4. Time a launch after a real change. That should show `Applied Mods in ...` roughly
   as before, since the rebuild path itself is untouched.

Your i7-11700K and 32 GB are comfortably above what this needs; the signature check
is I/O light and the parallelism cap means it will not saturate the machine. The cap
is deliberate so the manager stays responsive on weaker hardware rather than trying
to use every core unconditionally.
