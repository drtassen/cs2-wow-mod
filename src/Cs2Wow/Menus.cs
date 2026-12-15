using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Commands;
using Cs2Wow.Core;

namespace Cs2Wow;

public sealed partial class Cs2WowPlugin
{
    // wcmenus.inc:279-281 opens class choice when the player has no class.
    private void OnMenu(CCSPlayerController? player, CommandInfo info)
    {
        if (!Human(player)) return;
        if (_dbState != "open")
        {
            Say(player, "Database is not available.");
            return;
        }

        var account = AccountOf(player);
        if (account == null)
        {
            Say(player, "Still loading your character.");
            BeginLoad(player);
            return;
        }

        if (account.Active == null)
            OpenClassChoose(player, missingOnly: false);
        else
            OpenMain(player);
    }

    // hooks.inc:184-192 changerace / changeclass.
    private void OnChange(CCSPlayerController? player, CommandInfo info)
    {
        if (!Human(player)) return;
        var account = AccountOf(player);
        if (account == null)
        {
            Say(player, "Still loading your character.");
            return;
        }

        if (account.Heroes.Count == 0)
            OpenClassChoose(player, missingOnly: false);
        else
            OpenChange(player);
    }

    private void OpenMain(CCSPlayerController player)
    {
        OpenMenu(player, "World of Warcraft Menu",
        [
            ("Character Menu", OpenClassMenu),
        ]);
    }

    private void OpenClassMenu(CCSPlayerController player)
    {
        var account = AccountOf(player);
        if (account?.Active == null)
        {
            if (account != null) OpenClassChoose(player, missingOnly: false);
            return;
        }

        OpenMenu(player, $"Your Class Menu: {WowClass.Name(account.Active.ClassId)}",
        [
            ("Change/Create Character", OpenChange),
        ]);
    }

    private void OpenChange(CCSPlayerController player)
    {
        var account = AccountOf(player);
        if (account == null) return;
        var items = new List<(string, Action<CCSPlayerController>)>();
        foreach (var hero in account.Heroes.OrderBy(item => item.ClassId))
        {
            var classId = hero.ClassId;
            items.Add(($"{WowClass.Name(classId)} lvl {hero.Level}", who => OpenHero(who, classId)));
        }

        if (account.Heroes.Count < WowClass.Count)
            items.Add(("Create New Character", who => OpenClassChoose(who, missingOnly: true)));

        OpenMenu(player, "Change character", items);
    }

    private void OpenHero(CCSPlayerController player, int classId)
    {
        OpenMenu(player, WowClass.Name(classId),
        [
            ("Load this character (you will die)", who => LoadHero(who, classId)),
            ("Delete Character (can not be restored)", who => DeleteHero(who, classId)),
        ]);
    }

    private void OpenClassChoose(CCSPlayerController player, bool missingOnly)
    {
        var account = AccountOf(player);
        if (account == null) return;
        var items = new List<(string, Action<CCSPlayerController>)>();
        for (var classId = 1; classId <= WowClass.Count; classId++)
        {
            var owned = account.Heroes.FirstOrDefault(hero => hero.ClassId == classId);
            if (missingOnly && owned != null) continue;
            var id = classId;
            var label = owned == null ? WowClass.Name(id) : $"{WowClass.Name(id)} lvl {owned.Level}";
            items.Add((label, who => ChooseClass(who, id)));
        }

        if (items.Count == 0)
        {
            Say(player, "You have reached maximum amount of characters.");
            return;
        }

        // wow.phrases.txt:1634. One row per class, so a class you already have is loaded.
        OpenMenu(player, "Choose the class for this hero (You may have multiple characters.)", items);
    }

    private void ChooseClass(CCSPlayerController player, int classId)
    {
        var account = AccountOf(player);
        if (account == null) return;
        if (account.Heroes.Any(hero => hero.ClassId == classId))
        {
            LoadHero(player, classId);
            return;
        }

        account.Heroes.Add(Hero.Create(classId));
        account.ActiveClass = classId;
        Say(player, $"Your Class is now: {WowClass.Name(classId)}");
        RequestSave(account);
        if (player.PawnIsAlive && account.Active != null) ApplySpawn(player, account.Active);
    }

    private void LoadHero(CCSPlayerController player, int classId)
    {
        var account = AccountOf(player);
        if (account == null) return;
        if (account.ActiveClass == classId)
        {
            Say(player, "You are not allowed to load same character as you play now!");
            return;
        }

        account.ActiveClass = classId;
        Say(player, $"Your Class is now: {WowClass.Name(classId)}");
        RequestSave(account);
        // wcmenus.inc load path force-kills so the next spawn uses the new character.
        if (player.PawnIsAlive)
            player.CommitSuicide(false, true);
    }

    private void DeleteHero(CCSPlayerController player, int classId)
    {
        var account = AccountOf(player);
        if (account == null) return;
        if (account.ActiveClass == classId)
        {
            Say(player, "You can not delete character while playing it.");
            return;
        }

        account.Heroes.RemoveAll(hero => hero.ClassId == classId);
        Say(player, "Character was successfuly removed.");
        RequestSave(account);
    }

    private Account? AccountOf(CCSPlayerController player)
        => ReadySession(player)?.Account;
}
