# Justified Difficulty Rewards (Reloaded II)

A **Reloaded II** remake of [Justified Difficulty Rewards](https://www.nexusmods.com/metaphorrefantazio/mods/99) for *Metaphor: ReFantazio*.

The Nexus upload is a standalone `MetaphorRewards.asi`. It needs an ASI loader and does **not** load through Reloaded II.

This mod hooks the **native** character EXP, archetype EXP, money, and MAG gain paths (same AOBs used by public Cheat Engine trainers), then scales them by difficulty.

## Install

1. Download **`Metaphor.DifficultyRewards-1.1.0.zip`** from the [latest release](https://github.com/shamashel/metaphor-exp-mod/releases/latest).
2. Open Reloaded II with *Metaphor: ReFantazio* (`METAPHOR.exe`) added.
3. **Download Mods** → drag the `.zip` onto the window (replace any older version of this mod).
4. Enable **Justified Difficulty Rewards** and dependencies:
   - Metaphor Modding Toolkit (`MF.Toolkit.Reloaded`)
   - SharedScans.Reloaded
   - Reloaded.Memory.SigScan.ReloadedII
   - reloaded.sharedlib.hooks
5. Launch **through Reloaded II**.

Manual Toolkit install if needed:

```text
r2:https://github.com/RyoTune/MF.Toolkit/releases/download/1.2.6/MF.Toolkit.Reloaded1.2.6.7z
```

## Defaults

| Difficulty   | Multiplier |
|--------------|------------|
| Storyteller  | 1× |
| Easy         | 1× |
| Normal       | **2×** |
| Hard         | **3×** |
| Regicide     | 1× |

So Undead Grius on Hard should show about **750 EXP** (vanilla is 250), not 250.

## Verify it loaded

In the Reloaded console you should see lines like:

- `Hooked Character EXP @ …`
- `Hooked Archetype EXP @ …`
- `Hooked Money gain @ …`
- `Hooked MAG gain @ …`
- `All native reward hooks active.`

With **Log Multiplied Rewards** on (default), a fight payout logs `CharacterEXP x3: 250 -> 750`.

## Configure

Reloaded → select the mod → **Configure Mod**:

- Per-difficulty multipliers
- Toggle EXP / aEXP / MAG / money
- **Combat Rewards Only** (off by default; when on, tries to limit scaling to battle using the battle flag + grace period)

## Build

```bash
dotnet build -c Release
./scripts/package.sh
```

## Notes

- v1.0.x hooked Metaphor *script* APIs (`Exp_Add_*`, `AddMoney`). Those are not used for normal battle payouts, so Grius stayed at 250 EXP. **v1.1.0+ uses native AOBs.**
- Item **drop rate** (chance) is still not patched; only EXP / aEXP / MAG / Reeve for now.
- Do not run the Nexus `.asi` at the same time.

## License

Independent Reloaded II reimplementation. Not affiliated with the Nexus ASI author.
