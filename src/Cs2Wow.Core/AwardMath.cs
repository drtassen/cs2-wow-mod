namespace Cs2Wow.Core;

/// <summary>
/// XP amounts from source/wow/xpgaining.inc and source/wow/hooks.inc.
/// Every rate is the master configs/wow/wow.ini default. Temp_XPRate is 1
/// (source/wow/tempSettings.inc:158). SERVER_LEVEL_POLICY is 0 (wow.ini:87),
/// so a bot victim uses BOT_NORMAL_RATE 0.85 (wow.ini:43) rather than 1.5.
/// </summary>
public static class AwardMath
{
    public const double GlobalXp = 0.7;          // wow.ini:47
    public const double Kill = 1.2;              // wow.ini:120
    public const double Spree = 0.45;            // wow.ini:121
    public const double Headshot = 1.1;          // wow.ini:122
    public const double DamageRate = 0.16;       // wow.ini:123
    public const double HealingRate = 2.4;       // wow.ini:124
    public const double TeamWin = 1.5;           // wow.ini:125
    public const int BombPlanted = 4;            // wow.ini:128
    public const int BombDefused = 4;            // wow.ini:129
    public const int HostageRescued = 2;         // wow.ini:130
    public const double BotNormal = 0.85;        // wow.ini:43
    public const int LowLevelCap = 52;           // xpgaining.inc:35
    public const int DamageCap = 100000;         // eventhooks.inc:227

    /// <summary>
    /// xpgaining.inc:327-344. <paramref name="roll"/> is GetRandomFloat(0.85, 1.2).
    /// The low-level term is added (line 343), and a non-positive level gap becomes 1 (line 340).
    /// </summary>
    public static int KillXp(int attackerLevel, int victimLevel, int attackerDeaths, bool headshot, bool victimIsBot, double roll)
    {
        var worth = LevelMath.Ceil(
            (200 + Math.Pow(victimLevel, 1.45)) * Kill * (1 + Spree * attackerDeaths) * roll * GlobalXp);
        if (victimIsBot) worth = LevelMath.Round(BotNormal * worth);
        if (headshot) worth = LevelMath.Round(Headshot * worth);
        var gap = victimLevel - attackerLevel;
        if (gap <= 0) gap = 1;
        worth += LevelMath.Ceil(worth * (1 + gap / 20.0));
        return worth;
    }

    /// <summary>SourceMod GetRandomFloat(0.85, 1.2), xpgaining.inc:329.</summary>
    public static double Roll() => 0.85 + Random.Shared.NextDouble() * 0.35;

    /// <summary>
    /// xpgaining.inc:18 and :347-366. Own count of 0 would divide by zero in the reference;
    /// that grants nothing here.
    /// </summary>
    public static int TeamWinXp(int level, int ownCount, int enemyCount)
    {
        if (ownCount <= 0) return 0;
        var ratio = enemyCount / (double)ownCount;
        return LevelMath.Round(ratio * (2 + level) * TeamWin * GlobalXp);
    }

    /// <summary>xpgaining.inc:37. Zero above level 52.</summary>
    public static int LowLevelXp(int level)
    {
        if (level > LowLevelCap) return 0;
        return LevelMath.Round((10 + level * 2.5) * GlobalXp);
    }

    /// <summary>xpgaining.inc:135.</summary>
    public static int DamageXp(int damage) => LevelMath.Round(damage * DamageRate * GlobalXp);

    /// <summary>xpgaining.inc:50. No heal event exists until spells are ported.</summary>
    public static int HealingXp(int healed) => LevelMath.Round(healed * HealingRate * GlobalXp);

    /// <summary>hooks.inc:864. 20 + level * 4 * 0.7.</summary>
    public static int PlantXp(int level) => LevelMath.Round(20 + level * BombPlanted * GlobalXp);

    /// <summary>hooks.inc:880.</summary>
    public static int DefuseXp(int level) => LevelMath.Round(25 + level * BombDefused * GlobalXp);

    /// <summary>hooks.inc:891.</summary>
    public static int HostageXp(int level) => LevelMath.Round(10 + level * HostageRescued * GlobalXp);
}
