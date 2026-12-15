using Cs2Wow.Core;

namespace Cs2Wow.Tests;

public class ClassMathTests
{
    [Fact(DisplayName = "stats.txt:2-65 class ratios")]
    public void RatiosMatchTheFile()
    {
        Assert.Equal((50, 0, 0, 50), ClassMath.RatiosOf(WowClass.Warrior));
        Assert.Equal((23, 50, 0, 27), ClassMath.RatiosOf(WowClass.Rogue));
        Assert.Equal((0, 0, 70, 30), ClassMath.RatiosOf(WowClass.Mage));
        Assert.Equal((30, 0, 40, 30), ClassMath.RatiosOf(WowClass.Paladin));
        Assert.Equal((0, 0, 65, 35), ClassMath.RatiosOf(WowClass.Priest));
        Assert.Equal((10, 30, 30, 30), ClassMath.RatiosOf(WowClass.Shaman));
        Assert.Equal((0, 0, 50, 50), ClassMath.RatiosOf(WowClass.Warlock));
        Assert.Equal((50, 0, 0, 50), ClassMath.RatiosOf(WowClass.DeathKnight));
        Assert.Equal((10, 42, 0, 24), ClassMath.RatiosOf(WowClass.Monk));
    }

    [Fact(DisplayName = "balancer.inc:219 level 1 warrior spends 20 points to 11/1/1/11")]
    public void WarriorLevel1()
    {
        var hero = Hero.Create(WowClass.Warrior);
        Assert.Equal(11, hero.Strength);
        Assert.Equal(1, hero.Agility);
        Assert.Equal(1, hero.Intellect);
        Assert.Equal(11, hero.Stamina);
        Assert.Equal(0, hero.Unspent);
        var body = ClassMath.BodyOf(hero);
        Assert.Equal(162, body.Health); // vectors.inc:476 and :660
        Assert.Equal(0, body.Armor);    // agi/3 rounds to 0
        Assert.Equal(100f, body.Mana);  // vectors.inc:485 class 1
        Assert.InRange(body.Speed, 1.00547f, 1.00548f);
    }

    [Fact(DisplayName = "balancer.inc:219 level 1 mage spends 20 points to 1/1/15/7")]
    public void MageLevel1()
    {
        var hero = Hero.Create(WowClass.Mage);
        Assert.Equal(1, hero.Strength);
        Assert.Equal(1, hero.Agility);
        Assert.Equal(15, hero.Intellect);
        Assert.Equal(7, hero.Stamina);
        var body = ClassMath.BodyOf(hero);
        Assert.Equal(158, body.Health);
        Assert.InRange(body.Mana, 106.2f, 106.4f); // 30 + 1.3 + 15*5
    }

    [Fact(DisplayName = "balancer.inc:239 paladin level 1 is 7/1/9/7, equal ratios keep the earlier stat")]
    public void PaladinLevel1()
    {
        var hero = Hero.Create(WowClass.Paladin);
        Assert.Equal(7, hero.Strength);
        Assert.Equal(1, hero.Agility);
        Assert.Equal(9, hero.Intellect);
        Assert.Equal(7, hero.Stamina);
    }

    [Fact(DisplayName = "stats.txt:59 monk level 1 is 3/13/1/7 and armor 4")]
    public void MonkLevel1()
    {
        var hero = Hero.Create(WowClass.Monk);
        Assert.Equal(3, hero.Strength);
        Assert.Equal(13, hero.Agility);
        Assert.Equal(1, hero.Intellect);
        Assert.Equal(7, hero.Stamina);
        Assert.Equal(4, ClassMath.BodyOf(hero).Armor);
        Assert.Equal(100f, ClassMath.BodyOf(hero).Mana);
    }

    [Fact(DisplayName = "vectors.inc:166 stats are recomputed from the level, not the saved leftovers")]
    public void SpreadIgnoresStoredStats()
    {
        var hero = new Hero { ClassId = WowClass.DeathKnight, Level = 1, Strength = 40, Unspent = 3 };
        ClassMath.Spread(hero);
        Assert.Equal(11, hero.Strength);
        Assert.Equal(11, hero.Stamina);
        Assert.Equal(0, hero.Unspent);
    }
}
