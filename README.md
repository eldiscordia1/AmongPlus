# AmongPlus

[![Version](https://img.shields.io/github/v/release/eldiscordia1/AmongPlus?include_prereleases&style=flat-square&label=Version&color=44cc11)](https://github.com/eldiscordia1/AmongPlus/releases)
[![Downloads](https://img.shields.io/github/downloads/eldiscordia1/AmongPlus/total?style=flat-square&label=Downloads&color=ff1493)](https://github.com/eldiscordia1/AmongPlus/releases)
![Discord](https://img.shields.io/badge/Discord-Soon-7b68ee?style=flat-square)

A client-side quality-of-life mod for Among Us, with an experimental match recorder. It is made to give no gameplay advantage.

## Features

**Chat**
- Dark theme
- Message timestamps
- Up/down arrows bring back messages you sent

**Lobby**
- F6 copies the lobby code
- Rejoin your last lobby from the Matches panel

**Demos (experimental)**
- Records matches and plays them back on the real map
- Timeline, 0.25x to 8x speed, free camera and player follow
- Meetings with chat and votes, dead bodies, and kill and sabotage alerts
- Click a red kill mark to jump to that kill

<img src="docs/playback.png" alt="A recorded match playing back on The Skeld, with the timeline and controls" width="700">

Every feature can be turned on or off from the AMONG PLUS button in the main menu.

<img src="docs/settings.png" alt="The AmongPlus settings panel" width="700">

## Install

1. Install [BepInEx 6 IL2CPP](https://builds.bepinex.dev/projects/bepinex_be) for your game. The mod is developed with the x64 build be.788.
2. Start the game once, then close it.
3. Put `AmongPlus.dll` in `BepInEx/plugins`.

Only the Xbox / Microsoft Store version (2026.12.12) has been tested.

## Demo controls

| Key | Action |
| --- | --- |
| Space | Pause or play |
| Left / Right | Switch player |
| WASD | Move the free camera |
| Mouse wheel | Scroll meeting chat |

<img src="docs/meeting.png" alt="A meeting during playback, showing every player" width="700">

## Demos and privacy

- Demos are saved in `BepInEx/demos` on your PC and can only be opened after the match.
- They only contain what your own game received. Friend codes and account IDs are never saved.
- Recording on official servers and saving chat are both off by default.
- Demos can contain other players' names and chat, so think before sharing them.

## Build

Needs the .NET SDK and a game folder where BepInEx has already run once.

```
dotnet build -c Release -p:GameDir="C:\XboxGames\Among Us\Content"
```

Add `-p:Install=true` to copy the DLL into `BepInEx/plugins`.

## License

The mod's own code is under the [MIT License](LICENSE). Among Us and its assets belong to Innersloth LLC.

## Disclaimer

This mod is not affiliated with Among Us or Innersloth LLC, and the content contained therein is not endorsed or otherwise sponsored by Innersloth LLC. Portions of the materials contained herein are property of Innersloth LLC. © Innersloth LLC.
