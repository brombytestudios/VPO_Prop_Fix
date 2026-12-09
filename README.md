![PoV VPO Prop Fix](https://cdn.hexium.gg/upload/3520/images/3990ad286f98089c99d8b47e.png)

# PoV VPO Prop Fix

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

Small client fix for **ValheimPerformanceOptimizations (VPO) 2.3.0** together with **Path of Valheiman**: stops a NullReferenceException in VPO when PoV builds its treasure map props.

## The problem

VPO adds a `VPOBatchedPrefab` component to vanilla prefabs, with two lists that are copied along with the prefab. PoV builds its props from copies of such prefabs and removes components and renderers from them. The copied lists then point to destroyed objects, VPO's `FallbackToUnityRendering` throws at the first one, and the remaining renderers of the prop are never switched back on.

## What it does

- Removes destroyed entries from both lists right before VPO walks them (Harmony prefix on `FallbackToUnityRendering` and `ResumeIndirectRendering`).
- Acts only when VPO really switches the rendering path, and copies a list only if an entry is actually missing.
- VPO itself is not changed. Without VPO the mod does nothing.

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_VPO_Prop_Fix/`.

**Client only.** The server draws nothing.

## Configuration

None.

## Compatibility

- Made for VPO 2.3.0 and Path of Valheiman. PoV 7 is not on Hexium yet, so this package lists only VPO: install Path of Valheiman 7 yourself. PoV 6 is no longer supported; older versions listed PoV 6.0.16 as a dependency.
- In use in our players' setup with Path of Valheiman 7.0.2, 7.2.1 and 7.3.0 and, since 2026-12-09 (our Version 3.0.0), with **7.5.1**; under 7.0.2 a player's log showed no VPO errors. Before the switch to 7.5.1, a free test under 7.5.1 with one player (about 17 minutes) loaded 101 plugins on the client, none failed, and the log had no error lines from this mod. The mod does not call into PoV's code (read from the IL).
- 1.0.1 is the same code as 1.0.0; only the version number changed (compared in the IL). Everything above was run with 1.0.0.

## Credits

- [ValheimPerformanceOptimizations](https://valheim.hexium.gg/mods/ontrigger/ValheimPerformanceOptimizations) by ontrigger and [Path of Valheiman](https://valheim.hexium.gg/mods/treextr/PathOfValheiman) by treextr. This is an **unofficial fix**, not affiliated with or endorsed by either author. It ships none of their code and hooks into them at runtime.
- Icon rendered with the author's own tools.

## Download

Releases are on Hexium: https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_VPO_Prop_Fix

## Building

C# 5, compiled with `csc` from .NET Framework 4 by the `Build-*.ps1` script in this repository. The script expects a
local Valheim dedicated server with BepInEx (and Path of Valheiman where needed) in a `server` folder next to the
`Tools` folder this project came from; adjust the paths to build elsewhere. Offline tests, where present, are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or
redistribute it. See `LICENSE`.
