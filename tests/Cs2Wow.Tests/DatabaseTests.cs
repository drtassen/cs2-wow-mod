using Cs2Wow.Core;

namespace Cs2Wow.Tests;

public class DatabaseTests
{
    [Fact]
    public async Task Sqlite_ExecutesAndReadsWithoutABuiltInSchema()
    {
        var dir = Directory.CreateTempSubdirectory("cs2wow-");
        try
        {
            var db = SqlDatabaseFactory.Create("sqlite", Path.Combine(dir.FullName, "t.db"), null);
            Assert.Equal("sqlite", db.Provider);
            Assert.True(await db.OpenAsync());
            Assert.True(db.IsOpen);
            Assert.Null(db.LastError);

            await db.ExecuteAsync("CREATE TABLE note (id INTEGER PRIMARY KEY, body TEXT NULL)");
            Assert.Equal(1, await db.ExecuteAsync(
                "INSERT INTO note (id, body) VALUES (@id, @body)",
                ("@id", 1),
                ("@body", "Æøå")));
            await db.ExecuteAsync("INSERT INTO note (id, body) VALUES (@id, @body)", ("@id", 2), ("@body", null));

            var rows = await db.QueryAsync("SELECT id, body FROM note ORDER BY id");
            Assert.Equal(2, rows.Count);
            Assert.Equal(1L, Convert.ToInt64(rows[0][0]));
            Assert.Equal("Æøå", rows[0][1]);
            Assert.Null(rows[1][1]);
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public async Task Sqlite_RecordsTheErrorAndRethrows()
    {
        var dir = Directory.CreateTempSubdirectory("cs2wow-");
        try
        {
            var db = SqlDatabaseFactory.Create("sqlite", Path.Combine(dir.FullName, "t.db"), null);
            var ex = await Assert.ThrowsAnyAsync<Exception>(() => db.ExecuteAsync("THIS IS NOT SQL"));
            Assert.Contains(ex.GetType().Name, db.LastError);
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public async Task MysqlWithoutConnection_StaysClosed()
    {
        var db = SqlDatabaseFactory.Create("mysql", "ignored.db", "  ");
        Assert.Equal("mysql", db.Provider);
        Assert.False(await db.OpenAsync());
        Assert.False(db.IsOpen);
        Assert.Contains("empty", db.LastError);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.QueryAsync("SELECT 1"));
    }

    [Fact]
    public void PublicError_RedactsPassword()
    {
        var msg = SqlDatabase.PublicError(new InvalidOperationException("Server=db;Password=secret;User ID=a"));
        Assert.DoesNotContain("secret", msg);
        Assert.Contains("Password=(redacted)", msg);
    }
}
