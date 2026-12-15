namespace Cs2Wow.Core;

public sealed class Hero
{
    public int ClassId { get; init; }
    public int Level { get; set; } = 1;
    public int Xp { get; set; }
    public int Silver { get; set; }
    public int Strength { get; set; } = 1;
    public int Agility { get; set; } = 1;
    public int Intellect { get; set; } = 1;
    public int Stamina { get; set; } = 1;
    public int Unspent { get; set; } = 20;

    public static Hero Create(int classId)
    {
        if (!WowClass.IsPlayerClass(classId))
            throw new ArgumentOutOfRangeException(nameof(classId));
        var hero = new Hero { ClassId = classId };
        ClassMath.Spread(hero);
        return hero;
    }

    public Progress Grant(int gained)
    {
        var result = LevelMath.Apply(this, gained);
        if (result.Levels > 0) ClassMath.Spread(this);
        return result;
    }

    public Hero Copy() => new()
    {
        ClassId = ClassId,
        Level = Level,
        Xp = Xp,
        Silver = Silver,
        Strength = Strength,
        Agility = Agility,
        Intellect = Intellect,
        Stamina = Stamina,
        Unspent = Unspent,
    };
}

public sealed class Account
{
    public string SteamId { get; init; } = "";
    public string Name { get; set; } = "";
    public int ActiveClass { get; set; }
    public List<Hero> Heroes { get; } = [];

    // Session only. g_Deaths and wcDamageDone are not columns.
    public int Deaths { get; set; }
    public int Damage { get; set; }

    public Hero? Active => Heroes.FirstOrDefault(hero => hero.ClassId == ActiveClass);

    public Account Copy()
    {
        var copy = new Account
        {
            SteamId = SteamId,
            Name = Name,
            ActiveClass = ActiveClass,
        };
        foreach (var hero in Heroes) copy.Heroes.Add(hero.Copy());
        return copy;
    }
}
