# AmongPlus

A client-side quality-of-life mod for Among Us, with an experimental match recorder. It is made to give no gameplay advantage. The plugin itself is currently named **CrewQoL**.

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

Every feature can be turned on or off from the CREW QOL button in the main menu.

## Install

1. Install [BepInEx 6 IL2CPP](https://builds.bepinex.dev/projects/bepinex_be) for your game. The mod is developed with the x64 build be.788.
2. Start the game once, then close it.
3. Put `CrewQoL.dll` in `BepInEx/plugins`.

Only the Xbox / Microsoft Store version (2026.12.12) has been tested.

## Demo controls

| Key | Action |
| --- | --- |
| Space | Pause or play |
| Left / Right | Switch player |
| WASD | Move the free camera |
| Mouse wheel | Scroll meeting chat |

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

## Disclaimer

This mod is not affiliated with Among Us or Innersloth LLC, and the content contained therein is not endorsed or otherwise sponsored by Innersloth LLC. Portions of the materials contained herein are property of Innersloth LLC. © Innersloth LLC.
