# Lucius III Trainer

A BepInEx 5 plugin for Lucius III (Steam, PC) that adds an in game menu with a free camera, noclip, super speed, god mode, infinite raven, hints, an item giver, teleports, outfits, time of day, a cutscene player and save copies.

## Features

**Cheats**
* God mode: enemies, fire and falls do not kill you
* Unseen: people do not notice you or come after you
* Super speed, jump height and raven speed, each with a slider
* Infinite raven: turn into the raven any time without using up feathers, indoors too if you want
* Solve telekinesis: objects you have to move into place count as done once you grab them
* Block achievements: keeps Steam achievements from unlocking while you cheat

**Flying**
* Noclip: fly Lucius through walls and floors
* Free camera: the camera flies and Lucius stays where he is. Zoom in and out, or bring him to the camera

**Items**
* Every item in the list with its picture and description. Give it, hold it or remove it
* Give everything you do not have in one click

**Hints**
* Hint panel: your mission and tasks, what you can use nearby, and what the locked things still need
* The later steps of the mission, off by default because they are spoilers
* Markers on things you can use, through walls: green is ready, orange needs something first
* The order for locks where things have to be used in the right order
* Markers on people and on your objective
* In the menu: give yourself the item something needs, or teleport to it

**Travel**
* Teleport to your objective, any place on the map, any person, or back to where you last stood
* Save your own spots and go back to them
* Unlock the whole map

**World**
* Game speed, field of view, hide the HUD
* Lucius' outfits
* Time of day and light, from morning to hell
* Unlock the developer console that is still in the game

**Cutscenes**
* Play any cutscene. Your save is copied first

**Saves**
* Keep named copies of your save and restore them from the main menu. The save that gets replaced is copied first

## Keys

| Key | What it does |
|-----|--------------|
| F1 | Open or close the menu |
| F2 | Free camera on or off |
| F3 | Noclip on or off |
| F4 | Super speed on or off |
| F5 | God mode on or off |
| F6 | Infinite raven on or off |
| F7 | Hint panel on or off |
| F8 | Markers on or off |

While flying:

| Key | What it does |
|-----|--------------|
| Your move keys | Fly where you look |
| Space / Ctrl | Up / down |
| Shift / Alt | Fast / slow |
| Mouse wheel | Change the speed |
| E / Q | Up / down (free camera only) |
| Z / X | Zoom (free camera only) |
| T | Bring Lucius to the camera (free camera only) |

Change the F keys in the Keys tab, or in `BepInEx/config/serofix.lucius3trainer.cfg`.

## Install

1. Download **BepInEx 5 win x64** from https://github.com/BepInEx/BepInEx/releases (the file is called `BepInEx_win_x64_5.4.XX.zip`, made with 5.4.23.4). BepInEx 6 will not work with this trainer.
2. Unzip it into the Lucius III folder, next to `Lucius3.exe`. On Steam right click Lucius III, Manage, Browse local files.
3. Download `Lucius3Trainer.zip` from the [Releases](../../releases) page and unzip it into the same folder. You should end up with `BepInEx/plugins/Lucius3Trainer/Lucius3Trainer.dll`.
4. Start the game, load your save and press F1.

To remove it, delete the `BepInEx/plugins/Lucius3Trainer` folder.

## Notes

* Copy your save in the Saves tab before you go wild. The game's own saves are in `%USERPROFILE%\AppData\LocalLow\Shiver Games\Lucius III`, the copies are in `BepInEx/config/Lucius3Trainer/saves`.
* Giving or removing an item makes the game save.
* Playing a cutscene moves the story. It can jump you to another chapter or break the mission you are on.
* Items the trainer gives you do not count towards achievements. Giving yourself bobbleheads can make you miss the bobblehead achievements in that playthrough, because the game looks for an exact number.
* The game uses F9 (HUD) and F12 (screenshot) itself.
* If something breaks, open an issue and attach `BepInEx/LogOutput.log`.

## Building

You need the .NET SDK (6 or newer) and a Lucius III install with BepInEx 5.

```
dotnet build -c Release
```

If the game is not in the default Steam folder, pass it in:

```
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Lucius III"
```

A Release build copies the DLL into `BepInEx/plugins/Lucius3Trainer` for you. Close the game first, it locks the file.

## License

MIT, see LICENSE. Lucius III belongs to Shiver Games. This project ships no game files. You need a legal copy of the game to run this mod.
