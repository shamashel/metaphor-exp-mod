# Justified Difficulty Rewards (Reloaded II)

A **Reloaded II** remake of [Justified Difficulty Rewards](https://www.nexusmods.com/metaphorrefantazio/mods/99) for *Metaphor: ReFantazio*.

## Install

1. Download **`Metaphor.DifficultyRewards-1.1.2.zip`** from the [latest release](https://github.com/shamashel/metaphor-exp-mod/releases/latest).
2. Reloaded II → Metaphor (`METAPHOR.exe`) → **Download Mods** → drag the `.zip` in (replace older versions).
3. Enable **Justified Difficulty Rewards** + dependencies (Toolkit, SharedScans, SigScan, Hooks).
4. Launch through Reloaded II.

## Defaults

| Difficulty | Multiplier |
|------------|------------|
| Normal | **2×** |
| Hard | **3×** |
| Others | 1× |

**Money (Reeve) and MAG** use unique native AOBs and are on by default.

**Character / archetype EXP** native CE AOBs are **off by default**. On the Denuvo Steam build those short prologues matched a mid-combat sync function (huge/negative values every turn). Doubling them corrupted state and crashed on attack. Script `Exp_Add_*` hooks stay on for quests/events; combat EXP still needs a better signature (or the original ASI).

## Logs (if something breaks)

1. In Reloaded’s main screen, enable **Show Console**.
2. Launch the game, reproduce the issue.
3. Open:

```text
%appdata%\Reloaded-Mod-Loader-II\Logs
```

4. Send the newest `YYYY-MM-DD HH.MM.SS ~ METAPHOR.txt`.

Useful lines: `Hooked Money gain`, `Money x3:`, `Script.Exp_Add`, or `hook FAILED`.

If you still have **`MetaphorRewards.asi`** (and its `.log`), send those too — that is the fastest path to a correct combat EXP signature.

## Build

```bash
dotnet build -c Release
./scripts/package.sh
```

## Changelog

- **1.1.2** — Crash fix: disable native EXP AOBs by default; Money/MAG on; reject misaligned hits; optional strict EXP window; script hooks for diagnostics.
- **1.1.1** — Remove battle-start hook that crashed on attack; EXP uses safer asm hooks; money/MAG optional.
- **1.1.0** — Native AOBs (script hooks never saw battle EXP).
- **1.0.x** — Broken for combat (wrong APIs).

## License

Independent Reloaded II reimplementation. Not affiliated with the Nexus ASI author.
