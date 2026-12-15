namespace Cs2Wow.Core;

/// <summary>
/// Class ids match wow.phrases.txt class_1..class_9 (lines 1587-1622) and stats.txt keys 1-9.
/// </summary>
public static class WowClass
{
    public const int None = 0;
    public const int Warrior = 1;
    public const int Rogue = 2;
    public const int Mage = 3;
    public const int Paladin = 4;
    public const int Priest = 5;
    public const int Shaman = 6;
    public const int Warlock = 7;
    public const int DeathKnight = 8;
    public const int Monk = 9;
    public const int Count = 9;

    // wow.phrases.txt:1584-1622
    private static readonly string[] Names =
    [
        "No Class yet",
        "Warrior",
        "Rogue",
        "Mage",
        "Paladin",
        "Priest",
        "Shaman",
        "Warlock",
        "Death Knight",
        "Monk",
    ];

    public static bool IsPlayerClass(int classId) => classId is >= 1 and <= Count;

    public static string Name(int classId) =>
        classId is >= 0 and <= Count ? Names[classId] : Names[0];
}
