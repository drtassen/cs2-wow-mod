using Cs2Wow.Core;

namespace Cs2Wow.Tests;

public class LevelMathTests
{
    [Fact(DisplayName = "systems.inc:908 level 1 req xp is 110")]
    public void Level1Required()
    {
        // d=1, modifier 0.22, 500 * 1.49^0 * 0.22 = 110.
        // The SQL default 50 (wowmod.sql:552) is replaced on load.
        Assert.Equal(110, LevelMath.Required(1));
    }

    [Fact(DisplayName = "systems.inc:908 level 2 req xp is 140")]
    public void Level2Required() => Assert.Equal(140, LevelMath.Required(2));

    [Fact(DisplayName = "systems.inc:908 level 4 req xp is 149")]
    public void Level4Required() => Assert.Equal(149, LevelMath.Required(4));

    [Fact(DisplayName = "systems.inc:908 level 79 req xp. The line 898 note 261780 is the old curve")]
    public void Level79Required() => Assert.Equal(292840, LevelMath.Required(79));

    [Fact(DisplayName = "systems.inc:923 level 80 req xp. The line 905 note 413614 is the old curve")]
    public void Level80Required() => Assert.Equal(363610, LevelMath.Required(80));

    [Fact(DisplayName = "systems.inc:815 point pool")]
    public void PointPool()
    {
        Assert.Equal(20, LevelMath.PointPool(1));  // wowmod.sql:549 creation points
        Assert.Equal(22, LevelMath.PointPool(2));  // +1 and +1 because the level is <= 30
        Assert.Equal(27, LevelMath.PointPool(4));  // level 4 also takes the % 4 point
        Assert.Equal(85, LevelMath.PointPool(30));
        Assert.Equal(148, LevelMath.PointPool(80));
    }

    [Fact(DisplayName = "systems.inc:858 silver for reaching level 2 is 4")]
    public void SilverOnFirstLevel()
    {
        var hero = Hero.Create(WowClass.Warrior);
        var result = hero.Grant(110);
        Assert.Equal(2, hero.Level);
        Assert.Equal(0, hero.Xp);
        Assert.Equal(140, result.Required);
        Assert.Equal(4, result.SilverGained);
        Assert.Equal(4, hero.Silver);
    }

    [Fact(DisplayName = "systems.inc:858 silver from level 1 through 10 is 49")]
    public void SilverThroughLevel10()
    {
        var hero = Hero.Create(WowClass.Mage);
        while (hero.Level < 10) hero.Grant(LevelMath.Required(hero.Level));
        Assert.Equal(10, hero.Level);
        Assert.Equal(0, hero.Xp);
        Assert.Equal(49, hero.Silver);
    }

    [Fact(DisplayName = "systems.inc:858 one step to level 80 is 3179 silver")]
    public void SilverStepTo80()
    {
        var hero = Hero.Create(WowClass.Warrior);
        hero.Level = 79;
        hero.Xp = 0;
        hero.Silver = 0;
        hero.Grant(292840);
        Assert.Equal(80, hero.Level);
        Assert.Equal(0, hero.Xp);
        Assert.Equal(3179, hero.Silver);
    }

    [Fact(DisplayName = "systems.inc:350 xp below 10000 at level 80 stays xp")]
    public void CapKeepsXpUnder10000()
    {
        var hero = Hero.Create(WowClass.Rogue);
        hero.Level = 80;
        hero.Xp = 0;
        hero.Silver = 10;
        hero.Grant(9999);
        Assert.Equal(80, hero.Level);
        Assert.Equal(9999, hero.Xp);
        Assert.Equal(10, hero.Silver);
    }

    [Fact(DisplayName = "wow.ini:117 and systems.inc:352 10000 xp becomes 50 silver and xp 1")]
    public void CapConverts10000()
    {
        var hero = Hero.Create(WowClass.Rogue);
        hero.Level = 80;
        hero.Xp = 9999;
        hero.Silver = 10;
        var result = hero.Grant(1);
        Assert.Equal(80, hero.Level);
        Assert.Equal(1, hero.Xp);
        Assert.Equal(50, result.Converted);
        Assert.Equal(60, hero.Silver);
        Assert.Equal(0, result.Levels);
    }

    [Fact(DisplayName = "systems.inc:367 a grant from 79 stops at level 80")]
    public void GrantFrom79DoesNotPass80()
    {
        var hero = Hero.Create(WowClass.Paladin);
        hero.Level = 79;
        hero.Xp = 0;
        hero.Silver = 0;
        hero.Grant(292840 + 10000);
        Assert.Equal(80, hero.Level);
        Assert.Equal(1, hero.Xp);
        Assert.Equal(3179 + 50, hero.Silver);
    }
}
