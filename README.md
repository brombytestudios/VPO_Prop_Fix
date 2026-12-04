# VPO Prop Fix

Client fix for a NullReferenceException in ValheimPerformanceOptimizations (VPO 2.3.0) that appears when Path of Valheiman builds its treasure map props.

## Features

- VPO adds a `VPOBatchedPrefab` component to vanilla prefabs, with two public lists (`instances` and `toggledRenderers`) that are copied along with the prefab.
- Path of Valheiman builds props from copies of such prefabs and removes components, renderers and LOD groups with `DestroyImmediate`. The copied lists then point to destroyed objects, and VPO's `FallbackToUnityRendering` throws at the first destroyed entry.
- A Harmony prefix on `FallbackToUnityRendering` and `ResumeIndirectRendering` removes destroyed entries from both lists before VPO walks them.
- It acts only when VPO really switches rendering path, and copies a list only if an entry is actually missing.
- VPO itself is not modified. Without VPO the plugin does nothing.

## Requirements

- Valheim with BepInEx.
- ValheimPerformanceOptimizations (VPO) 2.3.0 (soft dependency, patched at runtime).
- Path of Valheiman, whose props trigger the problem.

Unofficial add-on for Path of Valheiman by treextr, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime. VPO is a separate mod; this plugin ships none of its code and is not affiliated with or endorsed by its author.

## Installation

Put the DLL into `BepInEx/plugins/VPO_Prop_Fix/`.

Client only. The server does not draw anything.

## Configuration

None.

## Building

C# 5, compiled with `csc` from .NET Framework 4 via `Build-VpoPropFix.ps1`. The script expects a local Valheim dedicated server with BepInEx next to the Tools folder; adjust the paths to build elsewhere.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or redistribute it.
