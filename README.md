# Encore

[Русская версия](README.ru.md)

Practice your own boss segments in **Gods of Pharloom** or **Symphony of Pharloom** (Hollow Knight: Silksong).

Encore is an add-on for Gods of Pharloom ([GodOfPharloom](https://thunderstore.io/c/hollow-knight-silksong/p/SSEMODS/GodOfPharloom/) on Thunderstore). It plays any list of its bosses in any order, for example one bench-to-bench segment of Pantheon 5, so you don't have to run the whole pantheon to practice its last five bosses.

It also works with [Symphony of Pharloom](https://github.com/Sova-89/Symphony-of-Pharloom) 1.0.8 or newer, including the DLC bosses. With both mods installed, Encore uses the one whose hall Hornet is in.

## Features

- **Segments**: your own boss order, with benches between bosses. Pantheon 5 is ready out of the box: nine segments, or ten with the DLC bosses in Symphony of Pharloom.
- **Difficulty per boss**: Attuned, Ascended or Radiant.
- **Random segment with a seed**: the same seed gives the same order on another PC.
- **Share a segment** as one line of text (Copy / Paste).
- **Presets**: challenges in one press (0lv, 04, AB, NMA and others). They can be combined, and "Restore my build" brings your own build back.
- **Boss settings**, one page per boss: fight one phase or start from a phase, set the health of the boss or of each phase, turn single attacks off, change the pause between attacks and the summons, make the boss immortal, set damage to Hornet, starting silk and gear for the fight. Plasmidia's healing has its own numbers: shield health, heal amount, duration, health threshold and how often she heals. Not every boss has every setting.
- **Bindings, skills and gear** on one tab: the four bindings, skills, needle level, masks, silk, tools and crests. Custom needle damage and endless tools are there too.
- **Game speed** from 25% to 300%.
- **Restart modes**: normal, restart on death, hitless (any hit restarts the segment).
- **Statistics** of all your fights, in segments, in symphonies and at statues: wins, deaths, best time, fewest hits, what hits you most and the boss that kills you most often.
- **Ghost**: a transparent Hornet replays your best or your last fight against the boss.
- **Quality of life** tab: instant menus and dialogue, faster loads and boss intros, cutscene skipping, no camera shake, a fight timer, boss health after death, a silent boss roar, no fog, blur, bloom or dust. Everything has its own switch.
- **Practice tools**: a freeze that shows what hit you, a teleport point in every room, blue masks at the start of a fight, a mark while Hornet is invulnerable.
- **Statue fights**: boss settings work there too, and a fight or a whole symphony can start over right after death. A symphony can also run without rest rooms.
- **Hit Counter** and **Always Double Incoming Damage** built in.
- **Gamepad**: the whole window works without a mouse.
- English and Russian interface.

Encore segments and fights with changed settings give no statue marks and no pantheon completions.

## Install

You need BepInEx 5 and Gods of Pharloom ([GodOfPharloom](https://thunderstore.io/c/hollow-knight-silksong/p/SSEMODS/GodOfPharloom/) on Thunderstore) or [Symphony of Pharloom](https://github.com/Sova-89/Symphony-of-Pharloom).

Download `Encore-1.14.2.zip` from [Releases](../../releases) and put the `Encore` folder into `Hollow Knight Silksong/BepInEx/plugins/`.

## How to use

1. Go to the Atrium or the Hall of Gods.
2. Press **End** to open the menu, or hold **L3** (left stick click) for half a second. Segments are on the left, the boss order is in the middle, all bosses are on the right: click a boss to add it.
3. Press **Start** in the menu, or **Page Down** at any time, to play the selected segment. **Delete** restarts it from the first boss.

The tabs under the title: Segments, Statistics, Bosses (boss settings), Bindings, Presets (challenges) and Quality of life.

## Settings

Most settings are in the window, on the Quality of life tab. Keys and language can also be changed with BepInEx Configuration Manager or in `BepInEx/config/sova.encore.cfg`.

| Setting | Default | What it does |
|---|---|---|
| `Keys / Menu` | End | Open or close the menu |
| `Keys / StartSelected` | Page Down | Start the selected segment |
| `Practice / RestartKey` | Delete | Restart the segment from its first boss |
| `Gamepad / MenuButton` | L3 | Gamepad button that opens the menu when held; `Off` turns it off |
| `General / Language` | auto | `auto`, `en` or `ru` |
| `General / ShowHud` | true | Status line during a segment |
| `Random / BenchEvery` | 5 | A bench after every N bosses in a random segment |
| `Random / HideOrder` | true | Hide the boss order of a random segment |

Hit Counter: **P** resets the counter. Double damage: **'** (quote) switches it on and off.

Segments, statistics and your saved build are stored in `BepInEx/config/Encore/`.

## Notes

- A segment can only be started from the Atrium or the Hall of Gods.
- Fights with boss settings (phase, health, summons, attacks, immortal boss and so on) are practice. The statistics keep them apart from ordinary fights.
- Starting over right after death, boss settings at statues and quick travel in Symphony of Pharloom need its version 1.0.8 or newer.
- A bench cannot be the first or the last entry of a segment.
- Found a bug? Report it on [GitHub](https://github.com/Sova-89/Encore/issues) and attach `BepInEx/LogOutput.log`.

## Building

You need the .NET SDK and the game with BepInEx and Gods of Pharloom installed.

```
build.bat "C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong"
```

The DLL appears in `src/bin/Release/netstandard2.1/Encore.dll`.

## Credits

- Gods of Pharloom by reinzer ([GitHub](https://github.com/reinzer/GodsOfPharloom)).
- Hollow Knight: Silksong by Team Cherry.
- Encore is a fan-made mod. It is not affiliated with encore.dev or Team Cherry.

[MIT license](LICENSE).
