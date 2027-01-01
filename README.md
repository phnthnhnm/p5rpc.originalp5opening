# Original P5 Opening

Restores the original Persona 5 presentation in Persona 5 Royal: Phantom plays on the title screen instead of Royal Days, and the opening movie is Wake Up, Get Up, Get Out There instead of Colours Flying High.

Both changes are applied in memory at runtime; no game files are replaced.

Based on [Phantom Over Royal Days](https://github.com/Secre-C/p5rpc.bgm.phantomoverroyaldays) by SecreC.

[GameBanana page](https://gamebanana.com/mods/768266)

## Install

1. Install [Reloaded II](https://reloaded-project.github.io/Reloaded-II/).
2. Copy this folder (or extract a release archive) into `Reloaded II\Mods`.
3. Enable **Original P5 Opening** and launch the game.

`Reloaded.Memory.SigScan.ReloadedII` is required and is normally installed automatically by Reloaded II.

## Configuration

**Title Screen BGM Cue** defaults to `101` (`0x65`, Phantom). `901` (`0x385`) is Royal Days. Changes take effect immediately.

The opening movie is redirected from movie ID 50 (`MOV050.USM`) to movie ID 0 (`MOV000.USM`) on P5R 1.04, preserving the original mode value.

## Build

```powershell
dotnet build -c Release
```

With `RELOADEDIIMODS` set, the build installs directly into your mods folder; otherwise it goes to `bin\Release\mod`.

## Credits

Original Phantom Over Royal Days mod by [SecreC](https://github.com/Secre-C). Runtime implementations and combined maintenance for P5R 1.04.
