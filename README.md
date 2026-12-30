# Betterblox

**This Roblox launcher for Windows x64 was created using VibeCoding.**

## What Betterblox Can Do

- Saves your Roblox launch settings for FPS, graphics, and language.
- Lets you choose between the default death sound, an 8-bit version, or your own OGG file.
- Supports mod search, favorites, and a filter for enabled mods.
- Offers 12 color palettes, custom wallpapers, fonts, and animation settings.

## Installation

Download the MSI from the Releases section, if available, or build it yourself using the instructions below. Select English or Russian, check the desired shortcuts, and click Install. English is selected by default. Part of the interface remains in Russian.

Close Roblox before changing mods. BetterBlox saves copies of the replaced files in `%LOCALAPPDATA%\BetterBlox\Backups`. After updating Roblox, launch the client through BetterBlox to reapply the mods.

## Building Version 2.2.3

You’ll need Windows x64, .NET SDK 10.0.405, and access to NuGet to restore WiX dependencies. From the root of the repository, run the following in PowerShell

```powershell
cd project
dotnet publish src -c Release -o ../portable
dotnet build setup/Installer.wixproj -c Release
```

The launcher will be located at `portable/BetterBlox.exe`, and the installer at `project/setup/bin/Release/BetterBlox-2.2.3-x64.msi`.

## Source Code

- [WPF Interface](project/src/Views)
- [Launching Roblox and Applying Mods](project/src/Services)

Translated with DeepL.com (free version)
