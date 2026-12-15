using Microsoft.Extensions.Logging;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using Cs2Wow.Core;

namespace Cs2Wow;

[MinimumApiVersion(80)]
public sealed class Cs2WowPlugin : BasePlugin, IPluginConfig<WowConfig>
{
    private ISqlDatabase _db = new UnavailableDatabase("sqlite", "not loaded");
    private string _dbState = "not started";

    public override string ModuleName => "Cs2Wow";
    public override string ModuleVersion => "0.1.0";
    public override string ModuleAuthor => "Cs2Wow";
    public override string ModuleDescription => "Counter-Strike 2 port of wowmod. Infrastructure only.";
    public WowConfig Config { get; set; } = new();

    public void OnConfigParsed(WowConfig config)
    {
        config.DatabaseType = config.DatabaseType?.Trim().Equals("mysql", StringComparison.OrdinalIgnoreCase) == true
            ? "mysql"
            : "sqlite";
        config.DatabaseConnection ??= "";
        Config = config;
    }

    public override void Load(bool hotReload)
    {
        var path = Path.Combine(ModuleDirectory, "wow.db");
        Directory.CreateDirectory(ModuleDirectory);
        var connection = Environment.GetEnvironmentVariable(SqlDatabaseFactory.ConnectionEnv);
        if (string.IsNullOrWhiteSpace(connection)) connection = Config.DatabaseConnection;
        _db = SqlDatabaseFactory.Create(Config.DatabaseType, path, connection);
        _dbState = "opening";
        _ = OpenAndReport();
    }

    [ConsoleCommand("css_wow_status", "Show Cs2Wow status")]
    [RequiresPermissions("@css/generic")]
    public void StatusCommand(CCSPlayerController? player, CommandInfo info)
    {
        var error = string.IsNullOrEmpty(_db.LastError) ? "none" : _db.LastError;
        info.ReplyToCommand($"Cs2Wow {ModuleVersion} | db {_db.Provider} {_dbState} | last db error: {error}");
    }

    private async Task OpenAndReport()
    {
        var ok = await _db.OpenAsync().ConfigureAwait(false);
        var error = _db.LastError;
        Server.NextWorldUpdate(() =>
        {
            _dbState = ok ? "open" : "failed";
            if (ok)
                Logger.LogInformation("Cs2Wow {Version} database open ({Provider}).", ModuleVersion, _db.Provider);
            else
                Logger.LogError("Cs2Wow database open failed: {Error}", error);
        });
    }
}
