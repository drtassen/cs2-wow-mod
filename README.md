# Cs2Wow

Server-side Counter-Strike 2 plugin, GPL-3.0-only. The reference is branch `master` of the SourceMod plugin [alandarev/wowmod](https://github.com/alandarev/wowmod). This build ports accounts, the nine classes, the level curve, and base stats. Talents, spells, items, mail, professions, and the auction house are not in this build.

## Build

Requires the .NET 10 SDK. [CounterStrikeSharp.API 1.0.381](https://www.nuget.org/packages/CounterStrikeSharp.API/1.0.381) ships `lib/net10.0` only, so the plugin targets net10.0.

```bash
dotnet build Cs2Wow.slnx -warnaserror
dotnet test Cs2Wow.slnx
dotnet publish src/Cs2Wow/Cs2Wow.csproj -c Release -o publish/Cs2Wow
```

## Install

1. Install [Metamod:Source](https://www.metamodsource.net/) for CS2 into `game/csgo/addons/metamod/`.
2. Install CounterStrikeSharp 1.0.381 into `game/csgo/addons/counterstrikesharp/`.
3. Copy `publish/Cs2Wow/` to `game/csgo/addons/counterstrikesharp/plugins/Cs2Wow/`.
   Do not copy `CounterStrikeSharp.API.dll`. The folder needs `Cs2Wow.dll`, `Cs2Wow.Core.dll`, `Cs2Wow.deps.json`, the database assemblies, and `runtimes/` for SQLite.

Leave the server on the stock bomb or hostage modes. This plugin does not turn the game into deathmatch.

On first load, CounterStrikeSharp writes:

`game/csgo/addons/counterstrikesharp/configs/plugins/Cs2Wow/Cs2Wow.json`

| Key | Default | Meaning |
|---|---|---|
| `database_type` | `sqlite` | `sqlite` or `mysql` |
| `database_connection` | `""` | MySQL connection string. Leave empty in the repo. |

`WOW_DB_CONN` overrides `database_connection` when it is set. Put that in the server environment, not in git. SQLite creates `wow.db` in the plugin folder and creates `accounts` and `characters` on open. The mapping from wowmod's tables is [docs/db.md](docs/db.md).

## Commands

Players reach these with `!` or `/` as well as `css_`.

| Command | Reference | What it does |
|---|---|---|
| `wowmenu`, `wcmenu`, `wcs`, `wcsmenu`, `rpgmenu`, `rpg`, `wc3menu`, `wc3` | `source/wow/hooks.inc:172-182` | Opens the menu. With no class, it opens class choice. |
| `changeclass`, `changerace` | `hooks.inc:184-192` | Opens the character list. |
| `css_wow_status` | | `@css/generic`. Prints the version, database provider, and the last database error. |

The nine classes are Warrior, Rogue, Mage, Paladin, Priest, Shaman, Warlock, Death Knight, and Monk. One character per class. The character is loaded on connect and saved on disconnect, on class change, and on XP.

## License

GNU GPL-3.0-only. See [LICENSE](LICENSE). wowmod and CounterStrikeSharp are GPL-3.0 as well.
