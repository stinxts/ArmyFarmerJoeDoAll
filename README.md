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
| 4 | 55–65 | PYRO, BB, CRYO, ARA, boost cape, DSS, Glacera storyline, GB, LoO |
| 5 | 70 | SC and AP, helm enhancements |
| 6 | 75 | Main storyline, +50% Chaos weapon, CS / FSR, weapon and cape enhancements |
| 7 | 80 | +30% damage weapon, DOT, AF, YNR |
| 8 | 90 | Age of Ruin storyline, VDK, SOF, KA, +75% elemental weapon, full cape enhancement chain |
| 9 | 100 | Endgame dailies, VHL, AI, KE, endgame weapon enhancements, +40% armor and weapon, AW |

Some Level 100 parts (VHL, Ravenous, AW) depend on daily items and finish over several days.

---

## Roles and classes

> The script only farms free classes. Paid or member classes are used **only if the account already owns them** (never bought).

### Roles by seat

Each account takes the role of its seat **inside its room**, so every room keeps a working team when a map splits the Army.

| Room size | Seat 1 | Seat 2 | Seat 3 | Seat 4 | Seats 5–7 |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **All 7 together** | `Main DPS` | `StoneCrusher` | `ArchPaladin` | `Lord of Order` | `Verus DoomKnight`, `Bard`, `Shaman` |
| **4 players** | `Main DPS` | `StoneCrusher` | `ArchPaladin` | `Lord of Order` | |
| **3 players** | `Main DPS` | `StoneCrusher` | `ArchPaladin` | | |
| **2 players** | `Main DPS` | `ArchPaladin` | | | |

Examples with 7 accounts: one room = 1 DPS · 2 SC · 3 AP · 4 LoO · 5 VDK · 6 Bard · 7 Shaman; split 4+3 = (DPS, SC, AP, LoO) + (DPS, SC, AP); split 3+2+2 = (DPS, SC, AP) + (DPS, AP) + (DPS, AP).

**One-player maps:** where the game lets only one player in, each account fights alone as `ArchPaladin` (falling back to its best DPS class).

**Farm:** seat 2 of every room stays on support (plus seat 5 when all 7 share a room); everyone else uses AoE farm classes.

### Class priority

Each role equips the highest-priority Rank 10 class owned (or the highest-priority owned class while leveling). Same-skill variants count as the main class.

| Role | Priority Order *(Highest $\rightarrow$ Lowest)* |
| :--- | :--- |
| `Main DPS` | `Legion Revenant` $\rightarrow$ `Chaos Avenger` $\rightarrow$ `Arcana Invoker` $\rightarrow$ `King's Echo` $\rightarrow$ `Verus DoomKnight` $\rightarrow$ `Guardian` $\rightarrow$ `Chrono ShadowHunter/Slayer` $\rightarrow$ `Void Highlord` $\rightarrow$ `Kathool Adept` $\rightarrow$ `Dragon of Time` $\rightarrow$ `Martial Artist` $\rightarrow$ `Chaos Slayer` $\rightarrow$ `Scion of Flames` $\rightarrow$ `Frost SpiritReaver` $\rightarrow$ `Cryomancer` $\rightarrow$ `Dragonslayer General` $\rightarrow$ `Glacial Berserker` $\rightarrow$ `Dragonslayer` $\rightarrow$ `Ninja` $\rightarrow$ `Rogue` |
| `StoneCrusher` | `StoneCrusher` / `Infinity Titan` $\rightarrow$ `Bard` / `Troubador of Love` $\rightarrow$ `Oracle` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Healer` |
| `ArchPaladin` | `ArchPaladin` $\rightarrow$ `Paladin Chronomancer` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Oracle` $\rightarrow$ `Healer` |
| `Lord of Order` | `Lord of Order` $\rightarrow$ `Archfiend` $\rightarrow$ `Arachnomancer` $\rightarrow$ `Shaman` $\rightarrow$ `Mage` $\rightarrow$ `Oracle` |
| `Verus DoomKnight` | `Verus DoomKnight` $\rightarrow$ `Kathool Adept` $\rightarrow$ `Glacial Berserker` $\rightarrow$ `ShadowScythe General` $\rightarrow$ `Evolved Shaman` $\rightarrow$ `Master Ranger` $\rightarrow$ `Oracle` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Healer` |
| `Bard` | `Bard` / `Troubador of Love` $\rightarrow$ `Oracle` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Healer` |
| `Shaman` | `Shaman` $\rightarrow$ `Evolved Shaman` $\rightarrow$ `Healer (Rare)` $\rightarrow$ `Healer` |
| **Farm (AoE)** | `Legion Revenant` $\rightarrow$ `ArchMage` $\rightarrow$ `King's Echo` $\rightarrow$ `Arcana Invoker` $\rightarrow$ `Dragon of Time` $\rightarrow$ `Kathool Adept` $\rightarrow$ `Archfiend` $\rightarrow$ `Necrotic Chronomancer` $\rightarrow$ `Abyssal Angel` $\rightarrow$ `Daimon` $\rightarrow$ `Blaze Binder` $\rightarrow$ `Eternal Inversionist` $\rightarrow$ `Firelord Summoner` $\rightarrow$ `Scarlet Sorceress` $\rightarrow$ `ShadowScythe General` $\rightarrow$ `Darkblood StormKing` $\rightarrow$ `Chaos Slayer` $\rightarrow$ `Pyromancer` $\rightarrow$ `Shaman` $\rightarrow$ `Evolved Shaman` $\rightarrow$ `Imperial Chunin` $\rightarrow$ `Master Ranger` $\rightarrow$ `Royal BattleMage` $\rightarrow$ `Mage` |
