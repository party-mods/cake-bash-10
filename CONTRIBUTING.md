# Contributing

Ideas, bug reports and pull requests are welcome, in English or Portuguese.

## How to send a change

1. Click **Fork** to make your own copy of this repository.
2. Make your change there and test it in the game.
3. Open a **Pull request** saying what changed and how you tested it.

Nothing enters the mod until a maintainer reviews and accepts it.

## Build the mod

You need Windows, your own Steam copy of Cake Bash with the mod installed, and the .NET SDK 8.

```
cd source/mod
dotnet build -c Release
```

If the game is in another folder, add `-p:GameDir="D:/Steam/steamapps/common/CakeBash"`.

Close the game and copy `bin/Release/netstandard2.0/CakeBash10.dll` to `CakeBash_Win64_Steam_Data/Managed` inside the game folder. The mod's models, textures and sounds are in `CakeBash_Win64_Steam_Data/StreamingAssets/CakeBash10`, put there by the installer.

## Where things are

- `source/mod/Mod.cs`: 10 players, menus, cakes, new mode registration, options
- `Pinta.cs` Paint It All, `Brasa.cs` Hot Potato, `Vespas.cs` Wasp Queen, `Pombao.cs` Pigeon Boss, `Fuga.cs` Chef Chase, `Ritmo.cs` Kitchen Beat
- `Equipes.cs` teams, `Final.cs` tournament final, `Equilibrio.cs` changes to the original games
- `source/languages/translations.txt`: every text in the 9 extra languages. Fixing a translation? Change it there and open a pull request, or just open an issue
- `source/installer`: the installer and the patcher (`Patcher.cs`) that hooks the mod into the game

Names and comments in the code are in Portuguese.

## Please don't

- Upload the game's files, original or patched, or code decompiled from it.
- Add paid features, ads or donation locks. The mod is free.
