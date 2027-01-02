/*
name: Army Joe Prep For Ultras
description: Synchronized 4 to 7 account preparation for the UltrasLW scripts: only the classes, enhancements, weapon and stories they need. Lord of Order is daily locked: 10 quests, one per day, so run this script once a day until you have it.
tags: army, ultra, ultras, prep, preparation, lonewolf, LR, SC, AP, LoO, VDK
*/
// Every other type reaches this script through the ArmyFarmerJoeDoAll.cs include.
//cs_include Scripts/Prototypes/ArmyFarmerJoe/ArmyFarmerJoeDoAll.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Skua.Core.Interfaces;
using Skua.Core.Models.Items;
using Skua.Core.Options;

public class ArmyJoePrepForUltras
{
    #region Dependencies & Options
    private static IScriptInterface Bot => IScriptInterface.Instance;
    private static CoreBots Core => CoreBots.Instance;

    private static readonly CoreAdvanced Adv = new();
    private static readonly CoreFarms Farm = new();
    private static readonly CoreStory Story = new();
    private static readonly CoreLegion Legion = new();
    private static readonly BurningBladeOfAbezeth BBoA = new();
    // Only used to declare the player options; the sync session belongs to AFJ's own instance (Army).
    private static readonly CoreArmyFJ ArmyOptions = new();

    private readonly ArmyFarmerJoeDoAll AFJ = new();
    private CoreArmyFJ Army = null!;

    public string OptionsStorage = "ArmyJoePrepForUltras";
    public bool DontPreconfigure = true;
    private const string SyncFilePrefix = "ArmyJoePrepForUltras";
    public List<IOption> Options = new()
    {
        ArmyOptions.player1,
        ArmyOptions.player2,
        ArmyOptions.player3,
        ArmyOptions.player4,
        ArmyOptions.player5,
        ArmyOptions.player6,
        ArmyOptions.player7,
        new Option<string>(
            "RoomNumber",
            "Army Private Room Number",
            "Required. Shared private room number (1001-99999) so all Army accounts join the exact same map instance. Do not leave as 00000.",
            "00000"
        ),
        new Option<bool>(
            "BuyUndeadWarrior",
            "Buy Undead Warrior (1,200 AC)",
            "Joining the Legion needs the Undead Warrior armor, which costs 1,200 AC on each account. Skua still asks you to confirm the purchase.\n"
                + "Disabled: accounts that do not own it skip the Legion and Legion Revenant.",
            false
        ),
        new Option<ArmyFarmerJoeDoAll.BoostGearPolicy>(
            "BoostGearPolicy",
            "Boost Gear Policy",
            "UpgradeIfBetter: equips higher-boost Weapon/Armor/Cape/Helm during the farm.\n"
                + "KeepEquippedGear: keeps each player's equipped Weapon/Armor/Cape/Helm during the farm.",
            ArmyFarmerJoeDoAll.BoostGearPolicy.UpgradeIfBetter
        ),
        new Option<string>(
            "KeepEquippedGearPlayers",
            "Keep Equipped Gear Players",
            "Comma-separated Army player numbers (e.g. \"1\") or exact usernames that should keep their equipped gear during the farm.",
            string.Empty
        ),
        new Option<CoreArmyFJ.ChronoRotation>(
            "ChronoRotation",
            "[TEMPORARY TEST] Chrono ShadowHunter/Slayer Rotation",
            "Same temporary option as Army FarmerJoe. Needs the 'Chrono Fire! Loop' plugin and the class at Rank 10.",
            CoreArmyFJ.ChronoRotation.Auto
        ),
        CoreBots.Instance.SkipOptions,
    };

    private const int UltraLevel = 90;
    private const float UltraDamageBoost = 1.30f;
    private const string UndeadWarrior = "Undead Warrior";
    private const int UndeadWarriorCost = 1200;
    private const string LegionRevenant = "Legion Revenant";

    private bool _undeadWarriorNotBought;
    private bool _weaponEquipTried;
    private bool _houseEquipTried;
    #endregion Dependencies & Options

    #region Entry point
    public void ScriptMain(IScriptInterface bot)
    {
        Core.SetOptions();
        bool finished = false;
        try
        {
            if (!ConnectToAFJ())
                return;

            Invoke("AttachRoomFullListener");
            Army.PlannedRoomBeforeOverflow = () =>
                GetField<int>("_roomOverflowStep") > 0 ? GetField<int>("_roomBeforeOverflow") : 0;
            Army.RestorePlannedRoom = () => Invoke("RestorePlannedRoomAfterOverflow");
            Army.InitRealQuestSlotTracking();
            try
            {
                finished = RunWithRestarts();
            }
            finally
            {
                Invoke("DetachRoomFullListener");
                Army.StopRealQuestSlotTracking();
                if (!Army.RestartIfStoppedByStallRecovery())
                    Army.ReportArmyStopped();
                Army.EndArmySession();
            }
        }
        finally
        {
            Core.SetOptions(false);
            // CoreBots puts the gear worn before the bot back on; UltrasLW needs the +30% item worn.
            if (finished)
                EquipUltraDamageItem();
        }
    }

    // Same restart rule as Army FarmerJoe: a teammate that restarts re-creates the session and every account
    // runs again from the top, skipping what is done.
    private bool RunWithRestarts()
    {
        const int MaxSessionRestarts = 25;
        for (int restart = 0; restart <= MaxSessionRestarts && !Bot.ShouldExit; restart++)
        {
            if (restart > 0)
            {
                Core.Logger($"Ultra Prep: rejoining the Army session (restart {restart}/{MaxSessionRestarts}).");
                Invoke("ResetRunState");
                _weaponEquipTried = false;
                _houseEquipTried = false;
            }

            string failedStage;
            try
            {
                failedStage = RunStages();
            }
            catch (Exception ex) when (!Bot.ShouldExit)
            {
                Core.Logger($"Ultra Prep: unexpected error: {ex.Message}");
                Bot.Log(ex.ToString());
                Army.ReportArmyFailure($"{ex.GetType().Name}: {ex.Message}");
                return false;
            }

            if (Bot.ShouldExit)
                return false;
            if (failedStage.Length == 0)
                return true;
            if (Army.RestartRequested)
                continue;

            Army.ReportArmyFailure($"stopped during {failedStage}");
            return false;
        }

        return false;
    }

    // Returns "" when everything ran, otherwise the name of the stage that returned false.
    private string RunStages()
    {
        (string Name, Func<bool> Run)[] stages =
        {
            ("Start", () => AFJ.StartArmySync(BuildSyncFileName())),
            ("Bank and gear", () => InvokeBool("RunStartupBankAll")),
            ("Blade of Awe", RunBladeOfAwe),
            ("Forge Helm", () => Block("PREP_FORGE_HELM", () => InvokeBool("RunBracket30ForgeHelmUnlock", Core))),
            ("StoneCrusher and ArchPaladin", RunStoneCrusherAndArchPaladin),
            ("Healer for Chaos Lord Xiang", RunXiangHealer),
            ("Lord of Order", () => RunLordOfOrder("PREP")),
            ("13 Lords of Chaos", () => InvokeBool("RunCoordinated13LoC")),
            ("Burning Blade of Abezeth", RunUltraWeapon),
            ("Join the Legion", () => Block("PREP_LEGION", RunJoinLegion)),
            ("Exaltia Tower", () => Block("PREP_EXALTIA", RunExaltiaTower)),
            ("Tyndarius", () => Block("PREP_TYNDARIUS", RunTyndarius)),
            ("Astravia", () => Block("PREP_ASTRAVIA", RunAstravia)),
            ("Forge Capes", RunForgeCapes),
            ("Shadows of War", RunShadowsOfWarAndSea),
            ("Hollowborn", () => Block("PREP_HOLLOWBORN", RunHollowborn)),
            ("Verus DoomKnight", () => Block("PREP_VDK", () => InvokeBool("RunStep3CVerusDoomKnight"))),
            ("Lord of Order (new day)", () => RunLordOfOrder("PREP_BEFORE_LR")),
            ("Legion Revenant", () => Block("PREP_LR", RunLegionRevenant)),
            ("Lord of Order (last check)", () => RunLordOfOrder("PREP_END")),
            ("Final gear and report", RunFinalGearAndReport),
        };

        foreach ((string name, Func<bool> run) in stages)
        {
            Core.Logger($"Ultra Prep: {name}.");
            if (!run() || Bot.ShouldExit)
                return name;
        }

        if (AFJ.IsPlayer(1))
            AFJ.StopArmySync("PREP_COMPLETE");
        else
            AFJ.WaitForArmyStop();
        return string.Empty;
    }

    private bool Block(string name, Func<bool> steps) => Army.RunUnlessDone(name, steps);

    // One sync file per group, never shared with Army FarmerJoe.
    private static string BuildSyncFileName()
    {
        string leader = Bot.Config?.Get<string>("player1")?.Trim().ToLowerInvariant() ?? string.Empty;
        string safeLeader = new(leader.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
        return string.IsNullOrEmpty(safeLeader)
            ? $"{SyncFilePrefix}.sync"
            : $"{SyncFilePrefix}.{safeLeader}.sync";
    }
    #endregion Entry point

    #region Classes and enhancements
    private bool RunBladeOfAwe()
    {
        // Brand new accounts first get AFJ's beginner classes, otherwise they cannot fight the next bosses.
        if (
            !Army.AllPlayersSatisfy("PREP_LEVEL_30_READY", () => Bot.Player.Level >= 30)
            && (!AFJ.RunLevel1To30() || !ReachLevel(30))
        )
            return false;

        return Block("PREP_AWE", () => InvokeBool("RunBracket30BladeOfAweUnlock", Core));
    }

    private bool RunStoneCrusherAndArchPaladin() =>
        ReachLevel(70)
        && Block("PREP_SC", () => InvokeBool("RunBracket70StoneCrusher"))
        && Block("PREP_AP", () => InvokeBool("RunBracket70ArchPaladin"))
        // Accounts that already owned ArchPaladin may have skipped this; Scroll of Enrage needs rank 5.
        && Block("PREP_SPELLCRAFTING", () =>
            InvokeBool("RunCoordinatedSpellCraftingRank8AndSlumber",
                (Func<bool>)(() => Farm.FactionRank("SpellCrafting") >= 5)));

    // Xiang (13 Lords of Chaos and Lord of Order day 9) is only killed by a Healer or Dragon of Time.
    private bool RunXiangHealer()
    {
        if (
            Army.AllPlayersSatisfy(
                "PREP_XIANG_DONE",
                () => QuestDone(3189) && (QuestDone(7164) || HasClass("Lord of Order"))
            )
        )
            return !Bot.ShouldExit;

        return ReachLevel(75) && InvokeBool("RunStep3AHealerPrep");
    }

    // Daily locked: 10 quests (7156-7165), one per day.
    private bool RunLordOfOrder(string prefix)
    {
        if (prefix == "PREP" && !HasClass("Lord of Order"))
            Core.Logger("DISCLAIMER: Lord of Order is daily locked (10 quests, one per day). "
                + "Each run does at most one of them: run this script once a day until you have it.");
        if (!InvokeBool("RunLordOfOrderProgression", prefix))
            return false;
        Invoke("BankQuestExtras", 7156, new[] { "Lord of Order" });
        return !Bot.ShouldExit;
    }

    // Absolution -> Vainglory -> Avarice -> Penitence. Lament and the base Forge Cape are not needed.
    private bool RunForgeCapes()
    {
        if (!ReachLevel(UltraLevel))
            return false;

        Core.EnsureLoad(8743, 8744, 8745, 8822);
        if (!Block("PREP_CAPES", () =>
            InvokeBool("RunCoordinatedBlacksmithingRankStep", "PREP_CAPES_BS", 9, 45, (Func<bool>)(() => QuestDone(8822)))
            && ReachReputation("PREP_CAPES_GOOD_REP", "Good", () => QuestDone(8743), () => Farm.GoodREP(10))
            && InvokeBool("RunStep3CForgeCapeAbsolution")
            && InvokeBool("RunStep3CForgeCapeVainglory")
            && InvokeBool("RunStep3CForgeCapeAvarice")
            && InvokeBool("RunStep3CForgeCapePenitence")))
            return false;

        // Lets the next loadout apply the capes that were just unlocked.
        SetField("_lastSmartEnhancedClass", null);
        return !Bot.ShouldExit;
    }

    private bool ReachLevel(int level) => InvokeBool("RunBracketLevelAndEnhance", $"PREP_LEVEL_{level}", level);

    private bool ReachReputation(string step, string faction, Func<bool> skip, Action farm)
    {
        bool Done() => skip() || Farm.FactionRank(faction) >= 10;
        return SoloStep(step, Done, () =>
        {
            AFJ.SetClass(ClassType.Farm);
            Invoke("FarmRepForArmy", faction, 10, farm);
        });
    }
    #endregion Classes and enhancements

    #region Weapon
    // UltrasLW stops unless a worn weapon or armor gives +30% damage to everything.
    private bool RunUltraWeapon()
    {
        if (!ReachLevel(80))
            return false;

        bool Done() => FindUltraDamageItem() != null;

        // /celestialarena and /celestialarenad hold one player: every account fights its own copy.
        return AFJ.RunCooperativeObjective(
            "PREP_BBOA",
            Done,
            () =>
            {
                if (Done())
                    return;
                Invoke("PrepareCombatLoadoutForArmy", ClassType.Solo, null, true);
                BBoA.GetBBoA();
            },
            (targetPlayerNumber, targetPlayerName) => Bot.Sleep(1000),
            prepareForCombat: () => Invoke("PrepareCombatLoadoutForArmy", ClassType.Solo, null, true),
            helpersWait: true
        );
    }

    private static bool IsUltraDamageItem(InventoryItem? item) =>
        item != null
        && (!item.Upgrade || Core.IsMember)
        && (item.Category == ItemCategory.Armor || !Core.NoneEnhancableFilter(item))
        && Core.GetBoostFloat(item, "dmgAll") >= UltraDamageBoost;

    // Worn item first, then the biggest boost in the bag or bank.
    private static InventoryItem? FindUltraDamageItem() =>
        (Bot.Inventory?.Items ?? Enumerable.Empty<InventoryItem>())
            .Concat(Bot.Bank?.Items ?? Enumerable.Empty<InventoryItem>())
            .Where(IsUltraDamageItem)
            .OrderByDescending(i => i.Equipped)
            .ThenByDescending(i => Core.GetBoostFloat(i, "dmgAll"))
            .FirstOrDefault();

    private static bool IsUltraDamageItemWorn() => FindUltraDamageItem()?.Equipped == true;

    private void EquipUltraDamageItem()
    {
        InventoryItem? item = FindUltraDamageItem();
        if (item == null || item.Equipped)
            return;

        if (!Bot.Inventory.Contains(item.ID))
            Core.Unbank(item.ID);
        // AQW refuses gear that was never enhanced.
        Invoke("EnhanceUnenhancedGearBeforeEquip", item);
        Core.Equip(item.ID);
        Bot.Wait.ForTrue(IsUltraDamageItemWorn, 20);
    }
    #endregion Weapon

    #region Legion
    private static bool OwnsUndeadWarrior() => Core.CheckInventory(UndeadWarrior, toInv: false);

    private bool WillBuyUndeadWarrior() =>
        !_undeadWarriorNotBought && Bot.Config?.Get<bool>("BuyUndeadWarrior") == true;

    private bool IsInLegion() => QuestDone(793);

    // False also for an account that cannot join: every Legion step then counts as done for it.
    private bool NeedsToJoinLegion() => !IsInLegion() && (OwnsUndeadWarrior() || WillBuyUndeadWarrior());

    private bool RunJoinLegion()
    {
        static void KeepUndeadWarrior() => Core.Unbank(UndeadWarrior);

        bool Needed() => NeedsToJoinLegion();
        bool NeedsTrophies() => Needed() && !QuestDone(792);

        return SoloStep("PREP_LEGION_UNDEAD_WARRIOR", () => !Needed() || OwnsUndeadWarrior(), () =>
            {
                // Checked first: Skua asks to confirm the purchase even when the account cannot pay for it.
                int acs = Bot.Flash.GetGameObject<int>("world.myAvatar.objData.intCoins");
                if (acs >= UndeadWarriorCost)
                    Core.BuyItem("underworld", 215, UndeadWarrior);
                else
                    Core.Logger($"Not enough AC for Undead Warrior: this account has {acs} of {UndeadWarriorCost}.");
                if (!OwnsUndeadWarrior())
                {
                    _undeadWarriorNotBought = true;
                    Core.Logger("Undead Warrior was not bought: this account skips the Legion and Legion Revenant.");
                }
            })
            && Chain("PREP_LEGION", Needed,
                new PrepStep(789, "greenguardwest", "Black Knight", () =>
                {
                    KeepUndeadWarrior();
                    Core.EnsureAccept(789);
                    Core.HuntMonster("greenguardwest", "Black Knight", "Black Knight's Eternal Contract");
                    Core.EnsureComplete(789);
                }, ClassType.Solo),
                // Four maps in one quest: no fixed map, helpers follow the account.
                new PrepStep(790, null, "*", () =>
                {
                    KeepUndeadWarrior();
                    Core.EnsureAccept(790);
                    Core.HuntMonster("dwarfhold", "Chaos Drow", "Chaos Drow slain");
                    Core.HuntMonster("swordhavenundead", "Skeletal Soldier", "Skeletal Soldier slain");
                    Core.HuntMonster("pirates", "Fishman Soldier", "Fishman Soldier slain");
                    Core.HuntMonster("willowcreek", "Dwakel Soldier", "Dwakel Soldier slain");
                    Core.EnsureComplete(790);
                }, ClassType.Farm),
                new PrepStep(791, "battleunderb", "Undead Champion", () =>
                {
                    KeepUndeadWarrior();
                    Core.EnsureAccept(791);
                    Core.HuntMonster("battleunderb", "Undead Champion", "Ravaged Champion Soul", 80, isTemp: false);
                    Core.EnsureComplete(791);
                }, ClassType.Solo))
            && AFJ.RunCooperativeObjective(
                "PREP_LEGION_COMBAT_TROPHY",
                () => !NeedsTrophies() || Core.CheckInventory("Combat Trophy", 200, toInv: false),
                () =>
                {
                    if (NeedsTrophies())
                        FarmCombatTrophies(200);
                },
                (targetPlayerNumber, targetPlayerName) => Bot.Sleep(1000),
                activityDescription: "Farming Combat Trophy in Bludrut Brawl",
                helpersWait: true)
            && Chain("PREP_LEGION_END", Needed,
                new PrepStep(792, "*", "*", () =>
                {
                    KeepUndeadWarrior();
                    Core.Unbank("Combat Trophy");
                    Story.ChainQuest(792);
                }, ClassType.Farm, IsCombat: false),
                new PrepStep(793, "prison", "King Alteon's Knight", () =>
                {
                    KeepUndeadWarrior();
                    Story.KillQuest(793, "prison", "King Alteon's Knight");
                }, ClassType.Farm));
    }

    // Boss route of CoreFarms.BludrutBrawlBoss, but in a room of its own: the official one always joins
    // "bludrutbrawl-999999", which would put the whole Army in one PvP room and on different teams.
    private void FarmCombatTrophies(int quant)
    {
        const string trophy = "Combat Trophy";
        if (Core.CheckInventory(trophy, quant))
            return;

        int room = (int?)Invoke("ComputeArmyRoomNumber", 50 + Math.Max(1, Army.ArmyPlayerNumber)) ?? 0;
        string pvpRoom = room > 0 ? $"bludrutbrawl-{room}" : "bludrutbrawl-999999";
        Random random = new();

        AFJ.SetClass(ClassType.Solo);
        Core.AddDrop(trophy);
        Core.Logger($"Bludrut Brawl in own room '{pvpRoom}'.");

        bool Kill(int monsterMapId)
        {
            Bot.Kill.Monster(monsterMapId);
            return Bot.Player.Alive;
        }

        while (!Bot.ShouldExit && !Core.CheckInventory(trophy, quant))
        {
            Core.FarmingLogger(trophy, quant);
            Bot.Options.AggroAllMonsters = false;
            Bot.Options.AggroMonsters = false;
            int before = Bot.Inventory.GetQuantity(trophy);

            Core.Join(pvpRoom, "Enter0", "Spawn");
            Bot.Wait.ForMapLoad("bludrutbrawl");
            if (!string.Equals(Bot.Map.Name, "bludrutbrawl", StringComparison.OrdinalIgnoreCase))
                continue;

            Core.PvPMove(5, "Morale0C", random.Next(784, 862), random.Next(254, 274));
            Core.PvPMove(4, "Morale0B", random.Next(786, 850), random.Next(262, 287));
            Core.PvPMove(7, "Morale0A", random.Next(783, 857), random.Next(263, 293));
            Core.PvPMove(9, "Crosslower", random.Next(777, 857), random.Next(254, 290));
            Core.PvPMove(15, "Morale1A", random.Next(781, 858), random.Next(258, 290));
            bool won = Kill(13);
            if (won)
            {
                Core.PvPMove(23, "Morale1B", random.Next(782, 850), random.Next(259, 276));
                won = Kill(14);
            }
            if (won)
            {
                Core.PvPMove(25, "Morale1C", random.Next(802, 865), random.Next(264, 286));
                won = Kill(15);
            }
            if (won)
            {
                Core.PvPMove(28, "Captain1", random.Next(430, 537), random.Next(254, 255));
                won = Kill(16);
            }

            if (won)
            {
                Bot.Wait.ForPickup(trophy, 40);
                Bot.Wait.ForTrue(() => Bot.Inventory.GetQuantity(trophy) > before, 60);
            }
            else
                Core.Logger("Died in Bludrut Brawl, starting the round again.");

            while (!Bot.ShouldExit && !string.Equals(Bot.Map.Name, "battleon", StringComparison.OrdinalIgnoreCase))
            {
                if (!Bot.Player.Alive)
                    Bot.Wait.ForTrue(() => Bot.Player.Alive, 100);
                Bot.Combat.CancelTarget();
                Bot.Wait.ForCombatExit();
                Bot.Map.Join("battleon-999999");
                Bot.Wait.ForMapLoad("battleon");
                Core.Sleep(1500);
            }
        }
    }

    // CoreLR.GetLR with every material stocked in its own synced step (all of them stack to the full amount).
    private bool RunLegionRevenant()
    {
        bool Skip() => HasClass(LegionRevenant) || !IsInLegion();

        // How many more turn-ins a Legion Fealty quest needs. The quest itself must be done once, since it
        // unlocks the next one even when the reward is already owned.
        int Rounds(int questId, string reward, int quant) =>
            Skip() ? 0 : Math.Max(quant - Owned(reward), QuestDone(questId) ? 0 : 1);
        int Scrolls() => Rounds(6897, "Revenant's Spellscroll", 20);
        int Wreaths() => Rounds(6898, "Conquest Wreath", 6);
        int Crowns() => Rounds(6899, "Exalted Crown", 10);

        // Materials of one fixed cell.
        bool Stock(string step, Func<int> rounds, int perRound, string item, string map, string cell, string pad,
            string monster = "*", ClassType role = ClassType.Farm)
        {
            bool Done() => rounds() * perRound <= Owned(item);
            return CombatStep($"PREP_LR_{step}", Done, monster, role, () =>
            {
                Core.AddDrop(item);
                Core.Unbank(item);
                Core.KillMonster(map, cell, pad, monster, item, rounds() * perRound, isTemp: false);
            }, map);
        }

        // Materials that come from quests turned in while farming.
        bool StockQuest(string step, int perRound, string item, int[] questIds, string? map, ClassType role, Action round)
        {
            bool Done() => Crowns() * perRound <= Owned(item);
            return CombatStep($"PREP_LR_{step}", Done, "*", role, () =>
            {
                Core.AddDrop(item);
                Core.Unbank(item);
                Core.RegisterQuests(questIds);
                try
                {
                    while (!Bot.ShouldExit && !Done())
                    {
                        round();
                        Bot.Wait.ForPickup(item);
                    }
                }
                finally
                {
                    Core.CancelRegisteredQuests();
                }
            }, map);
        }

        bool TurnIn(int questId, string reward, Func<int> rounds, string[] materials, Action? beforeEach = null) =>
            TurnInStep($"PREP_LR_{questId}_TURNIN", () => rounds() <= 0, () =>
            {
                Core.AddDrop(reward);
                Core.Unbank(materials);
                Core.Unbank(reward);
                while (!Bot.ShouldExit && rounds() > 0)
                {
                    int left = rounds();
                    beforeEach?.Invoke();
                    Core.EnsureAccept(questId);
                    Core.EnsureComplete(questId);
                    Bot.Wait.ForPickup(reward);
                    if (rounds() >= left)
                        return;
                }
            });

        bool Cohort(string step, string name, string map, string cell, string pad) =>
            Stock(step, Wreaths, 400, $"{name} Cohort Conquered", map, cell, pad);

        bool materialsDone =
            ReachReputation("PREP_LR_EVIL_REP", "Evil", Skip, () => Farm.EvilREP(10))
            // Legion Fealty 1: 20 Revenant's Spellscroll.
            && Stock("AEACUS", Scrolls, 50, "Aeacus Empowered", "judgement", "r10a", "Left", "Ultra Aeacus", ClassType.Boss)
            && Stock("TETHERED_SOUL", Scrolls, 300, "Tethered Soul", "revenant", "r2", "Left")
            && Stock("DARKENED_ESSENCE", Scrolls, 500, "Darkened Essence", "shadowrealmpast", "Enter", "Spawn")
            && Stock("DRACOLICH_CONTRACT", Scrolls, 1000, "Dracolich Contract", "necrodungeon", "r22", "Down")
            && TurnIn(6897, "Revenant's Spellscroll", Scrolls,
                new[] { "Aeacus Empowered", "Tethered Soul", "Darkened Essence", "Dracolich Contract" })
            // Legion Fealty 2: 6 Conquest Wreath.
            && Cohort("COHORT_ANCIENT", "Ancient", "mummies", "Enter", "Spawn")
            && Cohort("COHORT_GRIM", "Grim", "doomvault", "r1", "Right")
            && Cohort("COHORT_PIRATE", "Pirate", "wrath", "r5", "Left")
            && Cohort("COHORT_BATTLEON", "Battleon", "doomwar", "r6", "Left")
            && Cohort("COHORT_MIRROR", "Mirror", "overworld", "Enter", "Spawn")
            && Cohort("COHORT_DARKBLOOD", "Darkblood", "deathpits", "r1", "Left")
            && Cohort("COHORT_VAMPIRE", "Vampire", "maxius", "r2", "Left")
            && Cohort("COHORT_SPIRIT", "Spirit", "curseshore", "Enter", "Spawn")
            && Cohort("COHORT_DRAGON", "Dragon", "dragonbone", "Enter", "Spawn")
            && Cohort("COHORT_DOOMWOOD", "Doomwood", "doomwood", "r6", "Right")
            && TurnIn(6898, "Conquest Wreath", Wreaths,
                new[] { "Ancient", "Grim", "Pirate", "Battleon", "Mirror", "Darkblood", "Vampire", "Spirit", "Dragon", "Doomwood" }
                    .Select(c => $"{c} Cohort Conquered").ToArray())
            // Legion Fealty 3: 10 Exalted Crown. Dark Token needs the Seraphic War story.
            && RunSeraphicWar(() => Crowns() > 0)
            && SoloStep("PREP_LR_LEGION_TOKEN", () => Crowns() * 4000 <= Owned("Legion Token"), () =>
            {
                AFJ.SetClass(ClassType.Farm);
                Core.Unbank("Legion Token");
                FarmLegionTokens(Crowns() * 4000);
            })
            && Stock("DAGES_FAVOR", Crowns, 300, "Dage's Favor", "underworld", "r16", "Left")
            && StockQuest("EMBLEM_OF_DAGE", 1, "Emblem of Dage", new[] { 4742 }, "shadowblast", ClassType.Farm, () =>
            {
                Core.AddDrop("Legion Seal", "Gem of Mastery");
                Core.HuntMonster("shadowblast", "Carnage", "Gem of Mastery", 1, isTemp: false, log: false);
                Core.KillMonster("shadowblast", "r10", "Left", "*", "Legion Seal", 25, isTemp: false);
            })
            && StockQuest("DIAMOND_TOKEN", 30, "Diamond Token of Dage", new[] { 4743 }, null, ClassType.Boss, () =>
            {
                Core.AddDrop("Legion Token", "Defeated Makai");
                Core.KillMonster("tercessuinotlim", "m2", "Left", "*", "Defeated Makai", 25, isTemp: false);
                Core.KillMonster("aqlesson", "Frame9", "Right", "Carnax", "Carnax Eye");
                Core.HuntMonster("deepchaos", "Kathool", "Kathool Tentacle");
                Core.HuntMonster("lair", "Red Dragon", "Red Dragon's Fang");
                Core.HuntMonster("bloodtitan", "Blood Titan", "Blood Titan's Blade");
                Core.KillMonster("dflesson", "r12", "Right", 29, 33257, isTemp: true);
            })
            && StockQuest("DARK_TOKEN", 100, "Dark Token", new[] { 6248, 6249, 6251 }, "seraphicwardage", ClassType.Farm, () =>
                Core.KillMonster("seraphicwardage", "r3", "Left", "*", "Dark Token", Crowns() * 100, isTemp: false))
            && TurnIn(6899, "Exalted Crown", Crowns,
                new[] { "Legion Token", "Dage's Favor", "Emblem of Dage", "Diamond Token of Dage", "Dark Token" },
                () => Adv.BuyItem("underworld", 216, "Hooded Legion Cowl"))
            // Legion Fealty 4: the class.
            && TurnInStep("PREP_LR_6900_TURNIN", Skip, () =>
            {
                Core.AddDrop(LegionRevenant);
                Core.Unbank("Revenant's Spellscroll", "Conquest Wreath", "Exalted Crown");
                Core.ChainComplete(6900);
                Bot.Wait.ForDrop(LegionRevenant, 20);
                Bot.Wait.ForPickup(LegionRevenant, 20);
            });

        return materialsDone && InvokeBool("RankUpClassTogether", "PREP_LR_RANK_10", LegionRevenant);
    }

    // CoreLegion.FarmLegionToken without First Class Entertainment, which looks for a party in public rooms.
    private static void FarmLegionTokens(int quant)
    {
        // Each pet method returns at once when the account lacks the pet or already holds the amount.
        Legion.LTBrightParagon(quant);
        Legion.LTArcaneParagon(quant);
        Legion.LTShogunParagon(quant);
        Legion.LTFestiveParagonDracolichRider(quant);
        Legion.LTParagon(quant);
        Legion.LTMountedParagonPet(quant);
        Legion.LTThanatosParagon(quant);
        Legion.LTAscendedParagon(quant);
        Legion.LTDreadnaughtParagon(quant);
        Legion.LTHolidayParagon(quant);
        Legion.LTHardCoreParagon(quant);
        Legion.LTUW3017(quant);
        Legion.LTInfernalLegionBetrayal(quant);
        Legion.LTDreadrock(quant);
    }

    private bool RunSeraphicWar(Func<bool> needed) =>
        Chain("PREP_LR_SERAPHIC_WAR", needed,
            StoryHunt(6238, "worldsoul", ClassType.Farm, null,
                ("Dwakel Infiltrator", "Dwakel Defeated", 6), ("Dwakel Infiltrator", "Void Cortex", 1),
                ("Dwakel Infiltrator", "Paradox Processor", 1), ("Dwakel Infiltrator", "Thermal Vent", 1)),
            StoryKill(6239, "worldsoul", "Divine Water Elemental"),
            StoryKill(6240, "worldsoul", "Divine Fire Elemental"),
            StoryHunt(6241, "worldsoul", ClassType.Farm, new[] { (5681, 3) }, ("Skeletal Squatter", "Iron Lightblade", 6)),
            StoryKill(6242, "worldsoul", "Radioactive Hydra", ClassType.Boss),
            StoryHunt(6243, "worldsoul", ClassType.Farm, StoryItems(5680),
                ("Legion Dreadmarch", "Legion Soldiers Defeated", 20)),
            StoryHunt(6244, "worldsoul", ClassType.Farm, StoryItems(5682), ("Legion Dreadmarch", "Legion Amulets", 3)),
            StoryKill(6245, "worldsoul", "Core Guardian", ClassType.Boss));
    #endregion Legion

    #region Stories
    private const ClassType F = ClassType.Farm;
    private const ClassType S = ClassType.Solo;
    private const ClassType B = ClassType.Boss;

    // ExaltiaTower.StoryLine: opens Ultra Ezrajal, Ultra Warden and Ultra Engineer.
    private bool RunExaltiaTower() =>
        Chain("PREP_EXALTIA", () => !StoryDone(8151),
            StoryHunt(8146, "timeinn", F, null,
                ("Ice Elemental", "Key Ice Essence", 3), ("Fire Elemental", "Key Fire Essence", 3)),
            StoryKill(8147, "timeinn", "Ezrajal", B),
            StoryHunt(8148, "timeinn", F, null,
                ("Nature Elemental", "Key Nature Essence", 3), ("Wind Elemental", "Key Wind Essence", 3)),
            StoryKill(8149, "timeinn", "The Warden", B),
            StoryHunt(8150, "timeinn", F, null,
                ("Energy Elemental", "Key Energy Essence", 3), ("Water Elemental", "Key Water Essence", 3)),
            StoryKill(8151, "timeinn", "The Engineer", B));

    // CoreSoW.Tyndarius: opens Ultra Tyndarius. Its slots (409 and 412) start at 8125, so the older Shadows of War
    // parts are not needed. 8204 shares its slot value with 8203: left out.
    private bool RunTyndarius()
    {
        bool Needed() => !StoryDone(8243);
        return
            Chain("PREP_TYN_FIREPLANEWAR", Needed,
                StoryKill(8125, "fireplanewar", "Shadowflame Soldier"),
                StoryKill(8126, "fireplanewar", "Shadowflame Soldier"),
                StoryKill(8127, "fireplanewar", "Shadefire Onslaught"),
                StoryKill(8128, "fireplanewar", "Shadowflame Soldier"),
                StoryHunt(8129, "fireplanewar", F, new[] { (8523, 5) }, ("Shadowflame Soldier", "Battles Turned", 5)),
                StoryKill(8130, "fireplanewar", "Shadefire Onslaught"),
                StoryKill(8131, "fireplanewar", "ShadowClaw", B),
                StoryKill(8132, "fireplanewar", "Shadefire Elemental"),
                StoryHunt(8133, "fireplanewar", F, new[] { (8524, 5) },
                    ("Living Shadowflame", "Shadowflame Removed", 5)),
                StoryKill(8134, "fireplanewar", "Living Shadowflame"),
                StoryKill(8135, "fireplanewar", "ShadowFlame Phedra", B))
            && Chain("PREP_TYN_SHADOWFIREPLANE", Needed,
                StoryKill(8136, "shadowfireplane", "Living Shadowflame"),
                StoryMapItem(8137, "shadowfireplane", 8544, 5),
                StoryKill(8138, "shadowfireplane", "Onslaught Knight"),
                new PrepStep(8139, "shadowfireplane", "*", () =>
                {
                    Story.MapItemQuest(8139, "shadowfireplane", 8542);
                    Core.Sleep(5000);
                }, F, IsCombat: false),
                new PrepStep(8140, "shadowfireplane", "*", () =>
                {
                    Core.Join("shadowfireplane", "r6", "Left");
                    Core.EnsureAccept(8140);
                    Core.GetMapItem(8543);
                    Core.KillMonster("shadowfireplane", "r6", "Left", "Shadow Wing", "Shadow Flamewing Defeated", 2);
                    Core.KillMonster("shadowfireplane", "r6", "Left", "Shadowfire Summoner", "Shadowfire Summoner Defeated");
                    Core.EnsureComplete(8140);
                }, F),
                StoryHunt(8141, "shadowfireplane", F, null,
                    ("Shadowfire Corporal", "Shadowfire Corporal Defeated", 5),
                    ("Onslaught Knight", "Onslaught Knight Defeated", 5)),
                StoryKill(8142, "shadowfireplane", "Shadowfire Tiger"),
                StoryKill(8143, "shadowfireplane", "Shadowfire Corporal"),
                StoryKill(8144, "shadowfireplane", "Elius", B))
            && Chain("PREP_TYN_FIREINVASION", Needed,
                StoryKill(8179, "fireinvasion", "Onslaught Knight"),
                StoryHunt(8180, "fireinvasion", F, new[] { (8728, 3) }, ("Shadowfire Tiger", "Tiger Slain", 10)),
                StoryKill(8181, "fireinvasion", "Shadefire Cavalry"),
                StoryKill(8182, "fireinvasion", "Shadowfire Corporal"),
                StoryHunt(8183, "fireinvasion", F, new[] { (8729, 6) },
                    ("Shadefire Elemental", "Shadefire Elemental Slain", 7)),
                StoryKill(8184, "fireinvasion", "Shadefire Major", B),
                StoryCellHunt(8185, "fireinvasion", F,
                    ("r8", "Top", "Shadefire Elemental", "Elemental Slain", 7),
                    ("r7", "Top", "Shadowfire Tiger", "Tiger Slain", 7)),
                StoryKill(8186, "fireinvasion", "Living Shadowflame"),
                StoryKill(8187, "fireinvasion", "Shadefire Colonel", B),
                StoryKill(8188, "fireinvasion", "Living Shadowflame"),
                StoryKill(8189, "fireinvasion", "Onslaught Knight"),
                StoryKill(8190, "fireinvasion", "Shadefire General", B),
                StoryKill(8191, "fireinvasion", "Shadowflame Kyron", B),
                StoryHunt(8192, "fireinvasion", F, null,
                    ("Living Shadowflame", "ShadowFlame Tag", 15), ("Shadefire Cavalry", "Corrupted Badge", 3)))
            && Chain("PREP_TYN_WARTRAINING", Needed,
                StoryKill(8193, "wartraining", "Simulated Shadefire"),
                StoryMapItem(8194, "wartraining", 8746, 4),
                StoryKill(8195, "wartraining", "Simulated Major", B),
                StoryKill(8196, "wartraining", "Simulated Elius", B),
                StoryKill(8197, "wartraining", "Simulated Fire"),
                StoryKill(8198, "wartraining", "Simulated Elemental"),
                StoryKill(8199, "wartraining", "Simulated Fire"),
                StoryKill(8200, "wartraining", "Fire Champion", B),
                StoryKill(8201, "wartraining", "Warfury Soldier"),
                StoryKill(8202, "wartraining", "Warfury Elite"),
                StoryKill(8203, "wartraining", "Varga", B))
            && Chain("PREP_TYN_FIREAVATAR", Needed,
                StoryKill(8233, "fireavatar", "Shadefire Colonel"),
                StoryKill(8234, "fireavatar", "Shadefire Major"),
                StoryMapItem(8235, "fireavatar", 8859, 4),
                StoryKill(8236, "fireavatar", "Shadefire Cavalry"),
                StoryKill(8237, "fireavatar", "Shadefire Colonel"),
                StoryKill(8238, "fireavatar", "Elius", B),
                StoryKill(8239, "fireavatar", "Living Shadowflame"),
                StoryKill(8240, "fireavatar", "Shadefire Elemental"),
                StoryCellHunt(8241, "fireavatar", F, ("r8", "Left", "Shadow Lava", "Shadow Lava Defeated", 8)),
                StoryCellHunt(8242, "fireavatar", F, ("r7", "Left", "Living Shadowflame", "Power Restored", 10)),
                StoryHunt(8243, "fireavatar", B, null,
                    ("Fire Orb", "Fire Orb Defeated", 2), ("Avatar Tyndarius", "Avatar Tyndarius Defeated", 1)));
    }

    // Opens Ultra Drago (8395) and Ultra Darkon (8733).
    private bool RunAstravia() =>
        InvokeBool("RunAstraviaStory", "PREP", (Func<bool>)(() => !StoryDone(8395) || !StoryDone(8733)));

    // CoreHollowbornStory up to Dawn Sanctum: opens Ultra Gramiel. The hbchallenge and Shadowrealm parts are not
    // prerequisites of Dawn Sanctum (the official does not call them from it): left out.
    private bool RunHollowborn()
    {
        bool Needed() => !StoryDone(9986);
        return
            Chain("PREP_HB_TRYGVE", Needed,
                StoryKill(8289, "trygve", "Vindicator Recruit"),
                StoryHunt(8290, "trygve", F, StoryItems(9036), ("Blood Eagle", "Blood Eagle Feather", 9)),
                StoryHunt(8291, "trygve", F, StoryItems(9037), ("Vindicator Recruit", "Armor Chunk", 9)),
                StoryHunt(8292, "trygve", F, StoryItems(9038), ("Rune Boar", "Patch of Boar Hide", 8)),
                StoryHunt(8293, "trygve", F, new[] { (9039, 3) }, ("Vindicator Recruit", "Soldiers Pacified", 9)),
                StoryMapItem(8294, "trygve", 9040, 8),
                StoryHunt(8295, "trygve", F, null, ("Blood Eagle", "Eagle Talon", 9), ("Rune Boar", "Boar Bone", 9)),
                StoryKill(8296, "trygve", "Vindicator Recruit"),
                StoryHunt(8297, "trygve", F, null,
                    ("Blood Eagle", "Creature Bones", 7), ("Vindicator Recruit", "Vindicator Defeated", 7)),
                StoryKill(8298, "trygve", "Gramiel", B))
            && Chain("PREP_HB_NEOFORTRESS", Needed,
                StoryMapItem(9281, "neofortress", 11806, 9),
                StoryKill(9282, "neofortress", "Vindicator Recruit"),
                StoryKill(9283, "neofortress", "Vindicator Hound"),
                StoryKill(9284, "neofortress", "Vindicator Beast"),
                StoryKill(9285, "neofortress", "Vindicator Soldier"),
                StoryMapItem(9286, "neofortress", 11807, 5),
                StoryKill(9287, "neofortress", "Vindicator General", B),
                StoryKill(9288, "neofortress", "Vindicator Recruit"),
                StoryKill(9289, "neofortress", "Vindicator General", B),
                StoryMapItem(9290, "neofortress", 11808))
            // "Dawn Vindicator Soldier " really ends with a space.
            && Chain("PREP_HB_NEOTOWER", Needed,
                StoryQuestHunt(9855, "neotower", "Dawn Vindicator Soldier "),
                StoryQuestHunt(9856, "neotower", "Vindicator Beast"),
                StoryQuestHunt(9857, "neotower", "Vindicator Draconian"),
                StoryHunt(9858, "neotower", F, StoryItems(13581), ("Vindicator Draconian", "Tower Key", 1)),
                StoryQuestHunt(9859, "neotower", "Vindicator Assassin"),
                StoryQuestHunt(9860, "neotower", "Vindicator BeastTamer"),
                StoryQuestHunt(9861, "neotower", "Vindicator Beast"),
                StoryQuestHunt(9862, "neotower", "Dawn Vindicator Soldier "),
                StoryHunt(9863, "neotower", F, null,
                    ("Dawn Vindicator Soldier ", "Soldier's Grace", 8), ("Vindicator Beast", "Beast's Grace", 8)),
                StoryQuestHunt(9864, "neotower", "Vindicator Priest", B))
            && Chain("PREP_HB_DAWNSANCTUM", Needed,
                StoryQuestHunt(9977, "dawnsanctum", "Vindicator Soldier"),
                StoryQuestHunt(9978, "dawnsanctum", "Hollowborn Soldier"),
                StoryHunt(9979, "dawnsanctum", F, StoryItems(13853), ("Vindicator Recruit", "Recruit's Brand", 5)),
                StoryQuestHunt(9980, "dawnsanctum", "Vindicator Hound"),
                StoryHunt(9981, "dawnsanctum", F, StoryItems(13854), ("Hollowborn Hound", "Hollowborn Collar", 6)),
                StoryQuestHunt(9982, "dawnsanctum", "Vindicator Draconian"),
                StoryQuestHunt(9983, "dawnsanctum", "Hollowborn Draconian"),
                StoryHunt(9984, "dawnsanctum", F, null,
                    ("Vindicator Draconian", "Vindicator Talon", 6), ("Hollowborn Draconian", "Hollowborn Talon", 6)),
                StoryQuestHunt(9985, "dawnsanctum", "Grandmaster Gramiel", B),
                StoryQuestHunt(9986, "dawnsanctum", "Celestial Gramiel", B));
    }

    private bool RunShadowsOfWarAndSea()
    {
        if (!Block("PREP_SOW", RunShadowsOfWar))
            return false;

        // Verus DoomKnight farms in /terminatemple and /seavoice, which these stories open.
        return Army.AllPlayersSatisfy("PREP_SEA_NOT_NEEDED", () => HasClass("Verus DoomKnight"))
            || Block("PREP_SEA", () => InvokeBool("RunAORSeaZones"));
    }

    // CoreSoW.RuinedCrown to ManaCradle: opens Ultra Speaker. Same steps as AFJ's RunAORShadowsOfWar, which
    // skips accounts that own Scion of Flames, Kathool Adept and King's Echo even when 9125 is not done.
    private bool RunShadowsOfWar()
    {
        bool Needed() => !StoryDone(8868) || !StoryDone(9125);
        return
            Chain("PREP_SOW_RUINEDCROWN", Needed,
                StoryMapItems(8778, "ruinedcrown", 10380, 10382, 10383),
                StoryHunt(8779, "ruinedcrown", F, null,
                    ("Mana-Burdened Knight", "Busted Helmet", 7), ("Mana-Burdened Minion", "Brittle Bone", 7)),
                StoryMapItem(8780, "ruinedcrown", 10384, 6),
                StoryKill(8781, "ruinedcrown", "Mana-Burdened Mage"),
                StoryHunt(8782, "ruinedcrown", F, null,
                    ("Mana-Burdened Knight", "Swordhaven Crest", 7), ("Mana-Burdened Minion", "Shadowscythe Crest", 7)),
                // 8784 (slot value 6) comes before 8783 (value 7), as in the official.
                StoryMapItem(8784, "ruinedcrown", 10385, 6),
                StoryKill(8783, "ruinedcrown", "Frenzied Mana"),
                StoryKill(8785, "ruinedcrown", "Mana-Burdened Mage"),
                StoryHunt(8786, "ruinedcrown", F, StoryItems(10386), ("Frenzied Mana", "Frienzied Mana Cleared", 6)),
                StoryKill(8787, "ruinedcrown", "Calamitous Warlic", B))
            && Chain("PREP_SOW_TIMEKEEP", Needed,
                StoryMapItems(8803, "timekeep", 10455, 10456, 10457),
                StoryKill(8804, "timekeep", "Decaying Locust"),
                StoryKill(8805, "timekeep", "Distorted Imp"),
                StoryMapItem(8806, "timekeep", 10458, 6),
                StoryKill(8807, "timekeep", "Mana-Burdened Mage"),
                StoryMapItems(8808, "timekeep", 10459, 10460),
                StoryKill(8809, "timekeep", "Mumbler"),
                StoryHunt(8810, "timekeep", F, null,
                    ("Distorted Imp", "Imp Bones", 7), ("Mana-Burdened Mage", "Mage Quelled", 7)),
                StoryHunt(8811, "timekeep", F, null,
                    ("Mumbler", "Mumbler Crushed", 7), ("Decaying Locust", "Locust Smashed", 7)),
                StoryKill(8812, "timekeep", "Mal-formed Gar", B))
            && Chain("PREP_SOW_STREAMWAR", Needed,
                StoryHunt(8814, "streamwar", F, null, ("Decaying Locust", "Timestream Medal", 5)),
                StoryKill(8816, "streamwar", "Mumbler"),
                StoryKill(8817, "streamwar", "Decaying Locust"),
                StoryKill(8818, "streamwar", "False Wyvern", S),
                StoryKill(8819, "streamwar", "Second Speaker", B))
            && Chain("PREP_SOW_DEADLINES", Needed,
                StoryMapItem(8859, "deadlines", 10601, 6),
                StoryHunt(8860, "deadlines", F, StoryItems(10602), ("Frenzied Mana", "Mana Dispelled", 6)),
                StoryHunt(8861, "deadlines", F, StoryItems(10603, 10604), ("Shadowfall Warrior", "Shadowfall Helm", 7)),
                StoryHunt(8862, "deadlines", F, StoryItems(10605, 10606), ("Swordhaven Knight", "Knight's Crest", 7)),
                StoryHunt(8863, "deadlines", F, StoryItems(10607, 10608), ("Shadowfall Warrior", "Shadowfall Bones", 7)),
                StoryHunt(8864, "deadlines", F, StoryItems(10609, 10610), ("Swordhaven Knight", "Knight's Armaments", 7)),
                StoryHunt(8865, "deadlines", F, StoryItems(10611, 10612), ("Frenzied Mana", "Mana Dissipated", 6)),
                StoryHunt(8866, "deadlines", F, StoryItems(10613), ("Chaos Mage", "Mage Hoods", 6)),
                StoryHunt(8867, "deadlines", F, StoryItems(10614), ("Frenzied Mana", "Mana Cleared", 6)),
                StoryKill(8868, "deadlines", "Eternal Dragon", B))
            && Chain("PREP_SOW_WORLDSCORE", Needed,
                StoryHunt(8956, "worldscore", S, StoryItems(10877), ("False Wyvern", "Disintegrating Scale", 10)),
                StoryHunt(
                    8957,
                    "worldscore",
                    F,
                    new[] { (10878, 5) },
                    ("Elemental Attempt", "Pulsating Mana Residue", 12)
                ),
                StoryHunt(8958, "worldscore", F, StoryItems(10879), ("Infernal Mockery", "Waxen Horns", 12)),
                StoryHunt(8959, "worldscore", F, new[] { (10880, 4) }, ("Infernal Mockery", "Infernal Shoved", 10)),
                StoryHunt(8960, "worldscore", F, StoryItems(10881), ("Elemental Attempt", "Vanquished Elemental", 14)),
                StoryMapItem(8961, "worldscore", 10882, 4),
                StoryKill(8962, "worldscore", "Crystalized Mana"),
                StoryHunt(8963, "worldscore", F, StoryItems(10883), ("Infernal Mockery", "Rubbery Wings", 14)),
                StoryHunt(8964, "worldscore", F, StoryItems(10884), ("Elemental Attempt", "Sterile Mana", 16)),
                StoryKill(8965, "worldscore", "Mask of Tranquility", B))
            // Malgor and The Mainyu: the official uses a Dodge class; here the Army fights them (no dodge).
            && Chain("PREP_SOW_MANACRADLE", Needed,
                StoryKill(9116, "manacradle", "Elemental Attempt"),
                StoryKill(9117, "manacradle", "Crystalized Mana"),
                StoryMapItemSet(9118, "manacradle", (11268, 3), (11269, 3)),
                StoryHunt(9119, "manacradle", F, null,
                    ("Crystalized Mana", "Crystal Shard", 8), ("Elemental Attempt", "Elemental Drops", 8)),
                StoryKill(9120, "manacradle", "Dark Tainted Mana"),
                StoryKill(9121, "manacradle", "Darkness Elemental"),
                StoryMapItem(9122, "manacradle", 11270, 5),
                StoryHunt(9123, "manacradle", F, StoryItems(11271),
                    ("Darkness Elemental", "Dark Shard", 10), ("Dark Tainted Mana", "Dark Residue", 10)),
                StoryKill(9124, "manacradle", "Malgor", B),
                StoryKill(9125, "manacradle", "The Mainyu", B));
    }
    #endregion Stories

    #region Final gear and report
    private bool RunFinalGearAndReport()
    {
        bool weaponDone = SoloStep(
            "PREP_EQUIP_WEAPON",
            () => _weaponEquipTried || FindUltraDamageItem() == null || IsUltraDamageItemWorn(),
            () =>
            {
                EquipUltraDamageItem();
                _weaponEquipTried = true;
            });
        if (!weaponDone)
            return false;

        bool houseDone = SoloStep(
            "PREP_EQUIP_HOUSE",
            () => _houseEquipTried || FindHouse() == null || IsHouseEquipped(),
            () =>
            {
                InventoryItem? house = FindHouse();
                if (house != null)
                {
                    Core.Equip(house.ID);
                    Bot.Wait.ForTrue(IsHouseEquipped, 20);
                }
                _houseEquipTried = true;
            });
        if (!houseDone)
            return false;

        LogReport();
        return Army.SyncArmy("PREP_REPORT_DONE");
    }

    private static InventoryItem? FindHouse() =>
        Bot.House?.Items?.FirstOrDefault(i => i != null && i.Category == ItemCategory.House);

    private static bool IsHouseEquipped() =>
        Bot.House?.Items?.Any(i => i != null && i.Category == ItemCategory.House && i.Equipped) == true;

    private void LogReport()
    {
        List<string> missing = new();
        void Check(bool ok, string text)
        {
            if (!ok)
                missing.Add(text);
        }

        Check(Bot.Player.Level >= UltraLevel, $"Level {UltraLevel} (now {Bot.Player.Level})");
        Check(IsUltraDamageItemWorn(), "a worn weapon or armor with +30% damage to all");
        Check(IsHouseEquipped(), FindHouse() == null ? "a house (buy one and equip it)" : "an equipped house");
        foreach (string className in new[] { LegionRevenant, "StoneCrusher", "ArchPaladin", "Lord of Order", "Verus DoomKnight" })
            Check(HasClass(className) && InvokeBool("HasRank10Class", className),
                HasClass(className) ? $"{className} Rank 10" : className);
        Check(Farm.FactionRank("SpellCrafting") >= 5, "SpellCrafting rank 5 (Scroll of Enrage)");

        foreach ((int questId, string name) in new[]
        {
            (2937, "Awe enhancements"), (8828, "Forge Helm"), (8743, "Absolution"), (8744, "Vainglory"), (8822, "Penitence"),
        })
            Check(QuestDone(questId), name);

        foreach ((int questId, string name) in new[]
        {
            (8151, "Ultra Ezrajal, Warden and Engineer"), (8243, "Ultra Tyndarius"), (3881, "Champion Drakath"),
            (8395, "Ultra Drago"), (8733, "Ultra Darkon"), (9125, "Ultra Speaker"), (9986, "Ultra Gramiel"),
            (793, "Ultra Dage (join the Legion)"),
        })
            Check(StoryDone(questId), $"story for {name}");

        if (missing.Count == 0)
        {
            Core.Logger("Ultra Prep report: this account is ready for every UltrasLW script.");
            return;
        }

        Core.Logger($"Ultra Prep report: {missing.Count} thing(s) still missing on this account:");
        foreach (string text in missing)
            Core.Logger($"  - {text}");
        if (!HasClass("Lord of Order"))
            Core.Logger("Lord of Order comes from daily quests: run this script again tomorrow.");
        if (!IsInLegion() && !OwnsUndeadWarrior())
            Core.Logger(Bot.Config?.Get<bool>("BuyUndeadWarrior") == true
                ? "The Legion needs Undead Warrior, which was not bought: have 1,200 AC, run this script again and accept the purchase."
                : "The Legion needs Undead Warrior (1,200 AC): enable \"Buy Undead Warrior\" to get it.");
    }
    #endregion Final gear and report

    #region Small checks
    private static bool QuestDone(int questId) => Core.isCompletedBefore(questId, log: false);

    // Also checks the real server value, since some maps fake story progress in the client.
    private bool StoryDone(int questId) => InvokeBool("IsStoryQuestDone", questId);

    private bool HasClass(string className) => InvokeBool("HasClassInInventory", className);

    private static int Owned(string item) =>
        (Bot.Inventory?.Items ?? Enumerable.Empty<InventoryItem>())
            .Concat(Bot.Bank?.Items ?? Enumerable.Empty<InventoryItem>())
            .Where(i => i != null && string.Equals(i.Name?.Trim(), item, StringComparison.OrdinalIgnoreCase))
            .Sum(i => i.Quantity);
    #endregion Small checks

    #region Synced steps (AFJ step engine)
    private sealed record PrepStep(
        int QuestId,
        string? Map,
        string Monster,
        Action Work,
        ClassType Role,
        bool IsCombat = true
    );

    private bool SoloStep(string name, Func<bool> done, Action work) =>
        InvokeBool("RunSoloOkStep", name, done, work);

    private bool TurnInStep(string name, Func<bool> done, Action work) =>
        InvokeBool("RunCoordinatedTurnInStep", name, done, done, work);

    private bool CombatStep(string name, Func<bool> done, string monster, ClassType role, Action work, string? map) =>
        InvokeBool("RunCoordinatedCombatStep", name, done, done, monster, role, work, 2, map);

    private bool Chain(string prefix, Func<bool> needed, params PrepStep[] steps)
    {
        Array converted = Array.CreateInstance(_stepType, steps.Length);
        for (int i = 0; i < steps.Length; i++)
        {
            PrepStep step = steps[i];
            converted.SetValue(
                _stepConstructor.Invoke(new object?[]
                {
                    step.QuestId, step.Map, step.Monster, step.Work, step.Role, step.IsCombat, step.Map == null, 0,
                }),
                i
            );
        }

        return InvokeBool("RunCoordinatedStoryChain", prefix, converted, needed, Array.Empty<string>());
    }

    // Helpers look for "*" when a step has several monsters or a name that ends with a space.
    private static string HelpTarget(params string[] monsters) =>
        monsters.Distinct().Count() == 1 && monsters[0].Trim() == monsters[0] ? monsters[0] : "*";

    private static (int, int)[] StoryItems(params int[] ids) => ids.Select(id => (id, 1)).ToArray();

    private static PrepStep StoryKill(int questId, string map, string monster, ClassType role = ClassType.Farm) =>
        new(questId, map, monster, () => Story.KillQuest(questId, map, monster), role);

    private static PrepStep StoryMapItem(int questId, string map, int mapItemId, int amount = 1) =>
        new(questId, map, "*", () => Story.MapItemQuest(questId, map, mapItemId, amount), ClassType.Farm, IsCombat: false);

    private static PrepStep StoryMapItems(int questId, string map, params int[] mapItemIds) =>
        new(questId, map, "*", () => Story.MapItemQuest(questId, map, mapItemIds), ClassType.Farm, IsCombat: false);

    private static PrepStep StoryMapItemSet(int questId, string map, params (int Id, int Quant)[] mapItems) =>
        new(questId, map, "*", () =>
        {
            Core.EnsureAccept(questId);
            foreach ((int id, int quant) in mapItems)
                Core.GetMapItem(id, quant, map);
            Core.EnsureComplete(questId);
        }, ClassType.Farm, IsCombat: false);

    private static PrepStep StoryQuestHunt(int questId, string map, string monster, ClassType role = ClassType.Farm) =>
        new(questId, map, HelpTarget(monster), () =>
        {
            Core.EnsureAccept(questId);
            Core.HuntMonsterQuest(questId, map, monster);
        }, role);

    private static PrepStep StoryHunt(int questId, string map, ClassType role, (int Id, int Quant)[]? mapItems,
        params (string Monster, string Item, int Quant)[] hunts) =>
        new(questId, map, HelpTarget(hunts.Select(h => h.Monster).ToArray()), () =>
        {
            Core.EnsureAccept(questId);
            foreach ((int id, int quant) in mapItems ?? Array.Empty<(int, int)>())
                Core.GetMapItem(id, quant, map);
            foreach ((string monster, string item, int quant) in hunts)
                Core.HuntMonster(map, monster, item, quant);
            Core.EnsureComplete(questId);
        }, role);

    private static PrepStep StoryCellHunt(int questId, string map, ClassType role,
        params (string Cell, string Pad, string Monster, string Item, int Quant)[] hunts) =>
        new(questId, map, HelpTarget(hunts.Select(h => h.Monster).ToArray()), () =>
        {
            Core.EnsureAccept(questId);
            foreach ((string cell, string pad, string monster, string item, int quant) in hunts)
                Core.KillMonster(map, cell, pad, monster, item, quant);
            Core.EnsureComplete(questId);
        }, role);
    #endregion Synced steps (AFJ step engine)

    #region AFJ bridge
    // ArmyFarmerJoeDoAll.cs is never changed for this script (user, 2027-01-01), so its private chains are called by
    // name. ConnectToAFJ checks every name and signature before anything runs: a rename stops the script right away.
    private const BindingFlags AfjMembers =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private Type _stepType = null!;
    private ConstructorInfo _stepConstructor = null!;
    private readonly Dictionary<string, MethodInfo> _afjMethods = new();
    private readonly Dictionary<string, FieldInfo> _afjFields = new();

    private bool ConnectToAFJ()
    {
        List<string> problems = new();
        Type afj = typeof(ArmyFarmerJoeDoAll);

        Type? stepType = afj.GetNestedType("CoordinatedStoryStep", BindingFlags.NonPublic | BindingFlags.Public);
        ConstructorInfo? stepConstructor = stepType?.GetConstructor(new[]
        {
            typeof(int), typeof(string), typeof(string), typeof(Action), typeof(ClassType), typeof(bool), typeof(bool), typeof(int),
        });
        if (stepType == null || stepConstructor == null)
            problems.Add("CoordinatedStoryStep");
        else
        {
            _stepType = stepType;
            _stepConstructor = stepConstructor;
        }

        // The given parameters must match the first ones of the method; the others must be optional.
        void Method(string name, Type returns, params Type[] parameters)
        {
            MethodInfo? method = afj.GetMethods(AfjMembers).FirstOrDefault(m =>
            {
                ParameterInfo[] actual = m.GetParameters();
                return m.Name == name
                    && m.ReturnType == returns
                    && actual.Length >= parameters.Length
                    && !parameters.Where((type, i) => actual[i].ParameterType != type).Any()
                    && actual.Skip(parameters.Length).All(p => p.HasDefaultValue);
            });
            if (method == null)
                problems.Add(name);
            else
                _afjMethods[name] = method;
        }

        void Field(string name)
        {
            FieldInfo? field = afj.GetField(name, AfjMembers);
            if (field == null)
                problems.Add(name);
            else
                _afjFields[name] = field;
        }

        Type none = typeof(void), yes = typeof(bool), text = typeof(string), number = typeof(int);
        Type check = typeof(Func<bool>), action = typeof(Action), role = typeof(ClassType);

        Field("Army");
        Field("_roomOverflowStep");
        Field("_roomBeforeOverflow");
        Field("_lastSmartEnhancedClass");

        Method("AttachRoomFullListener", none);
        Method("DetachRoomFullListener", none);
        Method("RestorePlannedRoomAfterOverflow", none);
        Method("ResetRunState", none);
        Method("ComputeArmyRoomNumber", typeof(int?), number);
        Method("PrepareCombatLoadoutForArmy", none, role, text, yes);
        Method("EnhanceUnenhancedGearBeforeEquip", yes, typeof(InventoryItem));
        Method("FarmRepForArmy", none, text, number, action);
        Method("BankQuestExtras", none, number, typeof(string[]));
        Method("IsStoryQuestDone", yes, number);
        Method("HasClassInInventory", yes, text);
        Method("HasRank10Class", yes, text);

        Method("RunSoloOkStep", yes, text, check, action);
        Method("RunCoordinatedTurnInStep", yes, text, check, check, action);
        Method("RunCoordinatedCombatStep", yes, text, check, check, text, role, action, number, text);
        if (stepType != null)
            Method("RunCoordinatedStoryChain", yes, text, stepType.MakeArrayType(), check, typeof(string[]));

        Method("RunStartupBankAll", yes);
        Method("RunBracketLevelAndEnhance", yes, text, number);
        Method("RankUpClassTogether", yes, text, text);
        Method("RunBracket30BladeOfAweUnlock", yes, typeof(CoreBots));
        Method("RunBracket30ForgeHelmUnlock", yes, typeof(CoreBots));
        Method("RunBracket70StoneCrusher", yes);
        Method("RunBracket70ArchPaladin", yes);
        Method("RunCoordinatedSpellCraftingRank8AndSlumber", yes, check);
        Method("RunStep3AHealerPrep", yes);
        Method("RunLordOfOrderProgression", yes, text);
        Method("RunCoordinated13LoC", yes);
        Method("RunAstraviaStory", yes, text, check);
        Method("RunCoordinatedBlacksmithingRankStep", yes, text, number, number, check);
        Method("RunStep3CForgeCapeAbsolution", yes);
        Method("RunStep3CForgeCapeVainglory", yes);
        Method("RunStep3CForgeCapeAvarice", yes);
        Method("RunStep3CForgeCapePenitence", yes);
        Method("RunAORSeaZones", yes);
        Method("RunStep3CVerusDoomKnight", yes);

        if (problems.Count > 0)
        {
            Core.Logger(
                "Army FarmerJoe changed and this script no longer matches it. Not found: " + string.Join(", ", problems) + ".",
                messageBox: true
            );
            return false;
        }

        Army = GetField<CoreArmyFJ>("Army");
        return true;
    }

    private object? Invoke(string name, params object?[] args)
    {
        MethodInfo method = _afjMethods[name];
        object?[] all = method.GetParameters()
            .Select((parameter, i) => i < args.Length ? args[i] : parameter.DefaultValue)
            .ToArray();
        // Exceptions must arrive unwrapped: CoreArmyFJ uses its own to end a "is it already done?" rehearsal.
        return method.Invoke(method.IsStatic ? null : AFJ, AfjMembers | BindingFlags.DoNotWrapExceptions, null, all, null);
    }

    private bool InvokeBool(string name, params object?[] args) => Invoke(name, args) is true;

    private T GetField<T>(string name)
    {
        FieldInfo field = _afjFields[name];
        return (T)field.GetValue(field.IsStatic ? null : AFJ)!;
    }

    private void SetField(string name, object? value)
    {
        FieldInfo field = _afjFields[name];
        field.SetValue(field.IsStatic ? null : AFJ, value);
    }
    #endregion AFJ bridge
}
