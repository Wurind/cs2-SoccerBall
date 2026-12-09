<p align="center">
<img width="340" height="272" alt="soccerball-optimized" src="https://github.com/user-attachments/assets/f3ea9105-2daf-4e4d-bb51-7b0c0bd1c5be" />
</p>

<h1 align="center">CounterStrikeSharp - CS2 SoccerBall Plugin</h1>

<p align="center">
  <img src="https://img.shields.io/github/v/release/Wurind/cs2-SoccerBall?style=flat-square&color=red">
  <img src="https://img.shields.io/badge/CounterStrikeSharp-1.0.381-blue?style=flat-square">
  <img src="https://img.shields.io/github/downloads/Wurind/cs2-SoccerBall/total?style=flat-square">
  <img src="https://img.shields.io/github/stars/Wurind/cs2-SoccerBall?style=flat-square">
  <img src="https://img.shields.io/github/license/Wurind/cs2-SoccerBall?style=flat-square">
</p>

<p align="center">
  <a href="https://github.com/Wurind/cs2-SoccerBall/releases/latest">
    <img src="https://img.shields.io/badge/Download-Latest%20Release-red?style=for-the-badge">
  </a>
</p>

## Features

- Automatic ball possession and dribbling
- Press E to kick the ball
- Aim to control the kick direction and trajectory
- Configurable command permissions
- API integration for custom plugins and menus

## Installation

1. Download the latest plugin release.
2. Extract the archive into `game/csgo/addons/counterstrikesharp/plugins/`.
3. Download `SoccerBall-sounds-v1.0.0.zip` from Releases.
4. Extract the included `sounds` folder into your CS2 addon.
5. Set `EnableSounds` to `true` in the plugin configuration.
6. Restart the server.

Sounds are optional and the plugin will work without them but I recommend adding them it makes it feel better.

## Commands

| Command | Description |
| --- | --- |
| `!ball` / `/ball` | Spawn the soccer ball |
| `!ballremove` / `/ballremove` | Remove the soccer ball |

## Configuration

The configuration file is automatically generated when the plugin is loaded.

```json
{
    "EnableCommands": true,
    "UseCommandsFlag": "@css/root",
    "EnableSounds": false
}
```

- `EnableCommands` - Enable or disable both commands.
- `UseCommandsFlag` - Permission required to use both commands. (Empty or NULL for anyone to use.)
- `EnableSounds` - Enable custom ball sound effects.

## API Integration

The plugin provides an API for integration with external plugins, such as Jailbreak Simon menus.

Set `EnableCommands` to `false` if you want to manage the ball exclusively through your own plugin.

Capability identifier: `massa:soccerball`

```csharp
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Capabilities;

var api = new PluginCapability<Dictionary<string, Delegate>>
    ("massa:soccerball").Get();
```

### Available API methods

| Method | Delegate | Description |
| --- | --- | --- |
| `IsSpawned` | `Func<bool>` | Check whether the ball exists |
| `SpawnForPlayer` | `Func<CCSPlayerController, bool>` | Spawn the ball |
| `Remove` | `Action` | Remove the ball |
| `CanSpawn` | `Func<CCSPlayerController, bool>` | Check spawn permission |
| `CanRemove` | `Func<CCSPlayerController, bool>` | Check removal permission |
| `TrySpawnForPlayer` | `Func<CCSPlayerController, bool>` | Spawn with permission validation |
| `TryRemoveForPlayer` | `Func<CCSPlayerController, bool>` | Remove with permission validation |

The `SpawnForPlayer` and `Remove` methods bypass the configured permission flag, allowing external plugins to implement their own permission systems.

No direct reference to SoccerBall.dll is required.

## Credits

Inspired by the original SoccerJam plugin for Counter-Strike 1.6. I don't know who made it, but credit to the original plugin author.

## Developer

Developed by [Wurind](https://github.com/Wurind). AI was used to develop this plugin. If you find this plugin useful, consider leaving a star! :)
