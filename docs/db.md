# Database

SQLite is the default (`wow.db` in the plugin folder). MySQL is used when `database_type` is `mysql`. There are no stored procedures. The reference schema is `db/wowmod.sql` on branch `master` of [alandarev/wowmod](https://github.com/alandarev/wowmod).

Two tables replace the wide player and character rows.

## accounts

| Column | Reference |
|---|---|
| `steamid64` | `wc_PlayerUniqueIds.uniqueId` is the 32-bit Steam id (`db/wowmod.sql:723-728`). This port stores the 64-bit id and does not allocate `wc_Players.playerId`. |
| `name` | `wc_Players.name` (`wowmod.sql:741`). The column here is 64 characters; the reference is `varchar(25)`. |
| `active_class` | `wc_Players.character0` (`wowmod.sql:742`) is a character id. Here it is the class number 1-9, or NULL when the player has not chosen. |
| `last_seen` | `wc_Players.last_time` (`wowmod.sql:740`), stored as unix seconds. |

`wc_Players.character1` through `character15` (`wowmod.sql:743-757`) are the 15 character slots. They are not columns. A character is a row in `characters`, and there is one row per class.

Not stored, because this unit drops them: `gold` (premium currency, `wowmod.sql:763`), honor, arena, login and password, rested XP, expansions, chat flags, rank, trophies, threat.

## characters

Primary key `(steamid64, class_id)`.

| Column | Reference |
|---|---|
| `class_id` | `wc_Characters.class` (`wowmod.sql:548`). 1 Warrior, 2 Rogue, 3 Mage, 4 Paladin, 5 Priest, 6 Shaman, 7 Warlock, 8 Death Knight, 9 Monk. |
| `level` | `wc_Characters.level` (`wowmod.sql:550`). New characters start at 1. Cap for new progress is 80. |
| `xp` | `wc_Characters.xp` (`wowmod.sql:551`). |
| `silver` | `wc_Characters.money` (`wowmod.sql:553`). |
| `str`, `agi`, `inte`, `sta` | The same columns (`wowmod.sql:554-557`). Recomputed from class and level on load and on spawn (`source/wow/vectors.inc` `wcCalculateStats` resets and spreads). |
| `unspent` | `wc_Characters.points` (`wowmod.sql:549`, default 20). After the spread this is 0. |

`reqxp` (`wowmod.sql:552`, default 50) is not stored. It is `_getReqXp(level)` from `source/wow/systems.inc:908`.

Not stored: the equipment columns (`backs` through `rings`), professions, rating, the cached `hp` / `mn` / `armor` / `dps` / `res` / `sdmg`, rank, talents, glyphs, and autocast. Health, mana, armor, and speed are derived when the player spawns.

## One character per class

The reference allows 15 characters of any class, including duplicates (`wcmenus.inc` "Create New Character (Max 15)", and the class menu says "You may have multiple characters."). This port keeps one row per `(steamid64, class_id)`, so a player has at most the 9 classes. Choosing a class that already exists loads that row.
