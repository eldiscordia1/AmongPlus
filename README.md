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

**Cosmicubes**
- Buy All button: unlocks everything you can afford in a Cosmicube you own, cheapest first
- Always asks first, and only uses that cube's pods

**Look**
- Themes: Default, Dark, Midnight and OLED
- Accent colors: nine presets, or any hex color in the settings file
- HTML menu (experimental): build the left side of the main menu from your own HTML file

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

## HTML menu (experimental)

Turn on **HTML MENU** in the settings panel. The mod creates `BepInEx/AmongPlus/menu.html`, which you can edit in any text editor. Turn the option off and on again to reload the page.

This is a small built-in renderer, not a web browser. There are no scripts and nothing is loaded from the internet. If the page has an error, the normal menu is shown and the reason is written to `BepInEx/LogOutput.log`.

- **Tags:** `h1`, `h2`, `p`, `span`, `button`, `img`, `hr`, `br`, `div`. Every tag must be closed, so write `<br/>` and `<hr/>`.
- **CSS:** `background`, `color`, `font-size`, `width`, `height`, `margin` and `text-align`, by tag, `.class`, `#id` or inline. Buttons also support `:hover`. Use `accent` as a color to follow your accent color.
- **Images:** put them in the same folder as `menu.html`.
- **Button actions:** `play`, `inventory`, `shop`, `news`, `account`, `settings`, `credits`, `quit`, `amongplus`, `matches`, `rejoin`.

```html
<button onclick="play" style="background: #ff4d4d; height: 50px">PLAY</button>
```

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
