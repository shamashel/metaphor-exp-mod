# Justified Difficulty Rewards (Reloaded II)

A **Reloaded II** remake of [Justified Difficulty Rewards](https://www.nexusmods.com/metaphorrefantazio/mods/99) for *Metaphor: ReFantazio*.

The Nexus upload is a standalone `MetaphorRewards.asi`. It needs an ASI loader (for example MetaphorFix’s `winmm.dll`) and does **not** load through Reloaded II. If you launch the game only through Reloaded—or MetaphorFix is installed as a Reloaded package without an ASI loader in the game folder—the `.asi` never runs. That is the usual reason it “does nothing.”

This project is a native Reloaded II mod that hooks the same gameplay idea through [Metaphor Modding Toolkit](https://github.com/RyoTune/MF.Toolkit) + SharedScans (no ASI loader required).

## Install (players)

1. Download **`Metaphor.DifficultyRewards-1.0.1.zip`** from the [latest release](https://github.com/shamashel/metaphor-exp-mod/releases/latest).
2. Open [Reloaded II](https://reloaded-project.github.io/Reloaded-II/) and make sure *Metaphor: ReFantazio* is added as `METAPHOR.exe`.
3. Click **Download Mods**, then drag the `.zip` onto the Reloaded window  
   (or extract the zip so you get a `Metaphor.DifficultyRewards` folder inside your Reloaded `Mods` directory).
4. Enable **Justified Difficulty Rewards**. Reloaded should pull these dependencies automatically:
   - Metaphor Modding Toolkit (`MF.Toolkit.Reloaded`)
   - SharedScans.Reloaded
   - Reloaded.Memory.SigScan.ReloadedII
   - reloaded.sharedlib.hooks
5. Launch the game **through Reloaded II** (not Steam alone).
6. Optional: right‑click the mod → **Configure Mod** to change multipliers. Turn on **Log Multiplied Rewards** if you want confirmation in the Reloaded console.

Manual Toolkit install if Reloaded cannot download it:

```text
r2:https://github.com/RyoTune/MF.Toolkit/releases/download/1.2.6/MF.Toolkit.Reloaded1.2.6.7z
```

Paste that into your browser address bar while Reloaded is installed.

**Do not** also run the old Nexus `.asi` at the same time, or rewards will stack.

## What it does

By default (matching the original Nexus description):

| Difficulty   | Multiplier |
|--------------|------------|
| Storyteller  | 1× (unchanged) |
| Easy         | 1× (unchanged) |
| Normal       | **2×** |
| Hard         | **3×** |
| Regicide     | 1× (unchanged; vanilla already boosts drops) |

Multiplied rewards:

- Character EXP
- Archetype EXP (aEXP)
- MAG
- Reeve (money)
- Item drop **quantity** when an item is granted during/after battle

For the later Nexus preset (Normal stays vanilla, Hard 2×), set **Normal Multiplier** to `1.0` and **Hard Multiplier** to `2.0` in Configure Mod.

## Requirements

- Steam PC version of Metaphor: ReFantazio
- Reloaded II
- Dependencies listed above (usually auto-installed)

## Build from source

```bash
dotnet build -c Release
./scripts/package.sh
```

Output:

- Mod folder: `bin/Mods/Metaphor.DifficultyRewards/`
- Installable package: `dist/Metaphor.DifficultyRewards-1.0.1.zip`

## Notes / differences from the ASI

- This mod scales rewards by hooking Metaphor script APIs that MF.Toolkit exposes (`AddMoney`, `AddMag`, `Exp_Add_*`, `AddBagItem`) when SharedScans broadcasts them at startup.
- **Combat only** (default) uses `SeqExistBattle` plus a short grace window so result-screen payouts still count, while shop/quest grants are left alone when possible.
- True **drop-rate** patching (chance to drop, not stack size) lived in native code the ASI patched with signatures. This Reloaded build multiplies **drop quantity** instead.

## License

Independent reimplementation for Reloaded II. Not affiliated with the Nexus ASI author; no assets were copied from that archive.
