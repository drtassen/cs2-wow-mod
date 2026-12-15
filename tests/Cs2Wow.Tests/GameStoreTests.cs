using Cs2Wow.Core;

namespace Cs2Wow.Tests;

public class GameStoreTests
{
    [Fact]
    public async Task Sqlite_RoundTripsOneCharacterPerClass()
    {
        var dir = Directory.CreateTempSubdirectory("cs2wow-store-");
        try
        {
            var db = SqlDatabaseFactory.Create("sqlite", Path.Combine(dir.FullName, "t.db"), null);
            Assert.True(await db.OpenAsync());
            await GameStore.Ensure(db);

            var columns = await db.QueryAsync("PRAGMA table_info(characters)");
            var names = columns.Select(row => (string)row[1]!).ToList();
            Assert.Contains("class_id", names);
            Assert.Contains("silver", names);
            Assert.Contains("inte", names);
            Assert.DoesNotContain(names, name => name.StartsWith("character"));

            var warrior = Hero.Create(WowClass.Warrior);
            warrior.Grant(110);
            var mage = Hero.Create(WowClass.Mage);
            var account = new Account { SteamId = "76561198000000000", Name = "Æøå", ActiveClass = WowClass.Mage };
            account.Heroes.Add(warrior);
            account.Heroes.Add(mage);
            await GameStore.Save(db, account);

            account.ActiveClass = WowClass.Warrior;
            account.Heroes.RemoveAll(hero => hero.ClassId == WowClass.Mage);
            await GameStore.Save(db, account);

            var loaded = await GameStore.Load(db, account.SteamId);
            Assert.NotNull(loaded);
            Assert.Equal("Æøå", loaded.Name);
            Assert.Equal(WowClass.Warrior, loaded.ActiveClass);
            var only = Assert.Single(loaded.Heroes);
            Assert.Equal(WowClass.Warrior, only.ClassId);
            Assert.Equal(2, only.Level);
            Assert.Equal(0, only.Xp);
            Assert.Equal(4, only.Silver);
            Assert.Equal(only.Strength, warrior.Strength);
        }
        finally
        {
            dir.Delete(true);
        }
    }
}
