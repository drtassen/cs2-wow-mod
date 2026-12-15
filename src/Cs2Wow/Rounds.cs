using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Utils;
using Cs2Wow.Core;

namespace Cs2Wow;

public sealed partial class Cs2WowPlugin
{
    [GameEventHandler]
    public HookResult OnSpawn(EventPlayerSpawn ev, GameEventInfo info)
    {
        var player = ev.Userid;
        if (!Human(player)) return HookResult.Continue;
        if (!_sessions.TryGetValue(player.SteamID.ToString(), out var session))
        {
            BeginLoad(player);
            return HookResult.Continue;
        }

        _slots[player.Slot] = player.SteamID.ToString();
        if (session.Ready && session.Account.Active != null)
            ApplySpawn(player, session.Account.Active);
        return HookResult.Continue;
    }

    // hooks.inc:986 PlayerKillXp, then :988 increments the victim's death streak.
    [GameEventHandler]
    public HookResult OnDeath(EventPlayerDeath ev, GameEventInfo info)
    {
        var victim = ev.Userid;
        var attacker = ev.Attacker;
        if (attacker != null && attacker.IsValid && victim != null && victim.IsValid
            && attacker != victim && attacker.Team != victim.Team)
        {
            var atk = SessionOf(attacker);
            if (atk is { Ready: true })
            {
                var victimLevel = SessionOf(victim)?.Account.Active?.Level ?? 1;
                var attackerLevel = atk.Account.Active?.Level ?? 1;
                var xp = AwardMath.KillXp(attackerLevel, victimLevel, atk.Account.Deaths, ev.Headshot, victim.IsBot, AwardMath.Roll());
                atk.Account.Deaths = 0;
                Give(attacker, atk.Account, xp, showGain: true, extra: null);
            }
        }

        if (attacker != null && attacker.IsValid && victim != null && victim.IsValid && attacker != victim)
        {
            var vic = SessionOf(victim);
            if (vic is { Ready: true }) vic.Account.Deaths++;
        }

        return HookResult.Continue;
    }

    // hooks.inc:2174 adds the hurt event's damage. The cap is applied at round end.
    [GameEventHandler]
    public HookResult OnHurt(EventPlayerHurt ev, GameEventInfo info)
    {
        var attacker = ev.Attacker;
        if (!Human(attacker) || ev.DmgHealth <= 0) return HookResult.Continue;
        var session = SessionOf(attacker);
        if (session is { Ready: true })
        {
            var next = (long)session.Account.Damage + ev.DmgHealth;
            session.Account.Damage = (int)Math.Min(next, AwardMath.DamageCap);
        }
        return HookResult.Continue;
    }

    // eventhooks.inc:216-236. Team win, then low-level, then damage XP.
    [GameEventHandler]
    public HookResult OnRoundEnd(EventRoundEnd ev, GameEventInfo info)
    {
        var winner = (int)ev.Winner;
        var (terrorists, counters) = CountTeams();
        foreach (var player in Utilities.GetPlayers())
        {
            var session = SessionOf(player);
            if (session is not { Ready: true }) continue;
            var hero = session.Account.Active;
            if (hero != null)
            {
                var team = (int)player.Team;
                if (winner is 2 or 3 && team == winner)
                {
                    var own = winner == 2 ? terrorists : counters;
                    var enemy = winner == 2 ? counters : terrorists;
                    Give(player, session.Account, AwardMath.TeamWinXp(hero.Level, own, enemy), showGain: true, extra: null);
                }

                if (team is 2 or 3 && hero.Level <= AwardMath.LowLevelCap)
                {
                    var bonus = AwardMath.LowLevelXp(hero.Level);
                    Give(player, session.Account, bonus, showGain: false, extra: $"You Gained: {bonus} XP for being low level");
                }

                var dealt = Math.Min(session.Account.Damage, AwardMath.DamageCap);
                if (dealt > 0)
                {
                    var bonus = AwardMath.DamageXp(dealt);
                    Give(player, session.Account, bonus, showGain: false, extra: $"You Gained: {bonus} XP for making {dealt} Total Damage");
                }
            }

            session.Account.Damage = 0;
        }

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlant(EventBombPlanted ev, GameEventInfo info) => Objective(ev.Userid, AwardMath.PlantXp);

    [GameEventHandler]
    public HookResult OnDefuse(EventBombDefused ev, GameEventInfo info) => Objective(ev.Userid, AwardMath.DefuseXp);

    [GameEventHandler]
    public HookResult OnHostage(EventHostageRescued ev, GameEventInfo info) => Objective(ev.Userid, AwardMath.HostageXp);

    private HookResult Objective(CCSPlayerController? player, Func<int, int> xpForLevel)
    {
        if (!Human(player)) return HookResult.Continue;
        var session = SessionOf(player);
        var hero = session?.Account.Active;
        if (session is not { Ready: true } || hero == null) return HookResult.Continue;
        Give(player, session.Account, xpForLevel(hero.Level), showGain: true, extra: null);
        return HookResult.Continue;
    }

    private Session? SessionOf(CCSPlayerController? player)
    {
        if (player == null || !player.IsValid || player.SteamID == 0) return null;
        return _sessions.TryGetValue(player.SteamID.ToString(), out var session) ? session : null;
    }

    private static (int Terrorists, int Counters) CountTeams()
    {
        var terrorists = 0;
        var counters = 0;
        foreach (var player in Utilities.GetPlayers())
        {
            if (!player.IsValid) continue;
            if (player.Team == CsTeam.Terrorist) terrorists++;
            else if (player.Team == CsTeam.CounterTerrorist) counters++;
        }

        return (terrorists, counters);
    }
}
