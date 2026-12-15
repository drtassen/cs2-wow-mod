namespace Cs2Wow.Core;

/// <summary>
/// Accounts and one character per class. The column mapping is docs/db.md.
/// </summary>
public static class GameStore
{
    public static async Task Ensure(ISqlDatabase db)
    {
        if (db.Kind == DbKind.MySql)
        {
            await db.ExecuteAsync(
                """
                CREATE TABLE IF NOT EXISTS accounts (
                  steamid64 VARCHAR(20) NOT NULL,
                  name VARCHAR(64) NOT NULL,
                  active_class INT NULL,
                  last_seen BIGINT NOT NULL,
                  PRIMARY KEY (steamid64)
                )
                """);
            await db.ExecuteAsync(
                """
                CREATE TABLE IF NOT EXISTS characters (
                  steamid64 VARCHAR(20) NOT NULL,
                  class_id INT NOT NULL,
                  level INT NOT NULL,
                  xp INT NOT NULL,
                  silver INT NOT NULL,
                  str INT NOT NULL,
                  agi INT NOT NULL,
                  inte INT NOT NULL,
                  sta INT NOT NULL,
                  unspent INT NOT NULL,
                  PRIMARY KEY (steamid64, class_id)
                )
                """);
            return;
        }

        await db.ExecuteAsync(
            """
            CREATE TABLE IF NOT EXISTS accounts (
              steamid64 TEXT NOT NULL PRIMARY KEY,
              name TEXT NOT NULL,
              active_class INTEGER NULL,
              last_seen INTEGER NOT NULL
            )
            """);
        await db.ExecuteAsync(
            """
            CREATE TABLE IF NOT EXISTS characters (
              steamid64 TEXT NOT NULL,
              class_id INTEGER NOT NULL,
              level INTEGER NOT NULL,
              xp INTEGER NOT NULL,
              silver INTEGER NOT NULL,
              str INTEGER NOT NULL,
              agi INTEGER NOT NULL,
              inte INTEGER NOT NULL,
              sta INTEGER NOT NULL,
              unspent INTEGER NOT NULL,
              PRIMARY KEY (steamid64, class_id)
            )
            """);
    }

    public static async Task<Account?> Load(ISqlDatabase db, string steamId)
    {
        var accounts = await db.QueryAsync(
            "SELECT name, active_class FROM accounts WHERE steamid64 = @id",
            ("@id", steamId));
        if (accounts.Count == 0) return null;

        var account = new Account
        {
            SteamId = steamId,
            Name = accounts[0][0] as string ?? "",
            ActiveClass = Int(accounts[0][1]),
        };
        var rows = await db.QueryAsync(
            """
            SELECT class_id, level, xp, silver, str, agi, inte, sta, unspent
            FROM characters WHERE steamid64 = @id ORDER BY class_id
            """,
            ("@id", steamId));
        foreach (var row in rows)
        {
            account.Heroes.Add(new Hero
            {
                ClassId = Int(row[0]),
                Level = Int(row[1]),
                Xp = Int(row[2]),
                Silver = Int(row[3]),
                Strength = Int(row[4]),
                Agility = Int(row[5]),
                Intellect = Int(row[6]),
                Stamina = Int(row[7]),
                Unspent = Int(row[8]),
            });
        }

        if (account.Active == null) account.ActiveClass = 0;
        return account;
    }

    public static async Task Save(ISqlDatabase db, Account account)
    {
        var upsertAccount = db.Kind == DbKind.MySql
            ? """
              INSERT INTO accounts (steamid64, name, active_class, last_seen)
              VALUES (@id, @name, @class, @seen)
              ON DUPLICATE KEY UPDATE name = @name, active_class = @class, last_seen = @seen
              """
            : """
              INSERT INTO accounts (steamid64, name, active_class, last_seen)
              VALUES (@id, @name, @class, @seen)
              ON CONFLICT(steamid64) DO UPDATE SET name = @name, active_class = @class, last_seen = @seen
              """;
        await db.ExecuteAsync(
            upsertAccount,
            ("@id", account.SteamId),
            ("@name", account.Name),
            ("@class", account.ActiveClass == 0 ? null : account.ActiveClass),
            ("@seen", DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

        var upsertHero = db.Kind == DbKind.MySql
            ? """
              INSERT INTO characters (steamid64, class_id, level, xp, silver, str, agi, inte, sta, unspent)
              VALUES (@id, @class, @level, @xp, @silver, @str, @agi, @inte, @sta, @unspent)
              ON DUPLICATE KEY UPDATE level = @level, xp = @xp, silver = @silver,
                str = @str, agi = @agi, inte = @inte, sta = @sta, unspent = @unspent
              """
            : """
              INSERT INTO characters (steamid64, class_id, level, xp, silver, str, agi, inte, sta, unspent)
              VALUES (@id, @class, @level, @xp, @silver, @str, @agi, @inte, @sta, @unspent)
              ON CONFLICT(steamid64, class_id) DO UPDATE SET
                level = @level, xp = @xp, silver = @silver,
                str = @str, agi = @agi, inte = @inte, sta = @sta, unspent = @unspent
              """;
        foreach (var hero in account.Heroes)
        {
            await db.ExecuteAsync(
                upsertHero,
                ("@id", account.SteamId),
                ("@class", hero.ClassId),
                ("@level", hero.Level),
                ("@xp", hero.Xp),
                ("@silver", hero.Silver),
                ("@str", hero.Strength),
                ("@agi", hero.Agility),
                ("@inte", hero.Intellect),
                ("@sta", hero.Stamina),
                ("@unspent", hero.Unspent));
        }

        if (account.Heroes.Count == 0)
        {
            await db.ExecuteAsync("DELETE FROM characters WHERE steamid64 = @id", ("@id", account.SteamId));
            return;
        }

        var keep = string.Join(",", account.Heroes.Select(hero => hero.ClassId));
        await db.ExecuteAsync(
            $"DELETE FROM characters WHERE steamid64 = @id AND class_id NOT IN ({keep})",
            ("@id", account.SteamId));
    }

    public static async Task SaveAll(ISqlDatabase db, IReadOnlyList<Account> accounts)
    {
        foreach (var account in accounts)
            await Save(db, account).ConfigureAwait(false);
    }

    private static int Int(object? value) => value == null || value is DBNull ? 0 : Convert.ToInt32(value);
}
