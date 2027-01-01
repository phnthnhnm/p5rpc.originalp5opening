# Phantom Over Royal Days Redux

Replaces "Royal Days" with "Phantom" on the Persona 5 Royal title screen. Supports P5R 1.03 and 1.04.

Based on [Phantom Over Royal Days](https://github.com/Secre-C/p5rpc.bgm.phantomoverroyaldays) by SecreC.

[GameBanana page](https://gamebanana.com/mods/768266)

## Install

1. Install [Reloaded II](https://reloaded-project.github.io/Reloaded-II/).
2. Copy this folder (or extract a release archive) into `Reloaded II\Mods`.
3. Enable **Phantom Over Royal Days Redux** and launch the game.

`Reloaded.Memory.SigScan.ReloadedII` is required and is normally installed automatically by Reloaded II.

## Configuration

**Title Screen BGM Cue** defaults to `101` (`0x65`, Phantom). `901` (`0x385`) is Royal Days. Changes take effect immediately.

## Build

```powershell
dotnet build -c Release
```

With `RELOADEDIIMODS` set, the build installs directly into your mods folder; otherwise it goes to `bin\Release\mod`.

## Credits

Original mod and idea by [SecreC](https://github.com/Secre-C). Config handling adapted from the Reloaded II mod template.
