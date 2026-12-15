# Cs2Wow

Server-side Counter-Strike 2 plugin, GPL-3.0-only. The reference implementation is the SourceMod plugin [alandarev/wowmod](https://github.com/alandarev/wowmod). This tree is the host only: it loads, reads config, and can talk to SQLite or MySQL. Gameplay from wowmod is not ported yet.

## Build

Requires the .NET 10 SDK. [CounterStrikeSharp.API 1.0.381](https://www.nuget.org/packages/CounterStrikeSharp.API/1.0.381) ships `lib/net10.0` only, so the plugin targets net10.0.

```bash
dotnet build Cs2Wow.slnx
dotnet test Cs2Wow.slnx
dotnet publish src/Cs2Wow/Cs2Wow.csproj -c Release -o publish/Cs2Wow
```

## Install

1. Install [Metamod:Source](https://www.metamodsource.net/) for CS2 into `game/csgo/addons/metamod/`.
2. Install CounterStrikeSharp 1.0.381 into `game/csgo/addons/counterstrikesharp/`.
3. Copy `publish/Cs2Wow/` to `game/csgo/addons/counterstrikesharp/plugins/Cs2Wow/`.
   Do not copy `CounterStrikeSharp.API.dll`. The folder needs `Cs2Wow.dll`, `Cs2Wow.Core.dll`, `Cs2Wow.deps.json`, the database assemblies, and `runtimes/` for SQLite.

On first load, CounterStrikeSharp writes:

`game/csgo/addons/counterstrikesharp/configs/plugins/Cs2Wow/Cs2Wow.json`

| Key | Default | Meaning |
|---|---|---|
| `database_type` | `sqlite` | `sqlite` or `mysql` |
| `database_connection` | `""` | MySQL connection string. Leave empty in the repo. |

`WOW_DB_CONN` overrides `database_connection` when it is set. Put that in the server environment, not in git. SQLite creates `wow.db` in the plugin folder. The plugin does not create gameplay tables.

`css_wow_status` (`@css/generic`) prints the version, database provider, and the last database error.

## License

GNU GPL-3.0-only. See [LICENSE](LICENSE). wowmod and CounterStrikeSharp are GPL-3.0 as well.
