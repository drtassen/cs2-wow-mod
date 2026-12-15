using System.Data.Common;
using Microsoft.Data.Sqlite;
using MySqlConnector;

namespace Cs2Wow.Core;

public enum DbKind
{
    Sqlite,
    MySql,
}

public interface ISqlDatabase
{
    string Provider { get; }
    DbKind Kind { get; }
    bool IsOpen { get; }
    string? LastError { get; }
    Task<bool> OpenAsync(CancellationToken cancellationToken = default);
    Task<int> ExecuteAsync(string sql, params (string Name, object? Value)[] args);
    Task<IReadOnlyList<IReadOnlyList<object?>>> QueryAsync(string sql, params (string Name, object? Value)[] args);
}

public static class SqlDatabaseFactory
{
    public const string ConnectionEnv = "WOW_DB_CONN";

    public static ISqlDatabase Create(string? dbType, string sqlitePath, string? connectionString)
    {
        if (string.Equals(dbType?.Trim(), "mysql", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                return new UnavailableDatabase("mysql", "MySQL selected but the connection string is empty");
            return new SqlDatabase(DbKind.MySql, () => new MySqlConnection(connectionString));
        }

        EnsureSqlite();
        var directory = Path.GetDirectoryName(sqlitePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var cs = new SqliteConnectionStringBuilder
        {
            DataSource = sqlitePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
            Pooling = false,
        };
        return new SqlDatabase(DbKind.Sqlite, () => new SqliteConnection(cs.ToString()));
    }

    private static int _sqliteReady;

    public static void EnsureSqlite()
    {
        if (Interlocked.Exchange(ref _sqliteReady, 1) == 1) return;
        try
        {
            SQLitePCL.Batteries_V2.Init();
        }
        catch
        {
            Interlocked.Exchange(ref _sqliteReady, 0);
            throw;
        }
    }
}

public sealed class UnavailableDatabase : ISqlDatabase
{
    public UnavailableDatabase(string provider, string error)
    {
        Provider = provider;
        LastError = error;
    }

    public string Provider { get; }
    public DbKind Kind => Provider == "mysql" ? DbKind.MySql : DbKind.Sqlite;
    public bool IsOpen => false;
    public string? LastError { get; }
    public Task<bool> OpenAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);
    public Task<int> ExecuteAsync(string sql, params (string Name, object? Value)[] args)
        => throw new InvalidOperationException(LastError);
    public Task<IReadOnlyList<IReadOnlyList<object?>>> QueryAsync(string sql, params (string Name, object? Value)[] args)
        => throw new InvalidOperationException(LastError);
}

public sealed class SqlDatabase : ISqlDatabase
{
    private readonly Func<DbConnection> _connect;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public SqlDatabase(DbKind kind, Func<DbConnection> connect)
    {
        Kind = kind;
        Provider = kind == DbKind.MySql ? "mysql" : "sqlite";
        _connect = connect;
    }

    public string Provider { get; }
    public DbKind Kind { get; }
    public bool IsOpen { get; private set; }
    public string? LastError { get; private set; }

    public async Task<bool> OpenAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var conn = _connect();
            await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT 1";
            await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            IsOpen = true;
            LastError = null;
            return true;
        }
        catch (Exception ex)
        {
            IsOpen = false;
            LastError = PublicError(ex);
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task<int> ExecuteAsync(string sql, params (string Name, object? Value)[] args)
        => Run(async (conn, ct) =>
        {
            await using var cmd = Bind(conn, sql, args);
            return await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        });

    public Task<IReadOnlyList<IReadOnlyList<object?>>> QueryAsync(string sql, params (string Name, object? Value)[] args)
        => Run<IReadOnlyList<IReadOnlyList<object?>>>(async (conn, ct) =>
        {
            await using var cmd = Bind(conn, sql, args);
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            var rows = new List<IReadOnlyList<object?>>();
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var values = new object?[reader.FieldCount];
                for (var i = 0; i < values.Length; i++)
                    values[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                rows.Add(values);
            }
            return rows;
        });

    private async Task<T> Run<T>(Func<DbConnection, CancellationToken, Task<T>> work, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var conn = _connect();
            await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
            var result = await work(conn, cancellationToken).ConfigureAwait(false);
            LastError = null;
            return result;
        }
        catch (Exception ex)
        {
            LastError = PublicError(ex);
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static DbCommand Bind(DbConnection conn, string sql, (string Name, object? Value)[] args)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.CommandTimeout = 15;
        foreach (var (name, value) in args)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
        return cmd;
    }

    public static string PublicError(Exception ex)
    {
        var msg = ex.GetType().Name + ": " + ex.Message.ReplaceLineEndings(" ");
        var cut = msg.IndexOf("Password=", StringComparison.OrdinalIgnoreCase);
        if (cut >= 0) msg = msg[..cut] + "Password=(redacted)";
        return msg.Length > 240 ? msg[..240] : msg;
    }
}
