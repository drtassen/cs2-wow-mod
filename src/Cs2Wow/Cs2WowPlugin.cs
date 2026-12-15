using System.Diagnostics.CodeAnalysis;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Menu;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Cs2Wow.Core;
using Microsoft.Extensions.Logging;

namespace Cs2Wow;

[MinimumApiVersion(80)]
public sealed partial class Cs2WowPlugin : BasePlugin, IPluginConfig<WowConfig>
{
    private ISqlDatabase _db = new UnavailableDatabase("sqlite", "not loaded");
    private string _dbState = "not started";
    private bool _closed;
    private bool _saving;
    private Task _inflight = Task.CompletedTask;
    private int _token;
    private readonly Dictionary<string, Account> _pending = [];
    private readonly Dictionary<string, Session> _sessions = [];
    private readonly Dictionary<int, string> _slots = [];

    public override string ModuleName => "Cs2Wow";
    public override string ModuleVersion => "0.2.0";
    public override string ModuleAuthor => "Cs2Wow";
    public override string ModuleDescription => "Counter-Strike 2 port of wowmod. Classes, levels, and base stats.";
    public WowConfig Config { get; set; } = new();

    private sealed class Session
    {
        public required Account Account { get; init; }
        public bool Ready { get; set; }
        public int Token { get; set; }
    }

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

        AddTimer(120f, SaveLoaded, TimerFlags.REPEAT);
        RegisterListener<Listeners.OnClientPutInServer>(OnJoin);
        RegisterListener<Listeners.OnClientDisconnect>(OnLeave);
        RegisterListener<Listeners.OnMapStart>(_ =>
        {
            foreach (var session in _sessions.Values)
            {
                session.Account.Deaths = 0;
                session.Account.Damage = 0;
            }
        });

        // hooks.inc:172-192. css_ is what players type as ! or /.
        foreach (var name in new[] { "css_wowmenu", "css_wcmenu", "css_wcs", "css_wcsmenu", "css_rpgmenu", "css_rpg", "css_wc3menu", "css_wc3" })
            AddCommand(name, "Open the WoW menu", OnMenu);
        AddCommand("css_changerace", "Change character", OnChange);
        AddCommand("css_changeclass", "Change character", OnChange);
    }

    public override void Unload(bool hotReload)
    {
        _closed = true;
        var latest = _sessions.Values.Where(session => session.Ready).Select(session => session.Account.Copy()).ToList();
        try
        {
            _inflight.ContinueWith(_ => GameStore.SaveAll(_db, latest)).Unwrap().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Logger.LogError("Cs2Wow unload save failed: {Error}", SqlDatabase.PublicError(ex));
        }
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
        if (ok)
        {
            try
            {
                await GameStore.Ensure(_db).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                ok = false;
                Logger.LogError("Cs2Wow schema failed: {Error}", SqlDatabase.PublicError(ex));
            }
        }

        var error = _db.LastError;
        Server.NextWorldUpdate(() =>
        {
            _dbState = ok ? "open" : "failed";
            if (!ok)
            {
                Logger.LogError("Cs2Wow database open failed: {Error}", error);
                return;
            }

            Logger.LogInformation("Cs2Wow {Version} database open ({Provider}).", ModuleVersion, _db.Provider);
            foreach (var player in Utilities.GetPlayers())
                BeginLoad(player);
        });
    }

    private void OnJoin(int slot)
    {
        var player = Utilities.GetPlayerFromSlot(slot);
        if (player != null) BeginLoad(player);
    }

    private void OnLeave(int slot)
    {
        if (!_slots.TryGetValue(slot, out var steam))
        {
            var player = Utilities.GetPlayerFromSlot(slot);
            if (player != null && player.IsValid && player.SteamID != 0)
                steam = player.SteamID.ToString();
        }

        _slots.Remove(slot);
        if (steam == null || !_sessions.Remove(steam, out var session)) return;
        session.Token = -1;
        if (session.Ready) RequestSave(session.Account);
    }

    private void BeginLoad(CCSPlayerController player)
    {
        if (!Human(player)) return;
        var steam = player.SteamID.ToString();
        _slots[player.Slot] = steam;
        if (_sessions.TryGetValue(steam, out var existing) && existing.Ready)
        {
            existing.Account.Name = TrimName(player.PlayerName);
            return;
        }

        var token = ++_token;
        _sessions[steam] = new Session
        {
            Account = new Account { SteamId = steam, Name = TrimName(player.PlayerName) },
            Token = token,
        };
        _ = LoadSession(steam, token);
    }

    private async Task LoadSession(string steam, int token)
    {
        Account? loaded = null;
        string? error = null;
        try
        {
            loaded = await GameStore.Load(_db, steam).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            error = SqlDatabase.PublicError(ex);
        }

        Server.NextWorldUpdate(() => Adopt(steam, token, loaded, error));
    }

    private void Adopt(string steam, int token, Account? loaded, string? error)
    {
        if (!_sessions.TryGetValue(steam, out var session) || session.Token != token) return;
        if (error != null)
        {
            Logger.LogError("Cs2Wow load failed for {Steam}: {Error}", steam, error);
            return;
        }

        if (loaded != null)
        {
            session.Account.Name = loaded.Name.Length == 0 ? session.Account.Name : loaded.Name;
            session.Account.ActiveClass = loaded.ActiveClass;
            session.Account.Heroes.Clear();
            session.Account.Heroes.AddRange(loaded.Heroes);
            foreach (var hero in session.Account.Heroes) ClassMath.Spread(hero);
        }

        session.Ready = true;
        var player = Find(steam);
        if (player == null) return;
        if (session.Account.Active == null)
            OpenClassChoose(player, missingOnly: false);
        else if (player.PawnIsAlive)
            ApplySpawn(player, session.Account.Active);
    }

    private void SaveLoaded()
    {
        if (_closed || _dbState != "open") return;
        foreach (var session in _sessions.Values)
            if (session.Ready) RequestSave(session.Account);
    }

    private void RequestSave(Account account)
    {
        if (_closed || _dbState != "open") return;
        _pending[account.SteamId] = account.Copy();
        Pump();
    }

    private void Pump()
    {
        if (_saving || _pending.Count == 0) return;
        _saving = true;
        var batch = _pending.Values.ToList();
        _pending.Clear();
        _inflight = Flush(batch);
    }

    private async Task Flush(List<Account> batch)
    {
        try
        {
            await GameStore.SaveAll(_db, batch).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            var error = SqlDatabase.PublicError(ex);
            Server.NextWorldUpdate(() =>
            {
                if (!_closed) Logger.LogError("Cs2Wow save failed: {Error}", error);
            });
        }

        Server.NextWorldUpdate(() =>
        {
            _saving = false;
            if (!_closed) Pump();
        });
    }

    private void Give(CCSPlayerController player, Account account, int amount, bool showGain, string? extra)
    {
        var hero = account.Active;
        if (hero == null) return;
        if (amount <= 0)
        {
            if (extra != null) Say(player, extra);
            return;
        }
        var result = hero.Grant(amount);
        if (result.Converted > 0)
            Say(player, $"Your XP is converted to {result.Converted} silver due to being maximum level.");
        if (result.Levels > 0)
        {
            Announce($"{player.PlayerName} has leveled up to {result.Level} level.");
            Say(player, $"You have new silver {result.SilverGained} total {result.Silver} and {hero.Unspent} unused points.");
        }

        if (showGain)
            Say(player, $"XP Gained: {result.Gained}+ XP Quota: {result.Xp}/{result.Required}");
        if (extra != null) Say(player, extra);
        RequestSave(account);
    }

    private void ApplySpawn(CCSPlayerController player, Hero hero)
    {
        ClassMath.Spread(hero);
        var pawn = player.PlayerPawn.Value;
        if (pawn == null || !pawn.IsValid) return;
        var body = ClassMath.BodyOf(hero);
        // offsets.inc:232-238 writes full health as game health 100.
        pawn.Health = 100;
        pawn.MaxHealth = 100;
        Utilities.SetStateChanged(pawn, "CBaseEntity", "m_iHealth");
        // vectors.inc:2687 m_flLaggedMovementValue. CS2 exposes that as VelocityModifier.
        pawn.VelocityModifier = body.Speed;
        Utilities.SetStateChanged(pawn, "CCSPlayerPawn", "m_flVelocityModifier");
        Say(player, $"Your Level: {hero.Level} ({hero.Xp}/{LevelMath.Required(hero.Level)})");
        Say(player, $"HP {body.Health} Armor {body.Armor} Speed {body.Speed:0.00}");
    }

    private void OpenMenu(CCSPlayerController player, string title, IReadOnlyList<(string Label, Action<CCSPlayerController> Select)> items)
    {
        if (items.Count == 0) return;
        try
        {
            var menu = new CenterHtmlMenu(title, this);
            foreach (var item in items)
            {
                var select = item.Select;
                menu.AddMenuOption(item.Label, (who, _) =>
                {
                    if (Human(who)) select(who);
                });
            }

            menu.Open(player);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "CenterHtmlMenu failed, using the chat menu.");
            var menu = new ChatMenu(title);
            foreach (var item in items)
            {
                var select = item.Select;
                menu.AddMenuOption(item.Label, (who, _) =>
                {
                    if (Human(who)) select(who);
                });
            }

            menu.Open(player);
        }
    }

    private Session? ReadySession(CCSPlayerController player)
    {
        if (!Human(player)) return null;
        return _sessions.TryGetValue(player.SteamID.ToString(), out var session) && session.Ready ? session : null;
    }

    private static void Say(CCSPlayerController player, string text)
    {
        if (!player.IsValid) return;
        player.PrintToChat($" {ChatColors.Gold}[WoW]{ChatColors.Default} {text}");
    }

    private static void Announce(string text)
    {
        foreach (var player in Utilities.GetPlayers())
            if (player.IsValid && !player.IsBot) Say(player, text);
    }

    private static CCSPlayerController? Find(string steam)
    {
        if (!ulong.TryParse(steam, out var id)) return null;
        var player = Utilities.GetPlayerFromSteamId64(id);
        return Human(player) ? player : null;
    }

    private static bool Human([NotNullWhen(true)] CCSPlayerController? player)
        => player is { IsValid: true, IsBot: false } && player.SteamID != 0;

    private static string TrimName(string? name)
    {
        name ??= "";
        return name.Length <= 64 ? name : name[..64];
    }
}
