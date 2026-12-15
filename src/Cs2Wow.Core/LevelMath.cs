namespace Cs2Wow.Core;

public readonly record struct Progress(
    int Gained,
    int Xp,
    int Required,
    int Level,
    int Levels,
    int SilverGained,
    int Silver,
    int Converted);

/// <summary>
/// XP curve from source/wow/systems.inc. Rates are the master wow.ini defaults
/// (configs/wow/wow.ini:91 SERVER_80, :117-123, :47 GLOBAL_XP is not used here).
/// </summary>
public static class LevelMath
{
    public const int Cap = 80;                 // wow.ini:91 SERVER_80 "1", comment at wow.ini:40
    public const int ConvertAt = 10000;        // systems.inc:350
    public const double MoneyRatio = 0.005;    // wow.ini:117 EXP_MONEY_RATIO
    public const int MinimumRequired = 50;     // wow.ini:119 EXP_START, applied by wcSetReqXp systems.inc:794

    /// <summary>
    /// systems.inc:908-926 _getReqXp, then systems.inc:794 clamps below EXP_START.
    /// The notes at systems.inc:898 ("261780") and :905 ("413614") describe an older
    /// curve (systems.inc:921). This function follows the code that is there now.
    /// </summary>
    public static int Required(int level)
    {
        var band = level % 4;
        var step = level / 4; // RoundToFloor(amount/4) for a non-negative int
        var modifier = band switch
        {
            1 => 0.22,
            2 => 0.28,
            3 => 0.30,
            _ => 0.20,
        };
        var req = Math.Pow(1.49, step);
        if (level >= Cap) req *= 1.25;
        var value = Ceil(500.0 * req * modifier);
        return value < MinimumRequired ? MinimumRequired : value;
    }

    /// <summary>
    /// systems.inc:325-376 wcGiveXp, with the level loop stopped at 80.
    /// Master’s while (systems.inc:367) can walk past 80 inside one grant.
    /// SERVER_80 is on, and the level cap for this port is 80, so leftover
    /// XP at 80 is converted once it reaches 10000 (systems.inc:346-360).
    /// Silver for the new levels is systems.inc:858-863.
    /// </summary>
    public static Progress Apply(Hero hero, int gained)
    {
        if (hero.ClassId <= 0 || gained <= 0)
            return new Progress(0, hero.Xp, Required(Math.Max(hero.Level, 1)), hero.Level, 0, 0, hero.Silver, 0);

        var startLevel = hero.Level;
        var startSilver = hero.Silver;
        var amount = hero.Xp + gained;
        var converted = 0;

        if (hero.Level >= Cap && amount >= ConvertAt)
        {
            converted = Round(amount * MoneyRatio);
            hero.Silver += converted;
            amount = 1;
        }
        else
        {
            var silver = 0;
            while (hero.Level < Cap && amount >= Required(hero.Level))
            {
                amount -= Required(hero.Level);
                hero.Level++;
                silver = Round(silver + Math.Pow(1.4, Math.Min(hero.Level, Cap) / 4) * 3.8);
            }

            hero.Silver += silver;
            if (hero.Level >= Cap && amount >= ConvertAt)
            {
                converted = Round(amount * MoneyRatio);
                hero.Silver += converted;
                amount = 1;
            }
        }

        if (amount < 0) amount = 0;
        hero.Xp = amount;
        return new Progress(
            gained,
            hero.Xp,
            Required(hero.Level),
            hero.Level,
            hero.Level - startLevel,
            hero.Silver - startSilver,
            hero.Silver,
            converted);
    }

    /// <summary>systems.inc:815-822 plus the 20 creation points (wowmod.sql:549).</summary>
    public static int PointPool(int level)
    {
        var points = 20;
        for (var reached = 2; reached <= level; reached++)
        {
            points++;
            if (reached <= 30) points++;
            if (reached % 4 == 0) points++;
        }

        return points;
    }

    public static int Ceil(double value) => (int)Math.Ceiling(value);

    public static int Round(double value) => (int)Math.Floor(value + 0.5);
}
