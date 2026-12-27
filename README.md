Army Farmer Joe do All

Based on @LoneWolf13 core from UltrasLW, Ty Sir.

Write with AI: GPT-6 Luna, Opus 5.5, Gemini 4 Argon, Gemini 4 Hydrogen.

# Army FarmerJoe DoAll

A Skua script that takes a group of **4 to 7 accounts** from **Level 1 to Level 100 endgame together**. It levels the accounts, runs the storylines, farms reputations, ranks up classes, unlocks enhancements and gets endgame gear, while every account helps the others and waits for them at each step.

---

## Setup

1. Put `ArmyFarmerJoeDoAll.cs` and `CoreArmyFJ.cs` in `Scripts/Prototypes/ArmyFarmerJoe/` of every Skua client.
2. Open one client per account and fill in the same options on all of them:
   * **Player 1–7:** the account names. Players 1–4 are required, 5–7 are optional.
   * **RoomNumber:** a private room number (1001–99999) shared by all accounts. `00000` is refused.
   * **BoostGearPolicy:** `UpgradeIfBetter` (equip better boost gear) or `KeepEquippedGear` (never touch equipped gear).
   * **KeepEquippedGearPlayers:** player numbers or names that must keep their current gear (e.g. a finished main).
   * Optional: `GetBoosts`, `SellStarterClasses`, `OutFit`, `EquipOutfit`, `PetChoice`.
3. Start the script on every account. They find each other and start together.

All clients must run on the same PC: the accounts talk to each other through small files in the Skua options folder.

You can stop and restart at any time: finished steps are skipped.

---

## How it works

* **Steps together:** no account moves to the next step until all accounts finish the current one.
* **Bosses together:** long questlines are split into small steps, so every real boss is fought by the whole group. Simple farms let each account go at its own pace while finished accounts help the others.
* **Room splitting:** Player 1 checks each map's player limit and splits the group into balanced rooms (e.g. 4 + 3 or 3 + 2 + 2). If a room is full, the group moves to an overflow room.
* **Roles:** each account takes a role from its seat in the room, so every room keeps a working team (see below).
* **Nation materials:** each account first uses its own shortcuts (pets, house items, shop receipts). The rest is farmed together in one room of 6; a 7th account farms alone and takes the first seat a finished account gives up.
* **Ready check:** before a fight, each account equips its role class, applies its enhancements when needed and waits for the others.
* **Level-locked maps:** accounts that can't enter a teammate's map yet wait and try again every 2 minutes.
* **Daily-limited items:** when an item only comes from a daily, the group farms what it can, skips the step and finishes it on a later day.
* **Recovery:** if one account restarts, the group regroups and skips finished steps. A stuck account rejoins the map, then relogs, then restarts its script. If an account can't continue, all accounts stop and show the reason.
* **Safe actions:** class swaps, quest turn-ins, shopping and enhancing happen in a safe room, out of combat.
* **Bank:** unused items are banked at start and pulled back out when needed.

---

## Progression

| Stage | Level | What it does |
| :--- | :---: | :--- |
| 1 | 1–30 | Startup cleanup and dailies, tutorial, starter classes (ORA, ROG, NIN, MAG) |
| 2 | 30 | Dailies, first class lineup (MR, DS, IC, SHM, ES, BRD), boost gear, first enhancements |
| 3 | 50 | Storyline, SS, DSG, +15% damage weapon, SG daily |
| 4 | 55–65 | PYRO, BB, CRYO, ARA, boost cape, DSS, first weapon enhancements, Glacera storyline, GB, LoO |
| 5 | 70 | SC and AP, helm enhancements |
| 6 | 75 | Healer for the storyline bosses, main storyline, +50% Chaos weapon, CS, SHM, NM (seasonal), FSR, weapon and cape enhancements |
| 7 | 80 | +30% damage weapon, DOT, AF, PvP amulet, YNR |
| 8 | 90 | Age of Ruin storyline, VDK, SOF, KA, +75% elemental weapon, full cape enhancement chain |
| 9 | 100 | Endgame dailies, VHL, AI, endgame weapon enhancements, +40% armor and weapon, AW, last weapon enhancement, KE |
| 10 | 100 | Sell starter classes (optional), NSoD and its character page badge |
| 11 | 100 | FarmerJoe outfit and pet (optional) |

Some Level 100 parts (VHL, Ravenous, AW, NSoD) depend on daily items and finish over several days.

The +75% elemental weapon needs 7 items from an ultra boss daily that the script does not fight. It farms the rest and only buys the weapon on accounts that already have them.

---

## Roles and classes

> The script only farms free classes. Paid or member classes are used **only if the account already owns them** (never bought).

### Roles by seat

Each account takes the role of its seat **inside its room**, so every room keeps a working team when a map splits the Army.

| Room size | Seat 1 | Seat 2 | Seat 3 | Seat 4 | Seats 5–7 |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **All 7 together** | `Main DPS` | `StoneCrusher` | `ArchPaladin` | `Lord of Order` | `Verus DoomKnight`, `Legion Revenant`, `Second DPS` |
| **4 players** | `Main DPS` | `StoneCrusher` | `ArchPaladin` | `Lord of Order` | |
| **3 players** | `Main DPS` | `StoneCrusher` | `ArchPaladin` | | |
| **2 players** | `Main DPS` | `ArchPaladin` | | | |

Examples with 7 accounts: one room = 1 DPS · 2 SC · 3 AP · 4 LoO · 5 VDK · 6 LR · 7 second DPS; split 4+3 = (DPS, SC, AP, LoO) + (DPS, SC, AP); split 3+2+2 = (DPS, SC, AP) + (DPS, AP) + (DPS, AP).

**One-player maps:** where the game lets only one player in, each account fights alone as `ArchPaladin` (falling back to its best DPS class). On long, easy farms it uses its best DPS class first.

**Farm:** seat 2 of every room stays on support (plus seat 5 when all 7 share a room); everyone else uses AoE farm classes.

### Class priority

Each role equips the highest-priority Rank 10 class owned (or the highest-priority owned class while leveling). Same-skill variants count as the main class.

| Role | Priority Order *(Highest $\rightarrow$ Lowest)* |
| :--- | :--- |
| `Main DPS` | `Chrono ShadowSlayer/Hunter` $\rightarrow$ `Arcana Invoker` $\rightarrow$ `Phantasm Chronomancer` $\rightarrow$ `CardClasher` $\rightarrow$ `Void Highlord` $\rightarrow$ `King's Echo` $\rightarrow$ `Legion Revenant` $\rightarrow$ `Lich` $\rightarrow$ `Timeless Dark Caster` $\rightarrow$ `Guardian` $\rightarrow$ `Chaos Avenger` $\rightarrow$ `Verus DoomKnight` $\rightarrow$ `Chaos Slayer` $\rightarrow$ `Chaos Shaper` $\rightarrow$ `Infinity Knight` $\rightarrow$ `Martial Artist` $\rightarrow$ `Scion of Flames` $\rightarrow$ `Kathool Adept` $\rightarrow$ `Dragon of Time` $\rightarrow$ `Dragonslayer General` $\rightarrow$ `ShadowFlame DragonLord` $\rightarrow$ `Cryomancer` $\rightarrow$ `Glacial Berserker` $\rightarrow$ `Dragonslayer` $\rightarrow$ `Frost SpiritReaver` $\rightarrow$ `Ninja` $\rightarrow$ `Assassin` $\rightarrow$ `Rogue` $\rightarrow$ `Renegade` |
| `StoneCrusher` | `StoneCrusher` $\rightarrow$ `Infinity Titan` $\rightarrow$ `Bard` $\rightarrow$ `Troubador of Love` $\rightarrow$ `Oracle` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Healer` $\rightarrow$ `Acolyte` $\rightarrow$ `Witch` |
| `ArchPaladin` | `ArchPaladin` $\rightarrow$ `Paladin Chronomancer` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Oracle` $\rightarrow$ `Healer` $\rightarrow$ `Acolyte` $\rightarrow$ `Witch` |
| `Lord of Order` | `Lord of Order` $\rightarrow$ `Legendary Hero` $\rightarrow$ `Archfiend` $\rightarrow$ `Arachnomancer` $\rightarrow$ `Shaman` $\rightarrow$ `Mage` $\rightarrow$ `Sorcerer` $\rightarrow$ `Oracle` |
| `Verus DoomKnight` | `Verus DoomKnight` $\rightarrow$ `Arachnomancer` $\rightarrow$ `Archfiend` $\rightarrow$ `Chaos Avenger` $\rightarrow$ `Kathool Adept` $\rightarrow$ `Evolved Shaman` $\rightarrow$ `Oracle` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Healer` $\rightarrow$ `Acolyte` $\rightarrow$ `Witch` |
| `Legion Revenant` | `Legion Revenant` $\rightarrow$ `Bard` $\rightarrow$ `Troubador of Love` $\rightarrow$ `Oracle` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Healer` $\rightarrow$ `Acolyte` $\rightarrow$ `Witch` |
| `Second DPS` | `Chrono ShadowSlayer/Hunter` $\rightarrow$ `Void Highlord` $\rightarrow$ `Arcana Invoker` $\rightarrow$ `Guardian` $\rightarrow$ `Chaos Slayer` $\rightarrow$ `King's Echo` $\rightarrow$ `Shaman` $\rightarrow$ `Evolved Shaman` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Healer` $\rightarrow$ `Acolyte` $\rightarrow$ `Witch` |
| **Farm (AoE)** | `Chrono ShadowSlayer/Hunter` $\rightarrow$ `Kathool Adept` $\rightarrow$ `Arcana Invoker` $\rightarrow$ `CardClasher` $\rightarrow$ `King's Echo` $\rightarrow$ `Void Highlord` $\rightarrow$ `Mythic Elemental Warrior` $\rightarrow$ `Legion Revenant` $\rightarrow$ `ArchMage` $\rightarrow$ `Chaos Shaper` $\rightarrow$ `Master of Moglins` $\rightarrow$ `Ultra OmniKnight` $\rightarrow$ `Legion SwordMaster Assassin` $\rightarrow$ `Dark Lord` $\rightarrow$ `Darkside` $\rightarrow$ `Immortal Dark Caster` $\rightarrow$ `Dark Caster` $\rightarrow$ `Archfiend` $\rightarrow$ `Necrotic Chronomancer` $\rightarrow$ `SwordMaster Assassin` $\rightarrow$ `Shaman` $\rightarrow$ `Abyssal Angel` $\rightarrow$ `Daimon` $\rightarrow$ `SwordMaster` $\rightarrow$ `Psionic MindBreaker` $\rightarrow$ `Master Ranger` $\rightarrow$ `Ranger` $\rightarrow$ `Naval Commander` $\rightarrow$ `Dragon of Time` $\rightarrow$ `Blaze Binder` $\rightarrow$ `Firelord Summoner` $\rightarrow$ `Chaos Slayer` $\rightarrow$ `Eternal Inversionist` $\rightarrow$ `Royal BattleMage` $\rightarrow$ `BattleMage` $\rightarrow$ `Infinite Legion Dark Caster` $\rightarrow$ `Infinite Dark Caster` $\rightarrow$ `MindBreaker` $\rightarrow$ `Timeless Dark Caster` $\rightarrow$ `ShadowScythe General` $\rightarrow$ `Darkblood StormKing` $\rightarrow$ `Pyromancer` $\rightarrow$ `Evolved Shaman` $\rightarrow$ `Imperial Chunin` $\rightarrow$ `Chunin` $\rightarrow$ `Frostval Barbarian` $\rightarrow$ `Scarlet Sorceress` $\rightarrow$ `Mage` $\rightarrow$ `Sorcerer` |
| **Farm support (seat 5)** | `Lord of Order` $\rightarrow$ `StoneCrusher` $\rightarrow$ `Infinity Titan` $\rightarrow$ `ArchPaladin` $\rightarrow$ `Bard` $\rightarrow$ `Oracle` $\rightarrow$ `Evolved Shaman` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Healer` |
