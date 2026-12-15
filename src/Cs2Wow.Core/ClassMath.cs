namespace Cs2Wow.Core;

public readonly record struct Body(int Health, int Armor, float Speed, float Mana);

/// <summary>
/// Base attributes from data/spells/stats.txt (lines 1-65) spent by
/// source/wow/balancer.inc:172-257, then the pawn stats in vectors.inc:476-498.
/// Talents, items, stances, heroic, and premium are not applied.
/// </summary>
public static class ClassMath
{
    // Columns are str, agi, int, sta. The spend order is str, agi, sta, int (balancer.inc:239-255).
    private static readonly int[,] Ratios =
    {
        { 0, 0, 0, 0 },
        { 50, 0, 0, 50 },  // 1 Warrior  stats.txt:2-8
        { 23, 50, 0, 27 }, // 2 Rogue    stats.txt:10-16
        { 0, 0, 70, 30 },  // 3 Mage     stats.txt:17-23
        { 30, 0, 40, 30 }, // 4 Paladin  stats.txt:24-30
        { 0, 0, 65, 35 },  // 5 Priest   stats.txt:31-37
        { 10, 30, 30, 30 }, // 6 Shaman  stats.txt:38-44
        { 0, 0, 50, 50 },  // 7 Warlock  stats.txt:45-51
        { 50, 0, 0, 50 },  // 8 Death Knight stats.txt:52-58
        { 10, 42, 0, 24 }, // 9 Monk     stats.txt:59-65
    };

    public static (int Strength, int Agility, int Intellect, int Stamina) RatiosOf(int classId)
    {
        if (!WowClass.IsPlayerClass(classId)) return (0, 0, 0, 0);
        return (Ratios[classId, 0], Ratios[classId, 1], Ratios[classId, 2], Ratios[classId, 3]);
    }

    /// <summary>
    /// Reset to 1/1/1/1 and spend the whole pool. balancer.inc:172-183 and
    /// wcmenus.inc ResetPoints, which refunds every point above 1.
    /// </summary>
    public static void Spread(Hero hero)
    {
        if (!WowClass.IsPlayerClass(hero.ClassId)) return;
        hero.Strength = 1;
        hero.Agility = 1;
        hero.Intellect = 1;
        hero.Stamina = 1;
        var pool = LevelMath.PointPool(hero.Level);
        for (var i = 0; i < pool; i++)
        {
            switch (NextStat(hero))
            {
                case 0: hero.Strength++; break;
                case 1: hero.Agility++; break;
                case 2: hero.Stamina++; break;
                default: hero.Intellect++; break;
            }
        }

        hero.Unspent = 0;
    }

    /// <summary>balancer.inc:219-257. Ties keep the earlier stat.</summary>
    public static int NextStat(Hero hero)
    {
        var strength = hero.Strength;
        var agility = hero.Agility;
        var intellect = hero.Intellect;
        var stamina = hero.Stamina;
        if (strength == 0 || agility == 0 || intellect == 0 || stamina == 0)
        {
            strength++;
            agility++;
            intellect++;
            stamina++;
        }

        var (str, agi, inte, sta) = RatiosOf(hero.ClassId);
        var best = 0;
        var max = str / (double)strength;
        var agilityRatio = agi / (double)agility;
        if (agilityRatio > max)
        {
            max = agilityRatio;
            best = 1;
        }

        var staminaRatio = sta / (double)stamina;
        if (staminaRatio > max)
        {
            max = staminaRatio;
            best = 2;
        }

        if (inte / (double)intellect > max) best = 3;
        return best;
    }

    /// <summary>
    /// vectors.inc:476 MAXHP, :482-485 MAXMP, :489 ARMOR, :498 MOVESPEED.
    /// Health and armor are RoundToNearest (vectors.inc:655-660 and :719-722).
    /// Premium +5% health is omitted.
    /// </summary>
    public static Body BodyOf(Hero hero)
    {
        var health = LevelMath.Round(150 + hero.Stamina * 0.95 + hero.Level * 1.2);
        var armor = LevelMath.Round(hero.Agility / 3.0);
        var speed = 1f + hero.Agility / (float)(32.625 * hero.Level + 150);
        var mana = hero.ClassId is WowClass.Warrior or WowClass.Rogue or WowClass.DeathKnight or WowClass.Monk
            ? 100f
            : (float)(30 + hero.Level * 1.3 + hero.Intellect * 5);
        return new Body(health, armor, speed, mana);
    }
}
