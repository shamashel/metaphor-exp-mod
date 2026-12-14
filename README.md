# Justified Difficulty Rewards (Reloaded II)

A **Reloaded II** remake of [Justified Difficulty Rewards](https://www.nexusmods.com/metaphorrefantazio/mods/99) for *Metaphor: ReFantazio*.

## Install

1. Download **`Metaphor.DifficultyRewards-1.1.1.zip`** from the [latest release](https://github.com/shamashel/metaphor-exp-mod/releases/latest).
2. Reloaded II → Metaphor (`METAPHOR.exe`) → **Download Mods** → drag the `.zip` in (replace older versions).
3. Enable **Justified Difficulty Rewards** + dependencies (Toolkit, SharedScans, SigScan, Hooks).
4. Launch through Reloaded II.

## Defaults

| Difficulty | Multiplier |
|------------|------------|
| Normal | **2×** character + archetype EXP |
| Hard | **3×** character + archetype EXP |
| Others | 1× |

Undead Grius on Hard should be ~**750 EXP** (vanilla 250).

Money/MAG native hooks are **off by default** (they crashed some setups when combat started). Turn on **Hook Money and MAG** in Configure Mod only if you want to experiment.

## Logs (if something breaks)

1. In Reloaded’s main screen, enable **Show Console**.
2. Launch the game, reproduce the issue.
3. Open this folder in Explorer:

```text
%appdata%\Reloaded-Mod-Loader-II\Logs
```

4. Send the newest file named like `YYYY-MM-DD HH.MM.SS ~ METAPHOR.txt`.

Useful lines to look for: `Hooked Character EXP`, `CharacterEXP x3:`, or any `hook FAILED`.

## Build

```bash
dotnet build -c Release
./scripts/package.sh
```

## Changelog

- **1.1.1** — Remove battle-start hook that crashed on attack; EXP uses safer asm hooks; money/MAG optional.
- **1.1.0** — Native AOBs (script hooks never saw battle EXP).
- **1.0.x** — Broken for combat (wrong APIs).

## License

Independent Reloaded II reimplementation. Not affiliated with the Nexus ASI author.
