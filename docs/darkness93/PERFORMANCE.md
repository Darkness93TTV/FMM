# Faster re-apply (removed)

An experimental fast path that reused existing ModData after a mod reorder was
removed because it broke launching Battlefront II with mods. Launching now behaves
exactly like upstream: any change to the mod list rebuilds ModData.

## Safe speed-ups included (from Zeqablade's 1.0.6.5 FrostyModSupport.dll)

- One manifest scan per launch, reused for the `mods.json` write.
- The scan reads only mod details (no icon or screenshot decoding) and runs in
  parallel across all logical cores, results kept in list order.
- The rebuild also loads its mod list in parallel without decoding images.
- During a rebuild the worker pool starts at one thread per logical core and the GC
  uses sustained-low-latency mode. Both scale with the machine.
