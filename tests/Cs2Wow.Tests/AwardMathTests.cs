using Cs2Wow.Core;

namespace Cs2Wow.Tests;

public class AwardMathTests
{
    [Fact(DisplayName = "xpgaining.inc:329 equal level 10 kill, roll 1, is 394")]
    public void KillEqualLevel()
    {
        // (200 + 10^1.45) * 1.2 * 0.7 = 191.674, ceil 192.
        // Gap is forced to 1, so add ceil(192 * 1.05) = 202. Total 394.
        Assert.Equal(394, AwardMath.KillXp(10, 10, attackerDeaths: 0, headshot: false, victimIsBot: false, roll: 1));
    }

    [Fact(DisplayName = "xpgaining.inc:335 headshot multiplies by 1.1 before the low-level add")]
    public void KillHeadshot() =>
        Assert.Equal(433, AwardMath.KillXp(10, 10, 0, headshot: true, victimIsBot: false, roll: 1));

    [Fact(DisplayName = "wow.ini:43 bot victim uses 0.85 because SERVER_LEVEL_POLICY is 0")]
    public void KillBot() =>
        Assert.Equal(335, AwardMath.KillXp(10, 10, 0, headshot: false, victimIsBot: true, roll: 1));

    [Fact(DisplayName = "xpgaining.inc:329 two deaths use 1 + 0.45 * deaths")]
    public void KillAfterDeaths() =>
        Assert.Equal(749, AwardMath.KillXp(10, 10, attackerDeaths: 2, headshot: false, victimIsBot: false, roll: 1));

    [Fact(DisplayName = "xpgaining.inc:18 team win level 10 at a 1:1 ratio is 13")]
    public void TeamWinEven() => Assert.Equal(13, AwardMath.TeamWinXp(10, ownCount: 6, enemyCount: 6));

    [Fact(DisplayName = "xpgaining.inc:362 T win with 4 T and 2 CT is ratio 0.5")]
    public void TeamWinOutnumbered() => Assert.Equal(6, AwardMath.TeamWinXp(10, ownCount: 4, enemyCount: 2));

    [Fact(DisplayName = "xpgaining.inc:363 an empty team grants no xp")]
    public void TeamWinEmpty() => Assert.Equal(0, AwardMath.TeamWinXp(10, ownCount: 0, enemyCount: 5));

    [Fact(DisplayName = "xpgaining.inc:37 low level 10 is 25 and level 52 is 98")]
    public void LowLevel()
    {
        Assert.Equal(25, AwardMath.LowLevelXp(10));
        Assert.Equal(98, AwardMath.LowLevelXp(52));
        Assert.Equal(0, AwardMath.LowLevelXp(53));
    }

    [Fact(DisplayName = "xpgaining.inc:135 100 damage is 11 xp")]
    public void Damage() => Assert.Equal(11, AwardMath.DamageXp(100));

    [Fact(DisplayName = "xpgaining.inc:50 10 healing is 17 xp")]
    public void Healing() => Assert.Equal(17, AwardMath.HealingXp(10));

    [Fact(DisplayName = "hooks.inc:864 plant at level 10 is 48")]
    public void Plant() => Assert.Equal(48, AwardMath.PlantXp(10));

    [Fact(DisplayName = "hooks.inc:880 defuse at level 10 is 53")]
    public void Defuse() => Assert.Equal(53, AwardMath.DefuseXp(10));

    [Fact(DisplayName = "hooks.inc:891 hostage at level 10 is 24")]
    public void Hostage() => Assert.Equal(24, AwardMath.HostageXp(10));
}
