# Custom Knight (Adapted for BepInEx)

[简体中文 README](README_CN.md)

## Background

**Custom Knight** is a skin mod for Hollow Knight. The original is built on the HK Modding API and Satchel. The HK Modding API does not support the latest version of Hollow Knight, while **BepInEx 5** does. This project "translates" **Custom Knight** into a **BepInEx** mod so skin packs can be used on the latest game version.

This mod was "translated" with AI assistance and targets game version 1.5.12620.

## Features

About 90% of this mod is a **BepInEx** "translation" of the original **Custom Knight**, and about 10% is adaptation to the new game version. Overall the features and interaction match the original (with minor differences), and existing skin packs work without conversion.

Features of the original **Custom Knight**:

### Skinable
- Basic player reskin
- Inventory screen
- Save select screen

### Swapper
- Dump sprites
- Reskin tk2d sprites
- Change text by key
- Change text by find and replace

### Cinematics
- Allow changing cinematic videos

### Developer API (no interface, capabilities retained)
- Change skin at runtime
- Modify the current skin at runtime
- Make a GameObject skinable
- Provide a skin at runtime
- Request files from the current skin
- Add support for arbitrary swap files

The developer API is what the original exposes through the Modding API. This "translation" has no Modding API mod registry. The internal capabilities remain (some of them are prerequisites for player-facing features), but there is no equivalent external entry point.

### Additional changes in this "translation"

- New atlas adaptation. The current game repacked three tk2d atlases: **Hud.png**, **Compass.png**, and the dialogue atlas replaced through **Swap** (uncommon). The repack changed the sprite layout. Old-layout skins are automatically remapped to the new layout before they are applied.
- Fonts, plugin UI and interaction have minor changes. The details are not listed here.
- Some bug fixes. For example, the original alternate-sprite scan used overly broad matching, so some default sprites could be picked up as alternates of other sprites, such as **Grimmchild** being treated as an alternate of **Stalwart Shell**. So default sprites are no longer scanned as alternates of other sprites.

## Notes for skin developers

If a skin's atlases are authored for the new game's sprite layout (that is, using atlases unpacked from the new game as a template), add this to the skin's **skin-config.json**:

```json
"isNewSprite": true
```

Without this key, the plugin assumes the old layout and remaps before applying, so atlases already drawn for the new layout would be moved to the wrong places.

It is recommended to author for the old sprite layout so the skin works on both the old and new versions of Hollow Knight.

If **Swap** contains a dialogue atlas, its filename still uses the old hash, regardless of whether **isNewSprite** is true.

## Install and usage

1. Install **BepInEx 5.x**.

2. Put **BepInEx_CustomKnight.dll** into **BepInEx\plugins**.

   2.5. Start the game once so the plugin creates the paths below automatically. You can also create the folder yourself and skip this step.

3. Put skin packs in this path: **BepInEx\\plugins\\BepInEx_CustomKnight\\Skins\\**

4. Start the game, open the pause menu, and pick a skin from the skin list on the right. While paused, press F8 to open the advanced skin settings.

## Credits

- **Custom Knight**: https://github.com/PrashantMohta/HollowKnight.CustomKnight
- **BepInEx**: https://github.com/BepInEx/BepInEx
- **HK Modding API**: https://github.com/hk-modding/api
- **Satchel**: https://github.com/PrashantMohta/Satchel
- **HarmonyX**: https://github.com/BepInEx/HarmonyX
- **InControl**: https://github.com/pbhogan/InControl
- **Newtonsoft.Json**: https://github.com/JamesNK/Newtonsoft.Json
- **MonoMod**: https://github.com/MonoMod/MonoMod

This "translation" is distributed under the original **Custom Knight**'s MIT license; the license text is in THIRD_PARTY_NOTICES\CustomKnight-MIT.txt.

## Build

### Visual Studio 2022

1. Open **BepInEx_CustomKnight.sln** from the repository root.
2. Select **Release** and **Any CPU**, right-click the bold item in Solution Explorer, and click Build.
3. The output is **bin\Release\BepInEx_CustomKnight.dll**.

The project targets .NET Framework 4.8. It does not need the .NET SDK; do not use dotnet build. **Directory.Build.props** in the repository root defaults the game path to **D:\Steam\steamapps\common\Hollow Knight**; change **HKRoot** in it if the game is installed elsewhere.

### Command line

You can also build directly with MSBuild. **HKRoot** can be overridden on the command line:

```powershell
& 'D:\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe' `
  '.\BepInEx_CustomKnight.csproj' `
  /p:Configuration=Release `
  /p:HKRoot='D:\Steam\steamapps\common\Hollow Knight'
```

The output is also **bin\Release\BepInEx_CustomKnight.dll**.

The game DLLs and **BepInEx** DLLs referenced by the project all use Private=false and are not shipped with the plugin.
