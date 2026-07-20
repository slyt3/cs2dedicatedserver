# MyMatchPlugin

A CounterStrikeSharp plugin for CS2 dedicated servers that runs self-organized 5v5 competitive matches: ready-up, random team captains, a player draft, a knife round for side selection, and map voting between matches.

## Requirements

- CS2 dedicated server
- Metamod:Source
- CounterStrikeSharp (API 1.0.364 or compatible)
- .NET 8.0 SDK (build only)

## Features

- **Ready-up system** — players type `!ready` / `!unready`; once enough players are ready, a match is set up automatically.
- **Captain draft** — two random captains are chosen and alternate picking players onto their teams, with a chat or menu-based pick flow.
- **Knife round** — the winning team is offered `!stay` or `!switch` to decide sides, with an auto-opened menu for the decider and a 15-second default timeout.
- **Map voting** — players can nominate and vote for the next map; results roll into `changelevel` automatically.
- **Admin commands** — kick, ban, add/remove admin, force-start, force warmup, quick-start, and mid-match substitution for disconnected players.
- **Match pause/unpause** — restricted to players on the active match roster.

## Building

```
cd MyMatchPlugin/MyMatchPlugin
dotnet build
```

The compiled plugin is output to `MyMatchPlugin/MyMatchPlugin/bin/Debug/net8.0/`.

## Installing on a server

Copy the build output into your CounterStrikeSharp plugins folder:

```
game/csgo/addons/counterstrikesharp/plugins/MyMatchPlugin/
```

Required files: `MyMatchPlugin.dll` and `MyMatchPlugin.deps.json`.

An `admins.json` file (a JSON array of SteamID64 values) is created automatically in that same folder the first time an admin is added with `!addadmin`.

## Server deployment files

The `server-deploy/` folder contains:

- `server.cfg` — a starting competitive server config (warmup, round, and network settings). Copy to `game/csgo/cfg/server.cfg` and set a real `rcon_password` before deploying.
- `start_server.bat` — a Windows launch script that starts the dedicated server at high process priority.

## Commands

| Command | Description |
|---|---|
| `!ready` / `!unready` | Mark yourself ready or not ready |
| `!readystatus` | Show who is ready |
| `!pick <number>` / `!pickmenu` | Captain picks a player during the draft |
| `!stay` / `!switch` / `!sidemenu` | Decide sides after the knife round |
| `!maps` | View the map pool and nominate a map |
| `!nominate <number>` | Nominate a map by number |
| `!votemap <number>` / `!votemenu` | Vote in the active map vote |
| `!pause` / `!unpause` | Pause or resume the match (match players only) |
| `!commands` | List all available commands |
| `!kick <number>` | Admin: kick a connected player |
| `!ban <number> <minutes> <reason>` | Admin: ban a connected player |
| `!addadmin <steamid64>` / `!removeadmin <steamid64>` | Manage the admin list |
| `!forcestart` | Admin: start the match immediately |
| `!quickstart` | Admin: skip the draft if both teams already have 5 players |
| `!warmup` | Admin: reset to warmup |
| `!startgame` | Admin: end warmup and go live immediately |
| `!changemap <map>` | Admin: change map immediately |
| `!sub <number>` | Admin: substitute a connected player for a disconnected roster member |
