# Justified Difficulty Rewards (Reloaded II)

Reloaded II mod for *Metaphor: ReFantazio* that applies the same hooks as the working Cheat Engine table, without needing Cheat Engine at runtime.

Default: **3×** Character EXP, Archetype EXP, money gains, MAG gains, royal virtue gains, and attribute point gains. Losses are left alone.

## Install

1. Download **`Metaphor.DifficultyRewards-1.2.0.zip`** from the [latest release](https://github.com/shamashel/metaphor-exp-mod/releases/latest).
2. Reloaded II → Metaphor (`METAPHOR.exe`) → **Download Mods** → drag the `.zip` in (replace older versions).
3. Enable **Justified Difficulty Rewards**, Reloaded.Hooks, and SigScan if Reloaded asks.
4. Turn **off** the Cheat Engine table while this mod is enabled, or the same sites get patched twice.
5. Launch through Reloaded II.

Change the multiplier in **Configure Mod** if you want something other than 3×.

## Logs

Enable **Show Console** in Reloaded. Look for `Hooked Character EXP`, `Hooked Money add`, `Hooked Royal Virtue`, `Hooked Attribute store`.

Log folder: `%appdata%\Reloaded-Mod-Loader-II\Logs`

## Build

```bash
dotnet build -c Release
./scripts/package.sh
```

## Changelog

- **1.2.0** — Switch to the CE table AOBs with in-process FPU multiply. Flat 3× on EXP, aEXP, money, MAG, virtues, and attribute points.
- **1.1.3** — ASI fixed-layout port (missed updated Steam/Denuvo builds).
- **1.1.2** — Crash fix after a bad EXP hook.
- **1.0.x** — Script wrappers only (missed combat).

## License

Independent Reloaded II reimplementation. Not affiliated with the Nexus ASI author or the CE table authors.
