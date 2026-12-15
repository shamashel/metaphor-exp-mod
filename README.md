# Justified Difficulty Rewards (Reloaded II)

A **Reloaded II** remake of [Justified Difficulty Rewards](https://www.nexusmods.com/metaphorrefantazio/mods/99) for *Metaphor: ReFantazio*.

The Nexus upload is a tiny `MetaphorRewards.asi` that patches **fixed RVAs** inside `METAPHOR.exe`. On updated/Denuvo Steam builds those addresses do not match, so the ASI never applies (and often never even loads under Reloaded). This mod finds the same logic via a relocatable signature.

## Install

1. Download **`Metaphor.DifficultyRewards-1.1.3.zip`** from the [latest release](https://github.com/shamashel/metaphor-exp-mod/releases/latest).
2. Reloaded II → Metaphor (`METAPHOR.exe`) → **Download Mods** → drag the `.zip` in (replace older versions).
3. Enable **Justified Difficulty Rewards** + dependencies (Toolkit, SharedScans, SigScan, Hooks).
4. Launch through Reloaded II.

## Defaults

| Difficulty | EXP / A-EXP / MAG / Reeve | Drop rate |
|------------|---------------------------|-----------|
| Normal | **2×** | **2×** |
| Hard | **3×** | **3×** |
| Regicide | 1× | **3×** (ASI behavior) |
| Storyteller / Easy | 1× | 1× |

Undead Grius on Hard should be ~**750 EXP** (vanilla 250).

## Logs

Enable **Show Console** in Reloaded. Look for:

- `ASI layout matched` / `ASI-style hooks active` — full EXP path working
- `ASI layout mismatch` / `ASI layout not found` — fallback Money/MAG only
- `Reward x3: 250 -> 750` — confirms Hard EXP

Log folder: `%appdata%\Reloaded-Mod-Loader-II\Logs`

## Build

```bash
dotnet build -c Release
./scripts/package.sh
```

## Changelog

- **1.1.3** — Port MetaphorRewards.asi patch sites (Regicide drop sig + relative reward epilogues).
- **1.1.2** — Crash fix: disabled false-positive CE Character EXP AOB.
- **1.1.1 / 1.1.0** — Earlier CE AOB attempts.
- **1.0.x** — Script wrappers only (missed combat).

## License

Independent Reloaded II reimplementation. Not affiliated with the Nexus ASI author.
