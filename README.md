# Lucius III Trainer

An in game menu for **Lucius III** (Steam, PC). Press **F1** and cheat, fly, teleport, skip ahead in the story, take photos or unlock achievements.

![The Cheats and Items tabs](docs/menu.png)

**[Download](../../releases/latest)** | [Install](#install) | [Keys](#keys) | [Good to know](#good-to-know)

## What it does

| Tab | What you get |
|-----|--------------|
| **Cheats** | God mode, unseen, super speed, higher jumps, infinite raven, noclip, free camera, telekinesis puzzles that solve themselves |
| **Items** | Every item with its picture. Give, hold or remove it, or get everything at once |
| **Hints** | What to do now, what you can use nearby, and what locked things still need. Markers through walls, and a button that does what is missing |
| **Story** | Every scene this chapter can start, what it waits for, and a button that sets it up. Mark any story step as done or undo it |
| **People** | Teleport to a person, also when the game has not put them in town yet |
| **Travel** | Teleport to your objective, any place on the map, or your own saved spots |
| **Photo** | Stop time, hide the HUD and fly the camera. Zoom, tilt, background blur, pictures up to 5K |
| **World** | Outfits, time of day, game speed, field of view, the game's own developer console |
| **Cutscenes** | Play any cutscene |
| **Achievements** | All 36. Unlock one directly, or start the part of the game that earns it |
| **Saves** | Keep copies of your save and go back to them |
| **Keys** | Change the F keys and the menu size |

The Story, People, Photo and Achievements tabs are new in version 1.1.0.

![The Story tab with what each scene still needs, and the People tab](docs/story-people.png)
*Story shows what each scene still needs and can set it up. People teleports you to anyone in town.*

![Lucius in front of the diner, taken in photo mode](docs/photo.jpg)
*Photo mode hides the HUD and lets you put the camera anywhere.*

### Dev view

New in version 1.2.0. Press **F11**, then click on anything: a person, a lamp, a wall, a whole building.

![The dev view with a person selected](docs/devview.jpg)

* **Look and delete.** See what a thing is, copy it or make it disappear.
* **Outfits and textures.** Put people in any outfit the game has for them, and use the game's textures on other things.
* **Other versions of a building.** Show how it looks in another chapter, switch broken and hidden parts on or off, or burn it down.
* **Spawn** items you can pick up, people and whole buildings. Spawned people only stand there. They do not talk or take part in the story.

![The diner, and the same diner burned down](docs/burned.jpg)
*The game only has Dante Manor as a real ruin. Other buildings get its burned walls and a charred look.*

![A group of spawned people in front of the diner](docs/people.jpg)

The Changes tab lists everything you did and can undo it. Nothing from the dev view goes into your save, except items you pick up. The rest is gone when you restart the game.

### Achievements

Each one has two buttons, and both ask for a second click:

* **Unlock** gives it to you on Steam right away. The trainer can not take it back.
* **Start** sets up the part of the game that earns it. That is the right cutscene for most of them. For the ones that count something, like steps or falls, it puts you close to the goal and you do the last bit yourself.

Start can jump the story to another chapter, so the trainer copies your save first. Go back to it in the Saves tab from the main menu.

Want to cheat without getting any? Turn on **Block achievements** in the Cheats tab.

## Install

1. Download **BepInEx 5 win x64** from [its releases page](https://github.com/BepInEx/BepInEx/releases). The file is called `BepInEx_win_x64_5.4.XX.zip`. BepInEx 6 does not work.
2. Unzip it into the Lucius III folder, next to `Lucius3.exe`. In Steam: right click Lucius III, Manage, Browse local files.
3. Download `Lucius3Trainer.zip` from [Releases](../../releases/latest) and unzip it into the same folder.
4. Start the game, load your save and press **F1**.

You should have `BepInEx/plugins/Lucius3Trainer/Lucius3Trainer.dll`. To update, unzip the new version over the old one. To remove the trainer, delete that `Lucius3Trainer` folder.

## Keys

| Key | What it does |
|-----|--------------|
| F1 | Menu |
| F2 | Free camera |
| F3 | Noclip |
| F4 | Super speed |
| F5 | God mode |
| F6 | Infinite raven |
| F7 | Hint panel |
| F8 | Markers |
| F10 | Photo mode |
| F11 | Dev view |

The game has its own bug report box on F2 and F3 and a frame counter on F10. The trainer turns those off, so they no longer pop up.

<details>
<summary><b>Flying, photo mode and dev view keys</b></summary>

| While flying | What it does |
|--------------|--------------|
| Your move keys | Fly where you look |
| Space / Ctrl | Up / down |
| Shift / Alt | Fast / slow |
| Mouse wheel | Change the speed |
| E / Q | Up / down (free camera and photo mode) |
| Z / X | Zoom (free camera and photo mode) |
| T | Bring Lucius to the camera (free camera) |

| In photo mode | What it does |
|---------------|--------------|
| Left click | Take a photo |
| F | Stop time or let it run |
| L | Lucius turns to the camera |
| C / V | Tilt the camera |
| R | Level it again |
| H | Hide or show the key list (it is never in the photo) |

| In the dev view | What it does |
|-----------------|--------------|
| Left click | Select, or put down what you are placing |
| Hold the right mouse button | Look around, and fly with your move keys |
| Mouse wheel | Turn what you are placing |
| Del | Delete what is selected |

</details>

## Good to know

* **Back up first.** Story changes, cutscenes and achievement scenes can leave a mission in a strange state. The trainer copies your save before those, and you can make your own copies in the Saves tab.
* **Giving an item saves the game.** Items from the Items tab do not count towards achievements.
* **Photos** are PNG files in `Pictures/Lucius III photos`. They can also go into your Steam screenshot list. Nothing is uploaded by itself.
* **Something missing in a photo?** Places far away only load while time runs. Press F for a moment.
* **Where things are:** save copies in `BepInEx/config/Lucius3Trainer/saves`, settings in `BepInEx/config/serofix.lucius3trainer.cfg`, the game's own saves in `%USERPROFILE%\AppData\LocalLow\Shiver Games\Lucius III`.
* **Found a bug?** Open an issue and attach `BepInEx/LogOutput.log`.

## Building

You need the .NET SDK (6 or newer) and Lucius III with BepInEx 5. Close the game first, then:

```
dotnet build -c Release
```

That also copies the DLL into the game. If the game is not in the default Steam folder, add `-p:GameDir="D:\SteamLibrary\steamapps\common\Lucius III"`.

## License

The source code is public, so you can check what it does or build it yourself. You can change it and share your version, and if you change a lot you can even charge money for it. Just don't reupload or sell mine as it is. The full rules are in the [Serofix License](LICENSE). Versions up to 1.2.0 came out under MIT.

Lucius III belongs to Shiver Games. This is a fan project and ships no game files, so you need your own copy of the game.
