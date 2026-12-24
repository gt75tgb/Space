# Plan

Co-op roguelike for 1–4 players against AI enemies, played over IP.

**Built, and tested with bots on one PC with up to four players:** hosting and joining, lobby, loadout, route map, 10 ships, squads of many kinds of enemies, 50 fights with 15 elites and 6 bosses in three sectors, a fleet of its own for sector 2 (the lithoids) and for sector 3 (the insectoids), two of them in arenas made of walls and corridors, surprises and conditions in fights, 35 weapons with 32 upgrades, hangars with wings, 19 utility items with two options each, 12 engines, shields, armor and damage types, markets, rewards, repair stations, salvage, 16 events, sounds, music, options, 10 levels of NG+, and saving a run.

This file has two halves: what comes next, and [what is built](#what-is-built). The last four big things, all built, are [step 1, hangars and wings](#step-1-hangars-and-wings), [step 2, weapon levels](#step-2-every-weapon-level-is-a-choice-of-two), [step 3, a longer run](#step-3-a-run-that-is-three-times-as-long-and-a-map-that-looks-less-perfect), and [step 4, upgrades for utility items](#step-4-upgrades-for-utility-items).

## Left to do

**An assistant can do these alone,** without a decision, an account or a playtest. The best order is from top to bottom:

- [ ] **Snapshots, craft and input without `UnreliableOrdered`** ([why](#the-one-real-problem-snapshots)): the three RPCs in `RunManager` become `Unreliable`, and the game throws away what comes too late. Done when two and four players with lost and swapped packets see no jumps, also after somebody comes back. Old and new builds can't play together after it, which is already true for the next build
- [ ] **Test rarity,** the only part that is marked as not tested: many markets, rewards, salvage, events and loadouts on paper. Done when common, uncommon and rare come up about 4 : 2 : 1 inside of one kind of item
- [ ] **Measure the balance again:** the table with whole runs below is from before the elites got harder. The same bots and ships, so that both can be compared
- [ ] **Find out where the steps between sectors come from:** threat, toughness or the kinds of enemies, stop by stop. Ends with numbers and a suggestion, and changes nothing
- [ ] **Compare all medium and large weapons against every boss:** damage per second and how long the boss lasts. Ends with a suggestion for the Laser, the Plasma caster and the Scatter cannon, and changes nothing
- [ ] **Try an exported build** for Windows on this PC: start it, host, join with a second copy and play a fight with bots. It doesn't replace the test with two real PCs
- [ ] **Clean up this file:** some parts say what was true when they were written. For example, The Silent One is called "not built" under Packs, but it is built

The balance itself waits for real runs, and `config/version` for the user.

**To decide.** Nothing waits for these:

- [ ] Does the lobby also show and copy the internet address? Now it only does that after its button has opened the port
- [ ] Does the popup about an item also come to the reward screen? One click still picks the reward there

**Real numbers from playtests:** the host of every run writes a file into `%APPDATA%\Godot\app_userdata\Space\runs`, and `python tools/read_runs.py` adds all of them up: how long fights take, how much hull they cost and how much of it by collisions, what every weapon does, and which upgrades are picked when both are offered. Built and tested with bots. It doesn't know which enemy did the damage, what was bought, or if something is fun.

- [ ] Play a few runs, and then look at the numbers before changing any balance

**A balance test with bots over whole runs** (28 runs alone on Normal, 0.8.4 with the two fleets; a destroyed ship got a new hull, so that every run shows all three sectors). Bots are worse than a player against swarms and shells, so only compare the numbers with each other. "Lost" is hull and armor in one fight, in percent of the hull, the middle value of the last 14 runs:

| Sector | Normal fights: lost, length | Elites | Bosses |
|---|---|---|---|
| 1 | 49%, 52 s | 21%, 31 s | 37%, 36 s |
| 2 | 37%, 50 s | 106%, 29 s | 160%, 64 s |
| 3 | 97%, 61 s | 141%, 31 s | 98%, 126 s |

**After that the elites got harder, and the bosses of sector 1 a bit.** The table is from before. The same 8 ships in every fight, middle value of what was lost before and after:

| Fight | Before | After |
|---|---|---|
| Minefield captain | 1% | 83% |
| The Warden | 58% | 91% |
| The Aces | 39% | 90% |
| The Harvester | 17% | 58% |
| The Twin Wardens | 39% | 106% |
| The Silent One | 22% | 91% |
| The Binary | 100% | 122% |
| The Reaver | 42% | 67% |
| The Commander | 43% | 65% |
| The Nemesis | 24% | 104% |
| The Mirror | 244% | 254% |
| The Maw | 248% | 286% |
| The Vanguard | 64%, 42 s | 68%, 50 s |
| The Flagship | 46%, 36 s | 46%, 42 s |

The Siegebreaker only got 60 more hull, and The Foundry and The Colossus nothing, because bots already lose more than their whole ship there or need minutes. Still open:

- [ ] The Flagship and The Vanguard still end after 16 to 50 seconds with a Plasma caster or Scatter cannon, because every shot hits something that big, and take three to four minutes with a Laser. More hull makes that gap bigger, so the weapons have to change
- [ ] The Laser is as good as the others in normal fights, but against bosses it does about 14 damage per second and they do 65 to 76, because there is never enough power. The same boss then takes 150 seconds. Less power, or something that helps it against big targets?
- [ ] The first stops of sector 2 are easier than the end of sector 1, and sector 3 starts with a big step up

**To try with a real mouse, keyboard and ears,** because bots can't:

- [ ] [Arena](#arena-mode): is the first wave fair with a starting ship and one package, are some packages always the best, are the hard waves (35% more threat and a prime enemy) hard enough or too much, and does it stay fun after wave 15?
- [ ] Fights: too hard, too easy or too slow? Are collisions too deadly, and do small weapons do too much?
- [ ] Flying with the new speeds, turning and engines, and if one engine is always the best
- [ ] Steering the Broadside and loading salvos
- [ ] Orders for wings with the right mouse button: easy to hit, and does one notice what they do?
- [ ] Upgrades: is one of the four always the best? And is it fun to choose?
- [ ] Utility items: are both options of each one worth taking? And is the Decoy worth 300 credits with 5 seconds?
- [ ] Is a run of 30 stops the right length, and are sectors 2 and 3 hard enough with many upgrades?
- [ ] The new ship after losing one: is 1,000 credits enough late in a run?
- [ ] The music: does each piece fit its place, and is it as loud as the others? The one in the menu is new, because the first one was horrible
- [ ] Hangars: are they too good, now that they have a slot of their own and cost no gun?
- [ ] The new elites: too easy with a good ship? And is the Mirror fun?
- [ ] Is there too much going on with a surprise and a condition, and are the aim line and the leaks visible enough?
- [ ] A few runs with NG+, above all whether 8 to 10 are still fair
- [ ] All sounds of menus and fights. Small weapons, the own engine, hits, hover and click matter most
- [ ] Changing keys in the options, C for shield charging, and the switch that mutes the game in the background
- [ ] How effects, nebula and gas look in real fights
- [ ] Switching between two slow weapons while one reloads, which could be too strong
- [ ] Prices of ships and weapons, now that every market sells two ships. A new ship has a full hull, so it also saves a repair
- [ ] Enough choice at the first two stops, where only a few weapons can be for sale
- [ ] Is a gun that a Breacher turns off fun or annoying? And can it be noticed that a small drone pushes a big ship away when they collide?
- [ ] The Capital ship to the end with four players. Bots only got to the second phase. And is it too hard alone?
- [ ] The Hulk and the Wreck field: is flying through corridors fun with a capital ship, are the arenas too big or too small, and do the call rings of lifepods help enough to find them?
- [ ] Rescue: is there enough time to reach the Trebuchets, is it clear that waiting at the station never wins, and is it fair in sector 3 and with three or four players? Bots saved the station alone, with 60 to 88% of its hull
- [ ] Enemies that only fire when they can see you: does that make rocks too good as cover in the normal fights?
- [ ] Is 25% more hull for every further player enough, or too much with four?
- [ ] Are the three beams still worth it with a good reactor, now that their power keeps growing (35% more every second at full strength)? The Cryo projector got the biggest cut
- [ ] Do small weapons still matter against big enemies with 20% and 30% less damage?
- [ ] Flying with grip: does a ship go where it points without feeling like a car, and is turning too fast now?
- [ ] 15% more threat and one more attacker at the same time from sector 2 on: hard enough, or too much with four players?
- [ ] The Assault gunship, Swarm frigate, Tether pair and Battle carrier: can one see what to do about them, and are they fun?
- [ ] The Hive with its laser, and with two chains from three players on
- [ ] The lithoids and the insectoids: can one see what a line means and when a laser burns, are the Spikes fun to dodge, and do the two fleets feel different enough?
- [ ] The three new bosses. The Flagship: are the lines for its orders clear? The Kraken: is it fun to be caught, or only annoying? The Ring: is there enough time to see the beam coming?
- [ ] The Rift weapons: is the black hole small enough, are they worth their power, and their three new sounds
- [ ] The Burst emitter: on par with the other medium weapons? And its sound, a short bright blip
- [ ] [Factions](#factions): is leveling too slow with 25 won runs for each, does one notice the 10% buffs, and is it still fun with 8 weapons less at the start?
- [ ] The new sounds: a live cable that sparks, a vent that hisses, a door that shuts, and a lifepod that is found

## Arena mode

**Built and tested with bots, with one, two and four players.** A second way to play next to the normal run: one hard wave after the other in the same arena. There is no loadout, map, market or credits.

### The idea in short

- The host picks **Run** or **Arena** in the lobby. Difficulty and factions stay the same.
- Everybody starts with the usual ship and its two small weapons, and picks a **package** right away.
- After every wave the fight **freezes**. All ammo is full again, everybody picks one of four packages, and the next wave starts from where the ships are.
- **All waves are hard**, from the first one on: 35% more threat than the same fight in a run, and a prime enemy in every fight where one fits (not in one that is only drones). The difficulty comes on top of that.
- Five waves are a **round**, and a round stays in one arena. The third wave is an elite and the fifth a boss.
- The arena is won after 15 waves, so three rounds. After that the party can go on for as long as it survives.

### Packages

Every package is worth about 1,000 credits in the prices of the market. After a boss it is about 2,000, because a large weapon costs that much. A package has up to four parts, and what is missing is filled up with maximum hull.

| Package | What is in it |
|---|---|
| Big guns | A weapon that the player aims, or a hangar, and something small |
| Small guns | Two small weapons and something small |
| Ship systems | Shield, engine, reactor or utility items |
| Upgrades | Upgrades for what the player has |
| Another ship | Everything moves over to it |
| Large mount | Opens the large mount of the ships that have one |
| Repairs and armor | Always there when the hull is below 85% |

- The hull is only repaired by that package, and completely after a boss.
- Whoever loses their ship gets it back after the wave, with everything on it and half of its hull. The arena is only lost when all ships are gone.
- What doesn't fit goes to the storage, and can be put on the ship before the next wave.
- Bonus goals are off, and surprises that pay credits repair some hull instead.

### How it gets harder

Every wave counts as two stops of a normal run. So the threat, the prices, and what enemies and shops can have need no new numbers, and the bosses come exactly where they belong:

| Round | Waves | Like stops | Hull and damage of enemies | Boss |
|---|---|---|---|---|
| 1 | 1–5 | 1–10 | ×1, ×1 | The Vanguard or The Flagship |
| 2 | 6–10 | 12–20 | ×1.2, ×1.1 | The Hive or The Kraken |
| 3 | 11–15 | 22–30 | ×1.45, ×1.2 | Capital ship or The Ring |
| 4 and later | 16+ | 30 | 15% more hull and 5% more damage each round | Any of the six |

- From round 4 on the **number** of enemies stops growing and they only get tougher. With four players there are already more than fit into the arena at once, and more would only be sent, not seen.
- Every round after the third also adds the next NG+ rule, up to NG+9. The two bosses of NG+10 stay out.

### Which fights

Only those that work in any arena, so nothing new has to be made for the first version:

- **Normal, 12:** Drone swarm, Patrol, Picket line, First wing, Missile line, Shield wall, Siege, Carrier hunt, Hunter pack, Heavy column, Brood, Blackout
- **Elites, 6:** The Warden, The Aces, The Siegebreaker, The Reaver, The Mirror, The Nemesis
- **Not:** escorts, races, holding out and The Hulk, because they need a place of their own. Bosses keep their own arena, too

Rocks that were destroyed stay gone until the next round. What would be in the way of an elite or of the ships is left out for that wave.

### The end

- After the boss of wave 15 the arena is won. The leader can end it there or after any later wave, and losing later doesn't take the win away.
- The result says how many waves were beaten, and the best one for each difficulty is saved and shown in the lobby.
- **XP:** 20 for every wave, because it counts as two stops. 15 waves give 300, the same as a won run.
- A won arena doesn't open the next NG+ level. That stays for runs.

### How it works inside

An arena is a `RunMap` with another generator, but nobody sees the map. Saving and coming back work like in a run. What is only for arenas is in `RunStateArena.cs`.

- `RunMode` (Run, Arena) in `LobbyManager`, sent with the lobby state. During a run it comes from the map (`RunState.IsArena`), so it is saved with it.
- `RunMap.GenerateArena(random, round)` makes five rows with one fight each. `Sector` is the round, counted from 0.
- `RunMap.GetDepth(node)` answers for both modes, and `RunState.Depth` only asks that. Wave 1 is depth 0, any other wave is `2 × wave − 1`. Between two rounds it is `10 × round`, or the XP is wrong.
- `RunMap.GetFights` only returns fights with `UsesLayouts` in an arena.
- `RunState.PickLayout` keeps the layout and its seed for the whole round. A Solar flare may only be picked when that layout has big rocks.
- `RunManager.LeaveFight`: a beaten boss always leads to the next round, and never to Complete.
- Between two waves the phase is Reward, but `Run` stays open and frozen. `RunState.Places` keeps where the ships are.

Only three sectors exist, so from round 4 on names, prices and colors use what is there, the boss comes from the map, and `Sectors.GetStrength` and `GetDamage` go on growing.

### Built

- [x] The mode in the lobby at the top right, the generator, one place for a whole round, and the package before the first wave
- [x] Rounds 4 and later, the button to end it, the victory that stays, and the best wave for each difficulty
- [x] A save of its own (`arena.save`), so an arena never deletes a run that isn't finished. Old saves can still be read
- [x] Packages, the frozen fight between two waves, full ammo, and ships that come back
- [x] "Wave 7" before a fight, and the music of a boss from wave 16 on
- [x] `python tools/read_runs.py --mode arena` shows arenas, which are left out otherwise

### Tested

- [x] 9,900 offers of packages on paper, over 30 waves: always four that are worth the same, everything fits, all ammo is full. Normal runs still count like before
- [x] Bots through all rounds to wave 19, with enemies that were removed after a second: the end after a loss before and after wave 15, and a second arena right after
- [x] Four players where two lost their ship and got it back, and two players where one left and came back
- [x] Continuing a saved arena. Those from before the packages can't be continued any more
- [x] Normal runs still work from start to end
- [ ] If it is fair and fun. The bots fly too badly to say anything about that
- [ ] Two real PCs. Old and new builds can't play together, so the version has to go up before the next build. **Ask the user first**

### Decided by the user

- [x] All waves are hard, with a break and a reward after each one
- [x] One reward right at the start
- [x] Packages of the same value instead of a map and shops, full ammo after every wave, and only a frozen fight in between
- [x] Won after 15 waves and then endless, and the same XP as in a run

### Later, not decided

- Fights made only for the arena, and a round arena with a crowd of The Skarn
- Rewards that only exist here, such as the modules from [Ideas for after that](#ideas-for-after-that)
- One arena a day with the same seed for everybody

## Factions

**Built and tested with bots, alone and with two players.** Players earn XP for one of two factions with every run, and levels unlock weapons and small buffs for good.

### The two

- **The Meridian Accord (good, technological):** scientists and engineers who keep the jump gates running and help anyone who calls. Their gear is clean and precise.
- **The Skarn (bad, barbaric):** clans that live off wrecks, take what they want and hang trophies on their hulls. Their weapons are crude, loud and burning.

### How it works

- Every player picks a faction when they join the lobby. The game remembers the last pick, and it is fixed once the run starts. Players in one party can pick different ones.
- The pick only decides which faction gets the XP of that player. It changes nothing in the run.
- Every finished stop gives everybody 10 XP, won or lost, so 300 for a won run. It is saved each time the party is back on the map, so nobody loses it with the connection, and shown when the run ends. Difficulty and NG+ don't matter for now.
- The levels of the **host** in both factions decide what is unlocked, for the whole party. They are fixed when the run starts.
- The levels of a guest do nothing in the run of somebody else, but the guest still earns XP.

| Level | XP needed | In total | Won runs in total |
|---|---|---|---|
| 1 | 500 | 500 | about 2 |
| 2 | 1,000 | 1,500 | 5 |
| 3 | 1,500 | 3,000 | 10 |
| 4 | 2,000 | 5,000 | about 17 |
| 5 | 2,500 | 7,500 | 25 |

This is for one faction, both together take twice as long.

### The levels

| Level | Meridian Accord | The Skarn |
|---|---|---|
| 1 | Cryo projector | Light flak cannon |
| 2 | Shields recharge 10% faster | 200 credits for each player at the first market of a run |
| 3 | Needle gun | Flak gun |
| 4 | Ships make 10% more power | All ships have 10 more maximum armor, and start with those 10 points |
| 5 | Rift launcher and Rift battery | Plasma mortar and Sun cannon |

- **Shield recharge:** the extra 10% costs no power, like that of the Shield charger. It also counts for the arc of the Guardian.
- **Power:** 10% on top of what ship, engine and reactor make together.
- **Credits:** the loadout doesn't count as a market, and it only happens once in a run. Markets from events count. Who misses the first one gets it at the next.
- **Armor:** the maximum of the Interceptor goes from 42 to 52. A new ship after losing one has the 10 points too.

### Locked weapons

- These 8 weapons can be found today, and then only when the host has unlocked them: not in the loadout, markets, rewards, salvage or events. 27 of the 35 are left for a new host.
- All damage types and sizes are still there without them, and the loadout keeps 6 small and 3 medium weapons.
- Once unlocked, they still come up from the same stop on as now.
- Everybody starts at level 0. Weapons in an old save stay, and its stops give XP when it is continued.
- The Target painter and the Mine launcher stay switched off.

### What players see

- **Lobby:** both factions with the own level and XP, which one each player has picked, and what the host has unlocked. Nobody can be ready before the first pick.
- **End of a run:** the XP bar fills up and shows a new level.
- **Logbook:** a button that opens a page with all levels, also the locked ones. The same page is in the lobby.
- **First market:** a line that says who gave the 200 credits.

### Tested

- [x] 140 runs on paper with different levels: a locked weapon never came up in markets, rewards, salvage or between sectors, and all others did. 1,000 loadouts always had three weapons
- [x] A host with level 4 in both and a guest with 0, over the network: both ships had the buffs, each got XP for their own pick, and the guest reached level 1
- [x] A won run gives 300 XP. A save from before a stop that was paid already gives nothing for it again
- [x] A save from before the factions still opens (`SavedRun.OldestFormat`)
- [ ] Two real PCs. Old and new builds can't play together, so the version has to go up before the next build. **Ask the user first**

### Decided by the user

- [x] A technological good faction and a barbaric bad one, with five levels each for now
- [x] XP only depends on how far the run went, and leveling is slow
- [x] Picking a faction has no effect on the run, only levels have
- [x] Levels lock weapons that can be found today, instead of bringing back the ones that are switched off
- [x] What the levels give, and that the levels of the host count for everybody

### Later, not decided

- More levels, with new weapons and ships to start in
- Events and elites of both factions
- A new unlock is always offered once in the next run, so that nobody waits for luck

## Flying, a harder late game, the Hive, a battle carrier and the rift launcher

**Built and tested with bots, with one to four players.** The numbers are first guesses. What came out differently than planned is at the end of each step.

### Step 1: the Hive

Before, any segment protected both heads, because `Enemy.Protects` only compared the `Stage`.

- [x] A segment only protects the head of its own worm: `HiveSegment` overrides `Protects` and compares `Chain`
- [x] `Chain` is only known by the host, but every machine works out who is protected. So it has to be sent, for the second head and for segments that change to it, or clients show gold rings and arrows in the wrong places
- [x] Each head counts only its own segments. Those that go to the second head at the split must not count as lost, or the first head gets faster for nothing
- [x] Laser bursts from every head: a line shows where for 1 second and stops following the ship 0.6 seconds before the end, then three short energy bolts. Every 7 seconds, and faster with every lost segment. The two cannons stay
- [x] More pieces with more players, and two worms from three players on:

| Players | Before | Now |
|---|---|---|
| 1 | One worm, 5 segments | The same |
| 2 | One worm, 6 segments | One worm, 7 segments |
| 3 | One worm, 7 segments | Two worms, 5 segments each |
| 4 | One worm, 8 segments | Two worms, 6 segments each |

- [x] The two worms start on opposite sides, circle in opposite directions and never split. Their heads have 75% hull, because there are two from the start. The single worm still splits at half
- [x] A wave needs to say which worm it belongs to, and that it is left out from three players on. `WaveData` has `MaxPlayers`, `Chain` and `Toughness` for that

### Step 2: flying

Before, nothing slowed a ship down sideways while it thrust. Letting go only braked all of its speed at once.

- [x] New value `ShipData.Grip`, 2 for every ship: sideways speed is nearly gone after 1.5 seconds. Part of it becomes forward speed, or every turn would cost too much speed
- [x] 25% more acceleration and braking, 30% more turning for all ten ships. Top speeds stay:

| Ship | Acceleration | Braking | Turning per second |
|---|---|---|---|
| Hauler | 10.9 → 13.7 | 12 → 15 | 23° → 30° |
| Interceptor | 23.4 → 29.3 | 25.2 → 31.5 | 61° → 80° |

- [x] No grip for a second after a collision, so that a bump still pushes. The beam of The Harvester has to pull as much as before
- [x] Look at the fast turning engines again (Gyro ×2.5, Feather ×3.2), which could be too much on top of this. They are ×2.2 and ×2.7 now

### Step 3: more threat

- [x] 15% more threat in every fight except bosses (`FightPlanner.MoreShips` 1.9 → 2.2). It grows by stop as before
- [x] One more enemy attacks at the same time from sector 2 on: 5, 9, 12 and 15 for one to four players (`EncounterDirector.TurnsAtOnce`)
- [x] Check how often the limit of 24 enemies at once moves whole squads to the reinforcements: in sectors 2 and 3 in 7 to 18% of the fights alone, 43 to 83% with two players and nearly always with four, where about half of the enemies come later. With four it was already like that before, so the limit stays

### Step 4: new basic enemies

Before, nothing new appeared after stop 19. These fill the gap:

| Enemy | From stop | Cost | Hull, armor | Speed | What it does | What to do about it |
|---|---|---|---|---|---|---|
| **Assault gunship**, 130 px | 16 | 5 | 80, and 50 in front | 70 | Bursts of three shells | Get to its side, where it has no armor |
| **Swarm frigate**, 110 px | 19 | 5 | 60, 25 | 58 | After a 1 second warning, ten tiny missiles fan out in front like the flares of a plane, in pairs to the left and right. They curve forward and turn only a little after that. Every 9 seconds | Small weapons, or fly out of the fan |
| **Tether pair**, 2 × 60 px | 22 | 6 for both | 45 each | 80 | A damaging beam between them, at most 420 px long, that they sweep over a ship | Destroy one. The other only has a light gun |

- [x] The missiles of the Swarm frigate are enemies like all others, so small weapons already go for them first. At most two frigates in a squad, or there is too much to send
- [x] The Tether pair is one enemy for the planner that brings its partner along, because squads grow by one enemy at a time. The beam comes from `BinaryShip`
- [x] A squad for each, added to the late fights (Heavy column, Hunter pack, Brood, Blackout) and to common ones, where they unlock by themselves
- [x] Pictures in both styles, a `Tip` and a chapter in ENEMIES.md for each

### Step 5: the Battle carrier

A new rare enemy next to the Carrier, which stays as it is.

- [x] About 190 × 300 px, 240 hull, 110 armor, speed 48, cost 10, from stop 16. Six fighters and no bombers
- [x] Four point defences, two on each side. They shoot down missiles and craft within 330 px, but not ships. Together about 2.5 missiles per second, a bit more than a Screener
- [x] Each one is a part of its own with 30 hull, like the turrets of the Cruiser. Without them missiles and bombers get through
- [x] One medium Kinetic, the weapon of the players, turned down like on the Reaver. Besides the fighters it is the only thing that hurts ships
- [x] A rare squad with up to two gunships, for Brood, Heavy column, Carrier hunt and Blackout

### Step 6: a mass for everything

Before, `GameData.GetMass` guessed the mass from the size of the body, and only collisions used it.

- [x] Every object gets a mass that fits it: ships, enemies, craft of both sides, missiles, mines, shots, rocks, crates, lifepods and what the party protects
- [x] It is a value in the scene, and in `ShipData` for ships. The Hauler stays at 1. Without a value the guess from the size counts, so nothing can be forgotten
- [x] `GetMass` returns that value, so there is only one place to ask. The `Mass` of Godot stays at 1 for ships, because their thrust relies on it
- [x] Planned values. The real ones are in the scenes:

| Mass | What |
|---|---|
| 0.01 to 0.03 | Shots, tiny missiles |
| 0.05 | Missiles, mines, craft |
| 0.1 to 0.2 | Drone, Dart, Leech, Breacher, crates, lifepods |
| 0.2 to 0.4 | Gunship, Lancer, frigates and other small ships, loose rocks |
| 0.5 to 0.8 | Bulwark, Splitter, Corsair, Assault gunship, Interceptor |
| 1 to 1.5 | Hauler, Juggernaut, Cruiser, Carrier, Battle carrier, elites |
| 3 and more | Parts of bosses |
| Can't be moved | Walls, big rocks, platforms, everything with a speed of 0 |

- [x] What moves things from outside uses it: the pull of the Rift weapons, and pushes such as Stopping power (`Enemy.Shove`), which now only ask whether something is small
- [x] Collision damage depends on mass too. So values stay close to the guess of today, and those that differ a lot are tried in a collision. The biggest changes are the Dart (11% less) and the Bulwark and Battle carrier (11% and 15% more)
- [x] Different than planned: the segments of the Hive have 0.5 and its head 0.75, not 3, or touching them would hurt much more than before

### Step 7: the Rift launcher and the Rift battery

The black hole is there for the feeling. It should hardly be noticed, and nobody should have to play around it.

| | Rift launcher (medium) | Rift battery (large) |
|---|---|---|
| Missiles per shot | 1 | 1 |
| Damage | 140 energy (planned: 60) | 280 energy (planned: 150) |
| Blast and pull reach | 90 px | 130 px |
| Reload | 4 s | 5 s |
| Power per shot | 26 | 45 |
| Price, rarity | 1,000, rare | 2,200, rare |

- [x] From stop 16 on (`FirstRow` 15), item IDs 35 and 36, power instead of ammo
- [x] One small purple missile. Where it hits, or at the distance of the mouse, it just disappears: no flash, no damage yet
- [x] It leaves a dot that grows into a purple black hole, 11 px across, in one second. No light, no rings and no bending of the picture. The hole of `Wormhole` is far too big for this
- [x] After that second it explodes, and only that does damage. The dot stays where it is, so the blast has to be big enough for enemies that fly on
- [x] The pull starts at nothing and gets stronger over the second. It is a force divided by the mass from step 6, so no list of exceptions by size is needed. In the test a missile moved about 25 px, a Drone 9, a Gunship 4 and a Cruiser 1
- [x] Never pulls ships of players, their craft and shots, or what the party protects
- [x] The host moves enemies, and every machine pulls the enemy shots that it draws itself
- [x] They use the four upgrades for missiles. Fast loading has to mean something without ammo: half of the shots cost no power
- [x] Screeners and the Battle carrier can shoot the missile down (`Bullet.CanBeShotDown` has to know it), but not the hole
- [x] The damage is compared with the Rocket launcher and the Storm array before it stays. With the planned numbers they did far less than all others. Average damage of a bot in 40 seconds, four or five fights each: Rift launcher 1,220, Rocket launcher 1,780 (only 12 rockets), Kinetic 1,320, Arc emitter 1,000. Rift battery 2,120, Storm array 2,170
- [x] Gun, preview, pictures in both styles, and a quiet sound for the hole

### After every step

- [x] It compiles, and fights run with one to four players, also seen from a client
- [x] ENEMIES.md, CLAUDE.md and this file say what is true now
- [ ] Old and new builds can't play together after this. Ask before raising `config/version`

### Decided by the user

- [x] The hangar ship is a new rare enemy, not a change to the Carrier and not a ship for players
- [x] Rift weapons fire one missile. The black hole is small, 11 px, and its pull is weak and mostly for the feeling. This is the only exception to the old rule that nothing pulls everything into one place
- [x] Every object gets a mass that fits it, and the pull uses it
- [x] A bit more threat everywhere, and one more attacker from sector 2 on
- [x] A little sliding stays, the same for all ships
- [x] The new enemies are the Assault gunship, the Swarm frigate with ten missiles and the Tether pair. No Herald
- [x] The Hive gets lasers but no more hull. More pieces with two players, two worms from three on, and those don't split

## After that: what prime enemies could do

Prime enemies are built: rare, red, stronger versions of normal enemies (see [ENEMIES.md](../ENEMIES.md)). For now they only have higher numbers. **None of the below is built or decided.**

A prime one should change what the party does, not only take longer to destroy. Each idea below needs something on screen that says what it does, and a line in the list before a fight. None makes anybody faster, because fights should stay slow.

| Idea | What it does | What the party does about it | Work |
|---|---|---|---|
| **Commander** | Enemies close to it fire 30% faster. Thin red lines go to them | Destroy it first, or pull the others away | Small: like the lines of the Shield tender |
| **Adaptive plating** | After a while it takes half damage from the kind that hit it the most, and shows which in color | Change weapons, or let players with different kinds share it | Small: `DamageRules` and one number in the snapshots |
| **Last stand** | Below 30% hull it gets a new shield once and fires everything | Keep damage for the end, don't leave it half dead | Small |
| **Escort** | It comes with a small wing of fighters that only defends it | Small weapons or own craft clear the way | Medium: `HangarBay` can already do this |
| **Stolen weapon** | One of its guns is a weapon of players, and destroying it pays extra or offers that weapon as a reward | A reason to go for it, and to watch its new attack | Medium: `ReaverShip` already puts player weapons on enemies |
| **A trick of its own** | Every kind gets one change to its attack: the Gunship fires a ring of shots, the Minelayer's mines drift after ships, the Bulwark has a plate at the back too | Learn each one | Large: a class change and a test for every kind |

**Suggested:** every prime one gets one random trick out of Commander, Adaptive plating and Last stand, because those work for nearly every kind. Then add Stolen weapon, so that there is something to win. Tricks of their own only for the two or three kinds that are met the most.

**To decide:**

- [ ] Which of these, and one for every prime one, or more in later sectors?
- [ ] Should destroying one pay something, even without a stolen weapon?
- [ ] Are 30% of fights, from the sixth stop on, rare enough?

## Step 1: hangars and wings

**Built, and tested with bots,** also with two and four players on one PC. Nobody has played it with a mouse yet, and the numbers are still first guesses.

Measured: 118 craft at once take 5.3 of the 16.7 ms that one tick may take, and the game stays at 60 per second. A Fighter hangar does 21 damage per second to a ship that stands still, a Bomber hangar 33.

Small craft in formations, about as big as a missile. Players launch them from hangars and tell them with the mouse what to attack or whom to defend. Enemies use the same craft with the same rules.

### The idea in short

- A **wing** is a group of 4 to 10 craft of the same kind that fly, fight and get orders together. Nobody steers a single one.
- Every hangar has exactly one wing. The kind of hangar decides how many craft it has, and whether they are fighters or bombers.
- A wing always has one of two orders: **attack** a target, or **defend** somebody.
- The player decides where the wings are, not how they fly. One right click every now and then, so it stays slow and tactical.
- Wings are strong where nobody stops them, and weak against small weapons and other wings. So the question is always: send them out, or keep them home?

### Two kinds of craft

| Craft | Size | Hull | Speed | Fires | Damage to ships | Damage to craft and missiles |
|---|---|---|---|---|---|---|
| **Fighter** | 12 × 18 px | 5 | 230 | Small guns | Weak: 15% of a bomber | Normal |
| **Bomber** | 14 × 20 px, wider wings | 5 | 190 | Very small missiles, 3 × 7 px | **Strong** | Half |

- A bomber is a fighter that looks different and fires something else. It flies, attacks and defends with the same rules, and never has to fly home for new missiles.
- It is a bit slower and worse against craft, or nobody would take fighters.
- Its missiles fly straight at the target and are too small to be shot down. Only the bomber itself can be stopped.
- For comparison: an enemy missile is 12 × 30 px and flies at 130. The fighters of the Nest are 34 × 40 px now.

### What a wing does

**Launching:** the craft leave the ship one after the other and form a V next to it, within about 2 seconds.

**Attack:**

1. The wing flies to the target in formation.
2. Close to it the formation splits into pairs. They fly over the target, fire once, turn around behind it and come back, about every 5 seconds.
3. Craft that defend the target come first, but only as many as needed: each enemy craft within 300 px keeps one of yours busy, and the rest goes on with the target.
4. When the target is gone, they fly back and defend their own ship.

**Defend:**

1. The wing circles whoever it defends in a loose ring, about 140 px outside of it.
2. It attacks everything dangerous within 650 px, in this order: torpedoes and missiles, bombers, other craft, then small enemies.
3. It never follows anything further than 800 px. That is what makes it different from attacking.
4. Bombers can defend too, but fighters are much better at it.

They fly over rocks and ships, like the Strike wing does now. Nothing can be rammed with them, and they can't get stuck.

### Giving orders

| Right click on | Order |
|---|---|
| An enemy | Attack it |
| A teammate, your own ship or the transport | Defend it |
| Empty space | Come home and defend your own ship |

- The right mouse button isn't used for anything yet. It can be changed in the options like all others.
- A right click is for **all** of your wings. With two hangars each one can also get its own order: a hangar is also chosen with Q and E like a gun, and then the **left** button gives the same order only to that one. So the bombers can attack while the fighters defend.
- The click doesn't have to be exact: whatever is closest within 80 px of the mouse counts.
- A new wing defends its own ship until it gets an order.
- The focus key (Shift) stays for small weapons, and doesn't move the wings any more.

**What shows it:** crossed swords or a shield appear on the target for a second, with a thin line from the wing in the color of the player. Every wing has a small marker with one dot for each craft that is left, because single ones are hard to see when zoomed out. The square of the hangar in the weapon bar shows the order, the craft and the spare ones.

### Hangars

**Changed later by the user:** a hangar has a slot of its own, a hatch in the hull that never turns. Eight ships have one, the Interceptor and the Wraith don't. All four hangars fit there, so it doesn't cost a gun any more.

| Hangar | Mount | Wing | Spare craft | Damage per second to ships | From | Rarity | Price |
|---|---|---|---|---|---|---|---|
| **Fighter hangar** | Hangar | 5 fighters | 10 | 6 (was 20) | Start | Common | 600 |
| **Bomber hangar** | Hangar | 4 bombers | 8 | 32 | Stop 3 | Uncommon | 750 |
| **Fighter deck** | Hangar | 10 fighters | 16 | 12 (was 40) | Stop 5 | Uncommon | 1,700 |
| **Bomber deck** | Hangar | 8 bombers | 12 | 64 | Stop 7 | Rare | 2,100 |

- That is a bit less than the best guns of the same size do (68 for the Kinetic, 66 for the Main battery). In return nobody has to aim, rocks don't block them, and they also defend.
- **Spare craft are the ammo.** The hangar builds one every 5 seconds as long as there are spare ones. After a fight a quarter comes back, like all ammo. The Supply drone and the Arsenal work with it right away.
- A ship has one hangar slot, and the Nest has its own wing besides that. Otherwise the sky gets too full.
- Their upgrades are in step 2.

**What they replace:**

- [x] The **Drone bay** becomes the Fighter deck. It is one of the weakest large weapons, and does the same only worse. With the same ID old saves keep it
- [x] The four fighters of the **Nest** become a built-in Fighter hangar that needs no mount and no spare craft. With a hangar in its slot it has two wings. Its own key isn't needed any more
- [x] The Sentry turret and the Supply drone stay as they are

### Enemies with wings

| Enemy | Wing | How it uses it | How to beat it |
|---|---|---|---|
| **Carrier** (changed) | Two hangars instead of drones: 5 fighters and 4 bombers | The fighters defend it, the bombers attack you. It builds a lost one every 8 seconds | Destroy the Carrier, not the craft. Or draw the fighters away with your own wing |
| **Escort carrier** (new, cost 4, from stop 4) | 5 fighters | Defends the biggest enemy close to it, and shoots down your rockets and wings | Destroy it first, or use guns |
| **Strike wing** (changed) | 4 bombers, without a carrier | Attacks like every other wing, with tiny missiles. Its bombs and the red lane are gone | Shoot them on the way in, or let a wing defend you |
| **Screener** (changed) | – | Also fires at your craft, not only at missiles | Send the wings somewhere else until it is gone |
| **Capital ship** (changed) | One wing of 8 out of its hangar, fighters or bombers in turns | Instead of the drones that keep coming | Keep a wing at home |

- Craft count as part of their carrier in the threat budget, and don't have to be destroyed to win.
- Without their carrier they make one last run and then flee, so nobody has to hunt the last ones.
- Enemies get their orders from `EncounterDirector`: they defend when your wings come closer, otherwise they attack the player with the fewest defenders. They see the same things that you see, and don't cheat.
- A wing that attacks a ship shows a red arrow and makes a warning sound, so that there are at least 3 seconds to answer.
- Normal drones stay. They are twice as big and fight alone.

**Built as a boss of sector 1:** The Flagship, with three hangars. It shows with a colored line what each wing will do next, so that you can answer with yours.

### What works against craft

| Thing | Effect |
|---|---|
| Tiny guns of enemy ships | Big ships and Screeners destroy one craft per second within 300 px, middle ones one every 2 seconds, the smallest none. An EMP pulse turns them off for a moment |
| Small weapons | Their best answer. Craft come right after missiles. They are so small and fast that about one shot in three hits |
| Light flak, Flak gun, Swarm launcher, all explosions | Hit several at once, so a big wing in formation is the best target |
| EMP pulse | Craft in it drift for 3 seconds without doing anything |
| Shield wave, Power wave | Destroy every craft they touch |
| Deflector shield | Stops nearly all of what a fighter does, but only half of what a bomber does |
| Decoy, smoke, nebula, silent running | Enemy wings fall for them like other enemies do |
| Jammer | Your wings can't get new orders inside of its circle |
| Dark space | Your wings also show what is close to them, so they can scout |

A ship with six small weapons should lose one or two hull points to a wing that attacks alone, but have a problem when a Cruiser keeps those weapons busy at the same time.

### How it works inside

- **The wing is the thing that thinks,** one `Wing` on the host for each, with its order, target and formation. The craft (`WingCraft`) only fly to their place. That is much cheaper than 60 enemies that all look for targets.
- **The same classes for both sides.** Only who gives the orders is different: the player or `EncounterDirector`.
- **Craft are still enemies in the code,** so that small weapons, explosions, EMP and damage numbers work without changes.
- **No messages for their shots.** Each shot is a message now, and 60 craft would send hundreds per second. Instead the host decides who hits, and every machine draws the shots by itself.
- **A small snapshot of their own.** An enemy takes about 40 bytes in every snapshot, and above 1,400 bytes it gets split and is lost more easily. Craft have no turrets and no shields, so 8 bytes are enough: 120 craft in 960 bytes.
- **Limits:** up to 16 craft for each player, and 12 for the enemies plus 6 for every player after the first. That is about 94 at the most. With the upgrade Bigger wing from step 2 a player can have 21, and then it is about 114.

### Build order

- [x] **1. Wings:** craft, formation, both orders, and the small snapshot, with one Fighter hangar for trying it. Then measure with 120 craft. If that is too slow, wings get smaller before anything else is built on them
- [x] **2. Orders:** right click, the marks, the weapon bar and sounds
- [x] **3. Craft against craft,** and defending against missiles
- [x] **4. Hangars:** the four items, bombers and their missiles, pictures, the Nest, and the Drone bay out
- [x] **5. Enemies:** Carrier, Escort carrier, Strike wing, Screener, Capital ship
- [x] **6. Everything else it touches:** the list of what works against craft, a page in "What's new", a line in the first fight, `ENEMIES.md`
- [x] **7. Test and balance,** alone and with four players

Steps 1, 3 and 5 are the big ones. After step 4 players can already use it, before any enemy does. Old and new builds can't play together after this, so the version has to go up before it is shared.

### Built as suggested

- [x] Do hangars take a gun mount (suggested), or does every ship get a slot of its own for them? With a slot everybody has wings all the time, which is louder and makes the Nest less special
- [x] After the target is destroyed, do wings come home (suggested), or look for the next one by themselves? Coming home makes orders matter more, but needs more clicks
- [x] Do the Nest and the Drone bay change to the new system (suggested), or stay next to it?

## Step 2: every weapon level is a choice of two

**Built, and every upgrade was measured with bots.** The numbers are still first guesses. On the way a bug was fixed: the Repair beam rounded every pulse up to a whole point, so it repaired 5 hull per second and not 3.3.

Before, every level was 25% more damage, up to +3, and nobody noticed that in a fight.

### The idea in short

- Weapons belong to one of **eight types,** by the way they fire. Every type has **four upgrades.** No weapon has any of its own.
- **Every level is a choice between two** of them, drawn at random from those that the weapon doesn't have yet. With three levels and four upgrades there are always at least two left, and a weapon at +3 has three of the four.
- **An upgrade is for all weapons of the same name** that a player has, big or small, also those that are bought later. Six Pulse blasters get better together.
- **An upgrade is final.**

| Level | What happens |
|---|---|
| **+1** | Two of the four are offered, you take one |
| **+2** | Two of the other three |
| **+3** | The last two |

- In every type, one upgrade is simply strong, such as 50% more damage. The others save ammo or power, or change what you aim at, where you fly or when you fire.
- They work together, so the order matters. More bolts and Discharge, for example, are both better with the other one.
- The 25% for every level are gone. What a level brings is what you chose.
- Nothing pulls everything into one place, and nothing sets space on fire.

### The eight types

| Type | Weapons |
|---|---|
| **Guns** | Kinetic, Gatling gun, Scatter cannon, Salvo cannon, Harpoon, Railgun |
| **Blasts** | Plasma caster, Flak gun, Plasma mortar, Mine launcher, Main battery, Sun cannon |
| **Missiles** | Rocket launcher, Swarm launcher, Torpedo tube |
| **Beams** | Laser, Cryo projector, Beam lance |
| **Lightning** | Static coil, Arc emitter, Storm array |
| **Small guns** that fire by themselves | Pulse blaster, Point defense turret, Light flak cannon, Needle gun, Ion blaster, Plasma spitter, Micro missile rack |
| **Helpers** | Shield charger, Target painter (switched off for now) |
| **Hangars** (from step 1) | Fighter hangar, Bomber hangar, Fighter deck, Bomber deck |

### The upgrades

**Guns**

| Upgrade | What it does | Good for |
|---|---|---|
| **Heavy rounds** | 50% more damage | Always |
| **Piercing** | Shots fly on through the first enemy. The Railgun does that already, so every enemy it goes through makes its next hit 30% stronger | Enemies in a line |
| **Ranging** | Every hit in a row on the same enemy adds 10%, up to 60%. A miss starts again | Big enemies, and players who aim well |
| **Stopping power** | Hits push small enemies back and slow them by 30% for 2 seconds | Keeping them away from you |

**Blasts**

| Upgrade | What it does | Good for |
|---|---|---|
| **Big blast** | Reaches 50% further | Always |
| **Direct hit** | Double damage in the inner third of the blast | Big enemies, and players who aim well |
| **More shells** | Three shells instead of one, with 70% damage each. The Main battery fires 5 instead of 3, with 90%. The extra ones cost no ammo | Groups that are spread out |
| **Cloud** | Stays for 4 seconds, hurts whoever flies in and destroys missiles and craft | Closing a way, and defending |

**Missiles**

| Upgrade | What it does | Good for |
|---|---|---|
| **Big warheads** | 50% more damage | Always |
| **Homing** | Missiles turn toward whatever enemy is close in front of them. They have no target of their own, so the player still has to aim roughly | Fast enemies |
| **Fast loading** | Loads 30% faster, and every shot has a 50% chance to cost no ammo | Long fights |
| **Fast start** | Flies at full speed right away, and can't be shot down | Far away enemies, and Screeners |

**Beams**

| Upgrade | What it does | Good for |
|---|---|---|
| **Quick start** | The beam grows twice as fast | Short attacks |
| **Focus** | Gets stronger the longer it stays on the same enemy, up to 80% after 3 seconds | Big enemies |
| **Sweep** | Goes through everything in its line | Enemies in a line |
| **Efficient** | Needs 30% less power | Ships with little power |

**Lightning**

| Upgrade | What it does | Good for |
|---|---|---|
| **High voltage** | 50% more damage | Always |
| **More bolts** | Hits two more enemies | Swarms |
| **Discharge** | Bolts that find nobody go into the closest enemy, at half strength | Single enemies, where lightning is weak now |
| **Paralysis** | Small enemies that are hit can't fire for a second, at most every 4 seconds | Protecting the party |

**Small guns**

| Upgrade | What it does | Good for |
|---|---|---|
| **Heavy rounds** | 50% more damage | Always |
| **Sharp eyes** | Never misses because of its own inaccuracy, and reaches 25% further | Small and fast enemies |
| **Interceptor** | Double damage to missiles and craft | Defending |
| **Rapid fire** | Fires 50% faster | Weapons with an effect on every hit, such as the Ion blaster |

**Helpers**

| Upgrade | What it does | Good for |
|---|---|---|
| **Strong beam** | 50% stronger: shields charge ×1.3, or 22% more damage to the marked enemy | Always |
| **Long arm** | Reaches 50% further | Parties that fly apart |
| **Two at once** | Works on two targets at the same time | Three and four players |
| **Afterglow** | Goes on for 4 seconds after the beam is gone | Rocks in the way, and fast targets |

**Hangars**

| Upgrade | What it does | Good for |
|---|---|---|
| **Bigger wing** | 40% more craft: 5 become 7, and 10 become 14 | Always |
| **Dogfighters** | Double damage to craft and missiles | Defending |
| **First strike** | The first run on every new target does double damage | Changing targets often |
| **Quick deck** | Lost craft are replaced twice as fast, and every second one costs no spare | Long fights |

### Where upgrades come from

| Where | Which weapon | What it costs |
|---|---|---|
| **After every fight** | One of your own, drawn at random | It is one of the rewards, so nothing else from that fight |
| **Repair station** | Any of your own | The repair |
| **Market,** when there is one for sale | Drawn at random from your own | 60% of the price of the weapon |
| **Event,** in about 30% of them | You choose between two of your own, drawn at random. With only one weapon there is only that one | Nothing, it comes on top |

- After the weapon is clear, you always choose between two upgrades for it.
- **Rarity counts here too:** upgrades for a rare weapon come up as rarely as the weapon itself (common 4, uncommon 2, rare 1).
- Weapons that are already at +3 are never drawn.
- **Rewards after a fight:** an item, a repair, an upgrade, and as the fourth one credits or more hull. After an elite the large mount comes instead of the fourth, as long as it is missing.
- **A repair fills the hull and all ammo completely,** after a fight and at a station. Now it is 35 to 60 hull after a fight and 40% of the hull at a station.
- Markets stop selling weapons that are already at +1, because they sell upgrades now. An event that gives a weapon at +2 gives that weapon and two random upgrades for it.

A whole run brings about 14 of them to somebody who mostly takes upgrades. Enemies get tougher in every sector to make up for that.

### Choosing

- The weapon comes first, and then one of two cards: a name, one sentence, and a small moving picture. That picture is drawn by the code of the game, like in "What's new".
- What is offered stays the same until an upgrade is taken, so leaving and coming back doesn't help.
- The popup about a weapon always shows its four upgrades: those that it has in color, the others in gray. So everybody can see before buying what a weapon can become.
- Cards show the names of what a weapon has.

### How it works inside

- **Upgrades belong to the player, not to a single weapon** (`PlayerState.Upgrades`). Every item ID of that weapon gets them in the place of the old level, so every machine knows from the ID alone how to draw each shot.
- **One class for upgrades** (`WeaponUpgrade`, as data) and a `FiringType` in `WeaponData`. A new weapon only needs its type, and has its four upgrades at once.
- **About two thirds of them only change numbers** that exist: damage, blast, reach, piercing, bolts, speed, fire rate, heat, power. About 10 are new behaviour, and some share it: Ranging and Focus both count hits on the same enemy.
- The host decides if a shot costs ammo. Extra shells are sent with the shot, so that everybody sees the same ones.
- **Numbers on cards** come from the weapon and its upgrades together. Now they are only multiplied.
- Levels of shields, utility items and engines stay as they are. Utility items got their own options in [step 4](#step-4-upgrades-for-utility-items).

### Build order

- [x] **1. The frame:** types, upgrades as data, the list of each player, the cards and the popup, the page to choose
- [x] **2. Where upgrades come from:** rewards after fights, stations, markets, events, and the full repairs
- [x] **3. Guns and Blasts.** That is 13 weapons, and nearly everything that a new player has. Then stop and play it, before the rest is built
- [x] **4. Small guns, Missiles, Beams, Lightning and Helpers**
- [x] **5. Hangars,** when step 1 is done
- [x] **6. Test and balance:** none of the four may always be the right one. Bots can measure damage, but not if it is fun

Old and new builds can't play together after this either.

### Decided by the user

- [x] The two on offer are random
- [x] An upgrade is final
- [x] An upgrade is for all weapons of the same name
- [x] Markets sell upgrades for 60% of the price of the weapon, when they come up
- [x] Upgrades also come after every fight and in about 30% of events, and repairs fill everything

### Built as suggested

- [x] Cooling makes a beam cool down twice as fast. Before, it did nearly the same as Efficient, only worse
- [x] From NG+4 on, repairs only fill three quarters

## Step 3: a run that is three times as long, and a map that looks less perfect

**Built, and tested with bots:** 240 whole runs without the fights, and two players from the first stop to the end, also with NG+10. The numbers are still first guesses.

### The idea in short

- A run goes through **three sectors.** Each one has a map of its own with 10 stops and a boss at the end, so 30 stops instead of 10.
- Everything that the party has stays with it: ships, equipment, credits and upgrades.
- One long map with 30 stops would be easier to build, but nothing scrolls in this game, and a boss every 10 stops gives a goal that is never far away.

| Sector | What it is like | Boss |
|---|---|---|
| **1. The border** | As the first stops are now: small enemies, simple fights, cheap weapons | **New:** a large ship with two hangars, two large missile weapons and two small weapons, or The Flagship |
| **2. The deep** | Special enemies, more surprises and conditions, nebula and gas more often | The Hive or The Kraken |
| **3. The core** | Rare enemies in most fights, variants everywhere, the hard fights | The Capital ship or The Ring |

Each sector also gets its own background color, so that it feels like moving on.

### Between two sectors

- Everybody gets a full repair and all ammo.
- A destroyed ship doesn't come back by itself. How a new one works is in [a new ship](#a-new-ship).
- A reward that only bosses give: one of three **rare** items.
- The next map appears, and the run is saved.

### A new ship

- It costs 400 credits, as now, on the reward screen and in markets.
- It is always the Hauler, with the standard drive and the Basic shield, and nothing else. What was on the old ship and in the storage is gone with it. Upgrades stay, because they belong to the player (step 2).
- Its owner gets 1,000 credits on top of what is left, and a shop with the same kinds of things as the loadout at the start, right away.

### What has to be spread over 30 stops

| What | Now | Then |
|---|---|---|
| **Threat** | Grew by 10% for every stop, until stop 6 | 5% for every stop, until the end. Each sector starts 10% easier than the last one ended |
| **Weapons in shops** | Come in steps at stops 1, 3, 5 and 7 | Steps at stops 1, 5, 10 and 15 |
| **Enemies** | All kinds can come from stop 7 on | New kinds in every sector, so that there is still something new after stop 20 |
| **Upgrades (step 2)** | – | About 14 in a run. Enemies have 20% more hull and do 10% more damage in sector 2, and 45% and 20% in sector 3 |
| **Credits** | 150 for a fight | The same, and 400 for a boss. Everything costs 15% more in sector 2 and 30% more in sector 3 |
| **Fights** | 20 normal ones and 12 elites | A run needs about 15 and 4, so hardly any comes twice. Few are for the first stops, so sector 1 needs some more |
| **Events** | 16 | A run needs about 6. Enough |
| **NG+10** | Two bosses at the end | Two bosses at the end of sector 3 |

### The map with a bit of noise

Now all stops are exactly on a grid.

- Every stop is moved a bit at random: up to 18 px to the side, and up to 24 px up or down.
- The stops are 92 px wide and only 107 px apart now, so there is no room for that. They become **round signs of about 50 px,** with the name of the fight below.
- The ways between them become slightly bent lines instead of straight ones.
- The number of stops next to each other changes more, from two to five, so some parts are narrow and others wide.
- A few dim stars, rocks and clouds lie behind it, different in each sector.
- **Nothing may overlap:** after moving them, two stops are always at least 70 px apart, and ways never cross. If they do, that stop goes back toward the grid.
- The noise comes from the seed of the map, so everybody sees the same one, and it looks the same when a saved run is continued.

It is only how the map looks. Which way leads where is made as before.

### How it works inside

- `RunState` gets the sector. `Row` stays 0 to 9 inside of a map, and a new `Depth` counts from 0 to 29. Whatever asks how far the party is has to use `Depth`: the threat, `FirstRow` of weapons, enemies and fights, and markets that sell more later.
- Beating a boss in sector 1 or 2 makes a new map instead of ending the run. NG+10 already goes on after a boss, so a part of that exists.
- Old saves can't be continued, so `SavedRun.Format` goes up. Old and new builds can't play together.

### Build order

- [x] **1. The map:** round signs, noise and bent ways. It doesn't need anything else, so it can also be built before steps 1 and 2
- [x] **2. Sectors:** three maps in a row, what happens between them, and the texts that say "stop 4 of 10"
- [x] **3. Spreading everything** from the table above over 30 stops
- [x] **4. The new boss** for sector 1
- [x] **5. A new ship** comes empty, with 1,000 credits and a shop
- [x] **6. More content** for sector 1, and backgrounds
- [x] **7. Test and balance:** whole runs with bots, and how many credits and upgrades a party has at each stop

### Decided by the user

- [x] Three sectors with a boss each
- [x] No other lengths of a run for now
- [x] The new boss is a large ship with two hangars, two large missile weapons and two small weapons
- [x] A destroyed ship doesn't come back for free. A new one still costs 400 credits, but it is always the Hauler, **empty,** with the standard drive and the Basic shield. Its owner gets 1,000 credits and a shop like at the start of the game, right away

## Step 4: upgrades for utility items

**Built and tested with bots.** All numbers are first guesses, so they need real fights.

Before this, weapons had upgrades and utility items didn't. The only ones that were better than normal came from two events, and that was just 25% more of everything for each level.

### The idea in short

- **Every utility item can be upgraded once,** and then you choose between two options. There are only these two, so both are always offered.
- Unlike weapons, every item has **two options of its own,** because no two items work the same way.
- The two always pull in different directions: mostly one makes the item better at what it does, and the other one gives it a second use.
- An upgrade is final, and it is for every item with that name that a player has or gets later. It stays after losing the ship. All of that is the same as for weapons.
- The old 25% for a level is gone for utility items.
- Every option is also useful for somebody who plays alone. Only the Shield link needs a teammate, as now.

**Two items change without any upgrade:**

- The **Decoy** lasts 5 seconds (was 9).
- **Emergency bulkheads** save the ship with 50% hull (was 1 hull), and then they are used up and gone. Before, they worked again after the next market. Nothing can hurt the ship for 2.5 seconds after that, as before. An upgrade for them stays for the next ones.

### The options

**For yourself and your ship**

| Item | Option A | Option B |
|---|---|---|
| **Afterburner** | **Long burn:** 5 seconds, not 2.5 | **Slip away:** missiles that follow you lose you while it burns |
| **Teleporter** (450 px, was 300) | **Double jump:** a second jump within 3 seconds is free | **Hard landing:** 40 damage to everything close to where you arrive, and small enemies are pushed away |
| **Anchor** | **Dig in:** you take 40% less damage while it holds | **Steady aim:** your big weapon loads twice as fast while it holds |
| **Repair kit** | **Plates:** also adds 15 armor | **Emergency:** repairs twice as much below 30% hull |
| **Armor plating** | **Thicker:** 75% of your hull as extra armor, not 55% | **Spare plates:** 15 armor comes back after every fight |
| **Emergency bulkheads** | **Full shield:** your shield is also full when they save you | **Last stand:** all your weapons fire twice as fast for 6 seconds after it |

**Shields and power**

| Item | Option A | Option B |
|---|---|---|
| **Directed shield** | **Thick:** stops 45 damage, not 25 | **Reflector:** shots that hit it fly back, with half of their damage |
| **Shield link** | **Long link:** 9 seconds, not 5.5 | **Both ways:** their shield also covers you |
| **Shield wave** | **Held back:** you keep a third of your shield | **Ring:** goes in all directions, but only 450 px far |
| **Power wave** | **Full force:** doesn't get weaker on its way | **Short circuit:** small enemies that it hits can't fire for 2 seconds |
| **Reserve battery** | **Bigger:** 110 power, not 68 | **Generator:** also makes 1.5 more power per second |
| **Overcharge** | **Safety fuse:** your shield only falls to half, not to nothing | **Free fire:** your shots cost no ammo and no power while it lasts |

**Against enemies**

| Item | Option A | Option B |
|---|---|---|
| **EMP pulse** | **Long stun:** 5 seconds, not 3 | **Shield breaker:** shields of all enemies in it are gone |
| **Decoy** | **Remote:** appears where your cursor is | **Long life:** 8 seconds, not 5 |
| **Slow field** | **Follows you:** moves along with your ship | **Thick air:** also slows the enemies in it, not only their shots |
| **Smoke screen** | **More smoke:** 450 px and 10 seconds, not 330 px and 7 | **Choking:** small enemies in it can't fire |
| **Fire at will** | **Longer:** 8 seconds, not 5 | **Iron wall:** small weapons don't miss meanwhile, and do double damage to missiles and craft |
| **Sentry turret** | **Second barrel:** twice the damage | **Shield relay:** also charges the shields of all ships of the party within 350 px, 2 per second |
| **Supply drone** | **Full load:** 35% ammo, not 20% | **Batteries:** also brings 50 power and 20 shield |

### Where the upgrades come from

The same places as for weapons, and out of the same pot:

| Where | What |
|---|---|
| **After every fight** | One of your weapons or utility items, drawn at random |
| **Repair station** | Any weapon or utility item you have |
| **Market** | When there is one for sale, it can also be for a utility item. 60% of the price of the item |
| **Event** | You choose between two of your things, and one of them can be a utility item |

- Rarity counts as everywhere: a Decoy comes up more rarely than an Anchor.
- An item that is upgraded is never drawn again.
- There are not more upgrades in a run than now. With four utility items and about eight kinds of weapons, about one in five or six that you are offered is for a utility item.
- Events that give an item at +2 give a utility item with one random option.

### Choosing

- The same page as for weapons, with both options beside each other. Instead of a moving picture it shows the picture of the item and what changes, for example "3 s → 5 s". Moving pictures can come later, when it is clear which options stay.
- The popup about an item always shows both options in gray, so everybody sees before buying what it can become.
- Its name says it: "EMP pulse +1", with the name of the option on the card and in the popup.

### How it works inside

- `PlayerState.Upgrades` and `UpgradeOffers` already count by item ID, so utility items fit in. `RunState.FindUpgradable` has to return items and not only weapons, and ask each one how many levels it has: three for weapons, one for utility items.
- The place of the level in the item ID says which option it is, like the bits of weapons. `GameData.GetPower` is always 1 then.
- **An option is one line in `UtilityUpgrades`:** a name, a text, and the numbers that it changes (strength, duration, cooldown, radius). About a third of them need nothing else.
- `ItemUpgrades` answers the same questions for weapons and utility items, so offers and screens don't have to know which one it is.
- The others need a case where the item does its work: `Run.UseUtility`, `Ship`, or the class of what it leaves behind. About 25 small ones, and some already exist for weapons: not firing for a moment, pushing away, double damage to missiles and craft, exact aim.
- The host and everybody else know the option from the item ID, so nothing new is sent.
- Old saves can have utility items with the old levels, so `SavedRun.Format` goes up. Old and new builds can't play together.

### Build order

- [x] **1. The frame:** the list of options, the item ID, offers for both kinds of items, the choosing page and the popup
- [x] **2. Options that only change numbers**
- [x] **3. Options for yourself, shields and power**
- [x] **4. Options against enemies**
- [x] **5. Test:** every option alone in the lab like the weapon upgrades, 240 runs without fights for the offers, and two players for the Shield link, the Sentry turret, the Decoy and the bulkheads

### Built as suggested

- [x] **Held back** hits as hard as with the whole shield. With less force it would have been a loss
- [x] Shots that the **Reflector** sends back turn toward enemies. Without that nearly all of them missed, because whoever fired had moved on
- [x] A **Double jump** that isn't used within 3 seconds is lost, and the cooldown counts from the first jump
- [x] The icon of used up bulkheads stays gray until the fight is over, with "used" on it

### Tested

- All 19 items without an upgrade and with both options. The numbers are those of the tables above
- 240 whole runs without fights: no problems. A run has about 15 upgrades, and 2 of them are for utility items
- 15 real fights with a bot that uses upgraded items all the time: no errors
- Not tested: if both options of an item are worth the same. That needs real players


### Not now

The user doesn't want to think about these yet:

- [ ] More upgrades in a run. Until then utility items share them with weapons
- [ ] Upgrades for shields and engines. Until then they keep their old levels from events

## Ideas for after that

Not started, and not decided.

- **Modules:** passive items from elites that change how you play.
  - *Quick hands:* the first shot after switching weapons does 50% more damage
  - *Last spark:* when your shield breaks, all guns reload at once
  - *Scavenger:* every destroyed enemy brings a little ammo
  - *Heat sink:* energy weapons cost less power while your shield is full
  - *Ramming prow* needs another idea, because both sides always get the same damage in a collision
- **Combos between players:** enemies slowed by the cryo projector take extra kinetic damage, and lightning jumps further between shocked enemies
- More arena layouts
- Discussed and left out for now: item drops from destroyed enemies, switching power between guns, shield and engines, and extra damage from behind
- **Joining friends without opening a port,** with a code. Two ways, both planned in detail: [our own relay server](#extra-idea-our-own-relay-server) while the game is only for friends, or [Epic and later Steam](#extra-idea-joining-friends-without-opening-a-port) if it is sold

### Extra idea: our own relay server

**First choice as long as the game is only played with friends. Steps 1, 2 and 5 of the build order are built, and simpler than planned here: what the server really does is in its [README](../relay%20server/README.md).** A small program on a server with an address of its own. The host connects to it and gets a code such as `K7QM4X`, friends type the code, and the server passes everything on between them. Everybody connects outwards, so no player opens a port. The server never knows the rules of the game, and the host's PC still runs it.

If the game is sold one day, [Epic or Steam](#extra-idea-joining-friends-without-opening-a-port) is the better way, because every sold copy would depend on this server.

#### Tried on 23 December 2026

A throwaway server and an empty Godot 4.7.1 project, all on one PC. Not the game itself, and not over the internet.

| Question | Answer |
|---|---|
| Does Godot's normal connection (ENet) work through a relay that only passes packets on? | Yes, with the host as ID 1, `AuthCallback` and `ServerRelay = false` |
| Several friends at once? | Three through the relay, and a fourth by IP address **in the same party** |
| `UnreliableOrdered`? | Works as now. With 5% of all packets lost nothing came out of order, and everything reliable arrived. So [the change of the snapshots](#the-one-real-problem-snapshots) is only needed for Epic and Steam |
| A friend's game crashes? | The host noticed after about 3 seconds, with the times of `SetPatience` |
| Wrong code? | The server says so right away |

#### How it works

1. The host starts the game's server on port 9999 as now, and also opens a line (TCP) to the relay: "I want to host". The answer is a code.
2. A friend sends the code. The relay opens a **lane** for the two of them, which is one UDP port of its own, and tells both the number of that port and a secret.
3. Both send their secret to the lane, from the same socket that the game uses (`ENetConnection.SocketSend`). Now the relay knows where both are, and both routers let its answers in.
4. The friend joins the address of the relay with the port of the lane, like any other host. From then on the relay only passes packets from one to the other.

- **Every friend needs a lane of their own.** With one port for all of them the relay couldn't know who an answer of the host is for.
- Both repeat the secret every few seconds. When a router changes the address in the middle of a fight, the lane goes on.
- When the line of the host breaks, its lanes stay and the code waits a minute for it. When the host leaves, the code is gone.
- Whoever lost the connection comes back with the same code, as now with the address.

#### The server

| | |
|---|---|
| Language | C# with .NET 10, the same language as the game. Supported until November 2028, and already installed on this PC |
| Packages | None, only the sockets of .NET |
| Runs on | Linux (Debian) as a service that starts again by itself. One file, built on Windows, with .NET inside |
| Remembers | Nothing. No database, no accounts, and no names or addresses on the disk |
| Ports | TCP 9998 for codes, UDP 10000–10159 for lanes: 20 parties with 8 lanes each |
| Where it is | `server/` next to the game, with a `.gdignore`. `Space.csproj` needs `<Compile Remove="server/**" />`, or the game compiles it too |

| File | What it does |
|---|---|
| `Program` | Settings, start, and one line in the log every hour |
| `Lobby` | Codes and parties, and what is said on the TCP line |
| `Lane` | One UDP port between the host and one friend |
| `Limits` | Who asks too often |

**What is said on the line** is one line of JSON each: `host` → `code`, `join` → `lane` (port and secret, to both) or `wrong`, `full` and `busy`. The first one has a number for the version of these messages, so that an old game hears "please update".

**So that strangers can't misuse it:**

- The relay never sends anything to an address that hasn't shown a secret first. Otherwise it could be used to flood others
- 3 parties and 10 tries of a code per minute for each address. A code has 6 characters out of 32, so guessing one is hopeless
- 300 KB per second for each lane at most, and a lane that is silent for 30 seconds is closed
- The join check (version, full, started) stays with the host
- Nothing is encrypted, the same as now. The relay sees the traffic, but friends no longer see the host's address

#### What changes in the game

- **`RelayClient`, a new class:** the line to the relay, the code and the secrets. The only file that knows about the relay.
- **`NetworkManager`:** `HostGame` also asks for a code. `JoinGame` takes a code or an address, and a port. Everything after that stays: the join check, coming back, `SetPatience` and all RPCs.
- **The host never has to choose.** A party has a code and an address at the same time, so somebody in the same home joins directly.
- When the relay can't be reached, hosting works as now, and the lobby says that there is no code.
- The game knows the server by a name and not by its number, so that it can move. A free one, for example from DuckDNS, is enough.
- Old and new builds can still play together by IP address, because no RPC changes.
- The screens are [the same as in the plan for Epic](#the-screens), without the button "Host by IP address".

#### Where it runs

**Traffic is small.** The host sends about 150 KB per second for three friends, so a full party is about 1.2 Mbit/s in and the same out, or half a GB per hour. The smallest server there is can do that. Prices are from 23 December 2026.

| Choice | Price | For and against |
|---|---|---|
| **[UpCloud](https://upcloud.com/pricing/), Helsinki** (suggested) | About 3 € a month, plus VAT | A big Finnish company. 1 GB of memory, and [0.5 TiB of traffic](https://upcloud.com/docs/products/networking/network-transfer/), which is hundreds of hours with a full party. Billed by the hour, so it can be stopped any time. The euro price is from a comparison, because their own page couldn't be read |
| **[No Ack](https://finnishvps.com/), Helsinki** (cheapest) | About 16 € a **year** (180 SEK) | 1 GB of memory, 100 Mbit/s, an address and backups. A small Swedish company. Its page says both that Helsinki can be ordered and that it can't yet, so ask first |
| [FinlandVPS](https://finlandvps.com/vps-suomi), [HIP-Hosting](https://hip.hosting/blog/vps-finland-helsinki), Helsinki | $3 a month | Nothing better than UpCloud for the same price, and less known |
| [Kalliodata](https://kalliodata.fi/vps.php), Helsinki | 7.99 € a month | Finnish, no limit on traffic, but more than is needed |
| Hetzner, Helsinki | About 6 € a month, plus VAT | Used to be the cheap one, but got more expensive in 2026, and the small ones were sold out |
| **Raspberry Pi** at home | About 65 € once | See below |

**No Raspberry Pi, unless there is one already.** It is fast enough, but:

- A Zero 2 W with power supply, case and memory card is about 65 € ([29.90 € for the board alone](https://piikauppa.fi/kauppa/mikrokontrollerit/raspberry-pi/raspberry-pi-zero-2-w/), and sold out). That is about four years of No Ack, or a year and a half of UpCloud.
- It needs open ports at home, which is what this is all about. In mobile broadband that only works with a public address (Elisa has one for free, but it has to be [turned on](https://elisa.fi/asiakaspalvelu/aihe/mobiililaajakaista/ohje/ip-osoitteet/)).
- Friends learn the home address, and when the internet at home is down, nobody can play with a code.

The same program runs on both, so moving later is easy.

#### Build order

- [ ] **1. The server,** with a test that plays host and friends without Godot: codes, lanes, lost packets, limits, and a host that comes back
- [ ] **2. `RelayClient` and `NetworkManager`,** with bots on one PC: four players, a whole fight, somebody who comes back, and one by IP address in the same party
- [ ] **3. Over the internet for free:** the server on this PC with its ports open, and one friend from another home. Only then pay for one
- [ ] **4. Rent it and set it up:** a login only with a key, a firewall with only these ports open, updates that install themselves, and the service. Everything written down step by step in `server/README.md`
- [ ] **5. The screens** and all messages
- [ ] **6. A whole run** with friends, and look at the delay. Everything takes the way through Helsinki, which is short for players in Finland

An assistant can do 1, 2 and 5 alone. The user has to do the renting and play with friends.

#### To decide

- [ ] UpCloud (known and billed by the hour) or No Ack (cheapest)? Nothing waits for it before step 4
- [ ] How long should the server run? When it is stopped, codes stop working, and playing by IP address is still there

### Extra idea: joining friends without opening a port

**For when the game is sold.** For playing only with friends, [our own relay server](#extra-idea-our-own-relay-server) is the first choice.

**A plan only, nothing in the game has changed for it.** The facts below were looked up on 23 December 2026, partly in the source code of the plugins. Nothing was tried yet.

Now the host has to open UDP 9999 in the router, or everybody installs Tailscale. Instead, the host presses Host and gets a code such as `K7QM4X`, and the friends type it in. Later, on Steam, they click "Join game" on a friend. Nobody types an IP address.

#### Suggested: Epic for the connection, Steam later for the friends list

1. **Now: Epic Online Services (EOS)** with the plugin [EOSG](https://github.com/3ddelano/epic-online-services-godot). It finds the host by a code and connects without an open port. It is free, also for games that aren't sold by Epic ([licensing](https://onlineservices.epicgames.com/licensing)), and players need no Epic account.
2. **Later, only if the game comes to Steam:** Steam's friends list and invites on top. An invite just carries the code, and the connection stays the same. So friends with and without Steam can play together, and there is only one kind of connection to look after.

Epic could do friends lists too, but not well for this game: every player then needs an Epic account, Epic has to review the game's name and logo first, and on Windows the game has to be started through an extra program of Epic. The code needs none of that.

| | EOS with a code | Friends list of Epic | Steam |
|---|---|---|---|
| No open port | Yes | Yes | Yes |
| What players need | Nothing | An Epic account | Steam, and the game in their library |
| What it costs | Nothing | Nothing | [$100 once](https://partner.steamgames.com/doc/gettingstarted/appfee), back after $1,000 of sales |
| What we need first | A developer account | The same, and a review by Epic | A Steam partner account and an app of our own |
| Joining | Type a code | Click on a friend | Click on a friend |
| C# | In the plugin | In the plugin | Only from others, and none for the connection itself |

If EOS fails the test in step 1, the next ones to try are Steam for everything ([GodotSteam](https://codeberg.org/godotsteam/godotsteam) has a peer for Godot's RPCs), and then [noray](https://github.com/foxssake/noray) on a small rented server.

#### How it works

- **Finding the host:** a lobby at Epic. The code is the ID of the lobby, and it is invite only, so nobody finds it by searching.
- **Connecting:** both PCs send to each other at the same time, so that their routers let the answers in. When a router doesn't allow that, Epic's relay passes everything on. Both happen by themselves.
- **The host's PC still runs the game.** Rules, saves, votes and coming back into a run don't change.
- **The host's internet still matters**, also through the relay.

#### What was checked

| Question | Answer |
|---|---|
| Godot 4.7 and C#? | Yes. EOSG 3.1.0 is from 17 December 2026, its sample project needs 4.7, and it brings C# classes |
| Does the host have ID 1? | Yes, with both plugins |
| Big packets? | Epic carries 1,170 bytes, and the plugin splits bigger ones. When one part of an unreliable one is lost, all of it is lost, as now |
| `UnreliableOrdered`? | **No, with neither plugin.** Both send it as reliable instead. See below |
| Windows and Linux builds? | Both. The export puts the files next to the game, about 22 MB on Windows, and they have to be in the zip |
| Two copies on one PC? | They count as the same player. So bots and tests on one PC keep using the IP address |
| Do both kinds work at once? | No. A party is either hosted with a code or by IP address |

#### The one real problem: snapshots

Snapshots, craft and input use `UnreliableOrdered` (`ReceiveSnapshot`, `ReceiveCraft` and `ReceiveInput` in `RunManager`). Both plugins turn that into reliable. Then one lost packet holds up everything behind it, and the fight stutters exactly when the connection is bad. In a test on one PC nobody would notice.

The fix is small, and works with every kind of connection:

- All three become `Unreliable`, and the game itself throws away what comes too late.
- Snapshots and craft already carry their time: ignore those that aren't newer than the last one. This has to be the first thing in `AddSnapshot` and `AddCraft`, because hulls are written before the snapshot is stored.
- Input gets a running number, and the host remembers the last one of each player. It starts again with every fight, and when somebody comes back.

Old and new builds can't play together after that, so **ask about the version** before it is shared.

#### What changes in the game

- **`NetworkManager`:** `_peer` becomes a `MultiplayerPeer` instead of an `ENetMultiplayerPeer`. Only `HostGame`, `JoinGame`, `SetPatience` and `OpenPort` know about ENet. The first two get a second way, and everything after that is the same: the join check, "not yet", coming back, and all RPCs.
- **`OnlineService`, a new autoload:** starts EOS, logs in without an account, makes a lobby, joins and leaves one. The only file that knows about Epic. It uses `HLobbies` and `EOSGMultiplayerPeer` of the plugin and not its `HMultiplayer`, because that one introduces the players in its own way and also takes over closing the game.
- **The peer in C#:** the plugin has no C# class for it, so it is made with `ClassDB.Instantiate("EOSGMultiplayerPeer")` and used as a `MultiplayerPeer`. Its two own methods are called by name.
- **The join check stays with the host.** The lobby doesn't need to know the version, or if the run has started, because the host already says all of that. The lobby has a few spare places, as the connection does now, so that a fifth player hears "full".
- **The lobby stays open during a run**, because whoever loses the connection comes back with the same code. The code is saved like the last address is now.
- **Host migration off.** Only the host has the state of a fight.
- **`SetPatience`** only works with ENet. With a code the game has to notice by itself that somebody is gone: every client sends a tiny message each second, and the host lets go of whoever is silent for 4 seconds in a fight and 30 anywhere else. Clients do the same with the host.
- **`JoinTimeout`** goes from 5 to about 15 seconds for codes, because logging in, the lobby and the relay all take time.

#### The screens

**Start page**

- [ ] One field for a code **or** an IP address. Six letters and digits are a code, everything else is an address
- [ ] **Host** makes a party with a code. "Host by IP address" is a smaller button, and the guide about ports and the addresses move behind it
- [ ] Without internet or when Epic is down: say so, and that hosting by IP address still works

**Lobby**

- [ ] The code, big, with a copy button, instead of the address and the button for the router
- [ ] Codes have no 0, O, 1 or I, because they look the same. Small letters and spaces are fine when typing

**Messages:** wrong code, no internet, Epic can't be reached, and the host doesn't answer. "Full", "different version" and "already started" exist.

**Pause menu**

- [ ] The code during a run, so that the host can tell it to somebody who has to come back on another PC

#### Preparation, only the user can do this

Nothing of this costs money or changes the game.

- [ ] Make a developer account at [dev.epicgames.com/portal](https://dev.epicgames.com/portal) and an organization, and read the terms before accepting them
- [ ] Make a product for the game there
- [ ] Make a client with a policy of its own: "User is required" on, and only what lobbies and peer to peer need. Nothing else, because everybody can read the keys in a build
- [ ] Write down the IDs of the product, sandbox, deployment and client, and the client secret. They go into a file that git ignores and the export includes, not into `project.godot`. **Never send them in a chat**
- [ ] Find a friend, or a second PC with a phone as hotspot. One PC alone can't test this
- [ ] For Steam nothing yet. The $100 are only worth it once it is clear that the game goes there

#### Build order

- [ ] **1. Test it outside of the game:** an empty project with Godot 4.7.1, C# and the plugin. Two PCs on different networks. Stop here if it fails
- [ ] **2. Snapshots and input** without `UnreliableOrdered`, still by IP address. Useful by itself, and bots can test it, also with packets that are lost on purpose
- [ ] **3. The connection:** `OnlineService`, and `NetworkManager` with two ways. A whole run with a friend, also through the relay (`HP2P.SetRelayControl` can force it)
- [ ] **4. The screens** and all messages
- [ ] **5. An exported build** for Windows and Linux on a PC without Godot, and what Windows and antivirus programs say about it
- [ ] **6. Steam,** only if the game goes there. See below

#### What step 1 has to answer

- **Does it work with an antivirus that scans connections, such as Avast?** This is the most likely way to fail: the lookup of the internet address already had that problem with Godot's own requests (`FindPublicAddress`). Try it first, on the user's own PC.
- Can the code be the ID of the lobby (`CreateLobbyOptions.LobbyId`, with `EnableJoinById`)? If not, the code becomes an attribute that is searched for. That is slower, because a new lobby only shows up in searches after 3 to 7 seconds.
- Do `AuthCallback` and `ServerRelay = false` work with the plugin's peer? The join check relies on both.
- How long does it take to notice that the other PC is gone, when its cable is pulled?
- How much slower is the relay? Snapshots are about 50 KB per second for each friend, so 150 KB for a host with three.
- What are Epic's limits for lobbies and traffic? Their own pages about it couldn't be read for this plan.

#### Steam, if the game goes there

- The host also makes a Steam lobby for friends, and writes the code into it. That lobby does nothing else.
- "Join game" and invites start the game with `+connect_lobby` and the ID, or tell the running game ([Steam's page about lobbies](https://partner.steamgames.com/doc/features/multiplayer/matchmaking)). The game reads the code from it and joins as if it had been typed.
- A button "Invite friends" in the lobby, only shown when the game was started by Steam. Without Steam everything works as before.
- For only this much, a plain C# library such as [Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET) could be enough, without another Godot plugin. To be tried then.
- Friends can play before the release: with [beta keys](https://partner.steamgames.com/doc/features/keys), up to about 2,500, or with Steam Playtest. The store page has to be up for two weeks before the release.

#### Later, if it is wanted

- **Open games** for strangers: a list with host, players, difficulty and NG+ level. It needs a way to remove a player first
- Not planned: another player taking over when the host leaves

#### To decide

- [ ] Will the game be sold on Steam? Without that, step 6 is never needed
- [ ] Is it fine that codes depend on Epic? If they ever stop it, playing by IP address is still there

# What is built

How the parts of the game came to be, with their numbers. Everything here is built and tested with bots. What is still open is at the top.

## Burst emitter

A medium energy weapon from stop 5 (item 34, 650 credits, common): tiny green bolts with a fading green trail, in bursts of five 0.06 seconds apart, spread over 4 degrees (`BurstGun`). On average 6 a second with 9 damage each, about 54 damage per second, the same as single shots. A burst that has begun is finished when the button is let go. It takes 1.5 power per shot, about 9 per second, like the Arc emitter. Its firing type is Gun, so it has the four upgrades of guns. For comparison: Gatling gun 60 kinetic damage per second, Kinetic 68.

## Built arenas and sight

Two normal fights in arenas made of walls instead of open space, and a rule for all fights: enemies only fire when nothing solid is in between. The details are in [ENEMIES.md](../ENEMIES.md#built-arenas).

- **The Hulk** (from stop 4): through a dead capital ship from the hangar to its core on the bridge. Sections with an engine room, a cargo hold, crew decks or a tunnel, bulkheads with blast doors, live cables, coolant vents, cables that hide, and wall guns.
- **Wreck field** (from stop 2): find lifepods that can only be seen from close by, in a field of debris with a few winding paths. The reward depends on how many are saved.
- Both grow with the party: more sections or paths, wider corridors from three players on, and more lifepods.
- Most walls can't be destroyed. Some blocks beside corridors can, with 600 hull and 200 armor, but they never open a way out of a corridor.
- Enemies that are there from the start wait in rooms until they see or hear a ship. Later ones jump into rooms far from the party.
- Decided: these are normal fights, not elites. The arrows to enemies stay, also through walls.

## More players, the laser and small weapons

- Every enemy gets 25% more hull, armor and shield for each player after the first. Leaders, boss parts and those that grow with the party keep their 60% instead.
- The Laser, Cryo projector and Beam lance take 35% more power for every second they stay on at full strength. With the basic and the antimatter reactor, the Laser lasts 3.8 and 5.8 s on a full Interceptor (4.2 s before with the basic one), the Cryo projector 4.9 and 7.6 s (6.8 and 18.5 s before), and the Beam lance 3.3 and 5.0 s on a full Hauler.
- Small weapons do 20% less damage to medium enemies (size from 65, such as the Ace, Aegis and Corsair) and 30% less to large ones (from 140, such as the Cruiser, Carrier and bosses).

## Twists, music, events, new elites and NG+

Built in one go and then tested with bots: every fight, surprise, condition, event choice and NG+ rule, alone and partly with two and four players. The numbers are first guesses.

### 1. Small things in every fight

**Leaks on damaged ships** (`HullLeaks`), for players and enemies. Each one is only a few pixels:

| Hull left | Leaks on a big ship | On a small one | What it looks like |
|---|---|---|---|
| Below 60% | 1 | 1 | A few gray pixels now and then |
| Below 40% | 3 | 1 | A thin, steady trail, and a spark sometimes |
| Below 20% | 6 | 2 | Many gray and orange pixels, sparks all the time |
| Below 10% | 9 | 3 | The same, and the leaks burn and flicker |

- [x] They stay at the same places until the hull is repaired, and the pixels stay behind as a trail. Only the hull counts, not armor or shield
- [x] Below 20% the own ship also hisses quietly
- [x] The game runs just as fast with them. The options have a switch for fewer effects

**The others:**

- [x] **Aim line:** a very thin and faint line shows where the active medium or large weapon points right now, and stops at the first thing it touches. A Broadside has one for every gun that can point at the mouse. It can be turned off in the options
- [x] **Focus key** (hold Shift): all small weapons fire at the enemy closest to the mouse, and own craft follow. Missiles that are close still come first
- [x] **Pings** (middle mouse button) mark an enemy or a place for everybody for 5 seconds. Only in fights, because the map has votes and events have suggestions
- [x] **A first fight that explains itself:** short lines, one at a time, and the first fight of somebody new is always Patrol. The options can show them again

### 2. Surprises and conditions

**Surprises** come once, in the middle of a fight, when half of the enemies are gone or after 60 seconds, but never in the first 20. They pay credits, and the squads of that fight get less threat for them.

| Surprise | What happens |
|---|---|
| **Wormhole** | Opens close to a ship. After 3 seconds a Cruiser, a Carrier or later an Ace comes out, and fires 2 seconds after that. Before stop 5 it is already damaged. 75 credits for everybody |
| **Veteran** | An enemy with a name, twice the hull and one variant. 100 credits. It was called "the commander" in the plan |
| **Falling back** | The enemies that are left hide behind cover |
| **A friend** | A damaged patrol ship fights on your side. 75 credits if it survives |
| **The wreck** | A wreck with cargo drifts through |
| **Overload** | A reactor explodes after 12 seconds |
| **Cut off** | Two small wormholes, one on each side |

**Conditions** are a rule for the whole fight, and are shown before it: meteor shower, solar flare, jump gate, dark space and ion storm.

- [x] 25% of normal fights have a condition. Of those without one, 75% have a surprise, if it fits there. That is about one surprise in a run. The first guess of 40% was only one in every second run
- [x] None in the first fight, in races, elites and boss fights
- [x] **Danger stops** on the map have a condition and pay double. The map also shows the name of every normal fight
- [x] **Bonus goals** for 50 to 100 credits, and a **radio** line when something arrives
- [x] **Things in the arena:** fuel tank, old turret, repair buoy, broken satellite
- [x] **New fights:** Siege, Stranded, Hold out, Black box

### 3. Music

- [x] `MusicPlayer` plays a piece for the menu, travel, stops, fights (three of them), elites and bosses, and short endings
- [x] Fights don't have two layers, because no free piece had them. Instead the music sounds dull and far away while it is calm, and opens up when it gets dangerous
- [x] All pieces are CC0, so nobody has to be named. The options name them anyway, and the links are in `audio/music/CREDITS.md`
- [ ] The user listens to them. They were picked by their description and loudness, because an assistant can't hear them. To change one, put another file into `audio/music` and change the list at the top of `MusicPlayer.cs`

### 4. Events

- [x] 16 events (were 6), each with a picture
- [x] More than one page, choices that need an item, risks that are written on the button, and choices for one player only
- [x] Fights that fit, and a duel of one player against an ace. The others watch, and a lost duel doesn't end the run
- [x] Events remember: somebody you helped fights for you later, and somebody you cheated comes back as a Veteran
- [x] A mechanic who repairs on the way, a market at half price, and plans that show the boss and damage one of its parts

### 5. New elites

- [x] The Harvester, The Silent One, The Siegebreaker, The Mirror, The Commander, The Binary and The Nemesis. How each one behaves is in [ENEMIES.md](../ENEMIES.md)
- [x] Small weapons wait for the gap of the Mirror. Before that they destroyed their own ship, and nobody could stop them. What comes back does 20% of its damage
- [x] The Hive has more hull and splits into two chains when half of its segments are gone
- [x] The siege guns and new phases of the Capital ship have their own sounds

### 6. NG+

Comes on top of the difficulty. Every level keeps the rules of all levels before it, see `RunRules`.

| Level | New rule |
|---|---|
| **NG+1** | 20% more threat |
| **NG+2** | Enemies have 15% more hull, armor and shield |
| **NG+3** | Elites have 25% more, and one more squad |
| **NG+4** | Repairs fill only 75% of the hull and the ammo, and 15% of the ammo comes back after a fight (not 25%) |
| **NG+5** | Bosses have 25% more hull, armor and shield |
| **NG+6** | Surprises in 90% of the fights that can have one, conditions in 35%, and both at once |
| **NG+7** | Enemies do 15% more damage |
| **NG+8** | Special and rare enemies from stop 3 on, and The Warden can come out of a wormhole |
| **NG+9** | Markets are 20% more expensive, and the run starts with 80% hull |
| **NG+10** | The boss of sector 2 that the party did not meet comes after the last boss, with 50% hull and ammo in between |

- [x] Beating the boss opens the next level, but not on Easy. Everybody in the party gets it on their own PC, in `user://progress.cfg`
- [x] The lobby has the level and a list of all ten, and the map and the end of the run show it
- [x] **Logbook** on the opening page: won runs, the highest level, and every elite and boss that was beaten

### 7. Tested

- All 34 fights run and end without errors with one bot, and most of the new ones also with two. The longest ones were cut short. Full loadouts were used, and bots never miss, so elites only last 12 to 39 seconds. People need longer
- 6,400 random events, 880 runs on paper with all NG+ levels, and the shops again: no problems left
- Two players in a duel that was won, lost and left, two bosses in a row, four players with a wormhole and meteors

## What's new pages

- [x] When the game starts, it explains what is new, one page with a picture at a time. Every page is shown only once, and nothing opens when there is nothing new
- [x] What was shown is saved outside of the game folder, so it stays when the game is deleted
- [x] Closing early keeps the pages that weren't shown for the next start
- [x] Two pages for now: turning off the shield charging, and what is what in the indicators of the own ship, enemies and other players
- [x] The version is 0.8.0, so builds from before can't join

## After the second playtest

### 1. What the playtest showed

Built and tested with bots.

**Frigates couldn't be found,** because they stayed just outside of the screen, hid behind rocks and fled almost as fast as the Hauler.

- [x] **Targets have a yellow arrow**, bigger than the red ones and with the distance next to it. On the screen they have a yellow mark above them
- [x] Every fight says in its data which enemies are its target (`Targets`). One that is protected by another target gets its arrow when that one is gone:

| Fight | Yellow arrow |
|---|---|
| Missile line | Frigates |
| Convoy raid | Freighters |
| Carrier hunt | Carrier |
| Dead zone, Blackout | Jammers |
| The Warden, The Twin Wardens | Shield tenders, then the Wardens |
| The Foundry | Forges, then the core |
| Minefield captain, The Aces | The leader or leaders |
| Capital ship, The Hive | Only the parts that can be hurt right now |

- [x] The list before a fight shows targets first and marks them, and Missile line counts them at the top
- [x] The fourth player is pink now, because yellow is for targets
- [x] Missile line is won when all frigates are destroyed, and the others flee. Two come at the start and at least one later
- [x] Frigates stay 800 px away (was 950) and always fly at 40 (was 60, and 96 while fleeing)

**Scatter cannon**

- [x] Range 960 px (was 650), and the spread is 14° (was 18°)

**Too many giant asteroids**

- [x] Fewer big ones, and Asteroid ambush has rocks that can be destroyed. It uses the same layout as the asteroid belt, so its rocks are in other places every time. Rocks that break stun the Warden too:

| | Giant | Medium | Small | Destroyable | All |
|---|---|---|---|---|---|
| Asteroid belt | 1 (was 6) | 2 (was 7) | 3 (was 6) | 7 | 13 (was 26) |
| Asteroid ambush | 1 (was 5) | 2 (was 7) | 3 | 7 (was 0) | 13 (was 15) |
| Nebula | – | 1 (was 4) | – | 3 (was 0) | 4 |
| Gas field | – | – | 2 (was 6) | 4 (was 0) | 6 |

**Flying**

- [x] Ships start about 700 px apart (was 500)
- [x] Ships speed up just as fast backward as forward. Only an engine can change that
- [x] The top speed of all ships is half of what it was: Hauler 55, Interceptor 82.5. Engines multiply that as before
- [x] The Afterburner goes to 160 (was 320), so it is still about three times as fast as the Hauler
- [x] Blockade run is shorter (3,300 px, was 4,600) and has fewer enemies, because the way took twice as long

**Enemies follow the new speeds.** Built and tested with bots:

- [x] Most enemies are about a third slower, the slow and heavy ones about a fifth. The transport of the Escort and the freighters are slower too
- [x] Missiles 130 (was 190) and torpedoes 52 (was 105). They turn slower and last longer
- [x] The Warden warns for 3.6 seconds (was 1.6), stops turning in the last two, and charges at 140 (was 210) over the same distance
- [x] Lancers aim for 2.5 seconds (was 2), and their line stops moving one second before the shot (was half a second)
- [x] Squads come every 30 seconds (was 24) in fights without their own timing, because they need longer to arrive
- [x] Collisions hurt more and go right to the hull. Below a speed of 25 they do nothing, above it the whole speed counts. Both sides always get the same damage, which depends on the mass of both
- Straight shots stay as fast as they were. Enemies aim ahead, so the top speed of a ship hardly helps against them
- [x] Enemies do 20% more damage: guns, missiles, torpedoes, mines, Lancers and volatile explosions. Not the red zone of the Minefield captain, gas and rocks, because those aren't enemies
- [x] Nearly all fights run with bots and take about as long as before. The Blockade run is fine again. In about half of the others collisions do the most damage now, up to 158 in one fight
- [x] Gas only explodes from energy weapons. Other shots fly through it

**Small changes after that,** built and tested with bots:

- [x] All weapons of the players turn 50% faster. Later medium ones were made 30% slower again (1.05 radians per second) and large ones 60% (0.6). Small ones stayed
- [x] Ships stop faster than they speed up: the Hauler from full speed in 5.5 seconds (was 14) instead of 8 to get there, and in about 3 with the engine against it. Later all ships got 30% more acceleration and turning, so the Hauler now needs 6 seconds to its full speed
- [x] Missiles, rockets, torpedoes and explosions light up what is around them, and enemy missiles have a flame
- [x] **Players are capital ships.** Normal enemies are 55 to 75% of their old size and have about 30% less hull, but 40% more of them come. Bulwarks and Splitters are a bit bigger than the rest, Carriers are as big as before, and the Aces grew. The bosses stay as they were
- [x] The Hauler has 6 small mounts (was 2), the Interceptor 5 (was 3). Small weapons cost half, can be bought more than once, and every loadout starts with two Point defense turrets. Markets always have a small gun
- [x] Small weapons of a ship share their targets, and are together in two rows on the weapon bar
- [x] Even more enemies: 90% more than at first (was 40%), in bigger squads, and up to 24 at once. They have 20% less hull, armor and shield, fire 15% slower, and fly about 15% faster
- [x] They find their way: around long walls and out of corners, early past a ship instead of into it, on three circles instead of one, and they turn around at the edge of the map
- [x] Swarm launcher: the missiles circle around an invisible point that flies straight ahead at 250 for about 4 seconds. Nothing can stop the point. They don't look for targets any more, so the player has to aim
- [x] The market shows the own ship with its weapons, and a new one right after it is bought. Before, there was no picture of a ship at all

### After that: enemies from the start, and faster

Asked for by the user, built and tested with bots.

- [x] In most fights all enemies are there from the start and far away. Reinforcements come once at the most, mostly from the edge of the map and only rarely as an ambush close to the party
- [x] Holding out, protecting something and bosses still have one squad after the other
- [x] Enemies and their missiles are 40% faster and speed up faster too. Missiles, torpedoes and craft also turn 40% faster, so that they still fly the same curves. Dives and the charge of The Warden too. Shots, and the craft and missiles of the players, stay as they were
- [ ] Is it too hard now that everything is there at once, and can one still get away from torpedoes?
- [ ] Are the own hangars still worth it, now that enemy fighters (308) are faster than own ones (230)?

### Notes from a tester

Built and tested with bots, after notes from somebody who found the Hauler too slow.

- [x] The Interceptor is the ship that everybody starts with, and the Hauler is sold in markets. A ship only costs the difference to the own one, never below 0
- [x] The reward screen shows the own ship and storage like the market, and the window for choosing an upgrade shows what gets better
- [x] Beams take twice the power: Laser 48, Cryo projector 28, Beam lance 60 per second at full strength
- [x] Small weapons always aim and fire by themselves, also on a ship with nothing else
- [x] Fighter deck 1,200 and Bomber deck 1,500, twice the price of the small hangars
- [x] The large mount can also be opened in a market for 400. The Arsenal and the Reactor got one too, besides the Hauler
- [x] An opened large mount stays open until the end of the run, on every ship that has one, also after losing a ship
- [x] New utility item, the Fast charger: +20 power per second for 5 seconds, every 30 seconds, 450 credits. Options: **Longer** (8 seconds) or **Kick start** (also 40 power at once)
- [x] Reactors have a slot of their own: Basic (×1 and ×1), Advanced (×1.2 power, ×1.4 recharge, 500), High capacity (×2 and ×1, from stop 5, 800), Antimatter (×2 and ×2, from stop 10, 1,800). Prices and rarity are first guesses
- [x] Every market has ten offers: two ships, a small and a bigger weapon, two utility items, and four random ones, which can also be shields, engines, hangars or an upgrade. A shield isn't certain any more
- [x] All ships have 20% more top speed, acceleration, braking and turning
- [x] More shells: always two more shells and one in the middle, with 70% damage each (90% for the Main battery)
- [x] Shield tenders fly beside the one they protect, slower, and with a line that shows it
- [x] Torpedoes start slowly and turn very badly
- [x] What lies around in a fight has a name and a line of text below the mouse
- [x] The captured old turret can't be hit, but has less than half of the damage
- [ ] Later, if it is still a problem: more range for the short weapons, two different medium weapons in the first shop, Flak that is better against missiles
- [ ] Idea: Ricochet, a shot that jumps to another enemy for half damage, instead of Stopping power

### 2. The Capital ship

Built and tested with bots, and checked with pictures. The user changed the first idea: the ship doesn't move and nobody flies around it. It is so large that it fills the whole top of the map.

- [x] New look: a hull of 4,800 × 1,200 px, wider than the map, with its own pictures for every part. All of it is drawn by `tools/make_boss.py`
- [x] Nine parts in four phases: turrets, shield generators, siege guns, core. Together they have 1,940 hull, armor and shield for one player (was 830)
- [x] Generators are only open for a moment, siege guns fire wide lanes, and the core spins and fires in six directions
- [x] Small ships fly out of the hangar one after the other, instead of arriving from the edges
- [x] After half of the parts the Warden comes out of the hangar, which can't be destroyed
- [x] 25% ammo and 25 hull for everyone between two phases
- [x] The line at the top says which phase it is and what to do. Cables show what is next, and destroyed parts burn
- [x] The camera starts further out and looks further up in this fight, because the ship could hardly be seen
- [x] Bots alone need 3 to 6 minutes. They take 240 to 380 damage, which is too much for one ship without repairs

Left out from the first idea: a ship that turns, engines, and breaking apart at the end.

**The Hive** can be the last boss too. How it gets better is in step 6.

## Ships, enemies, weapons and utility items

**All four packs are built and tested with bots.** All numbers are first guesses. The elite The Silent One isn't part of it, it belongs to "New elites" above.

Everything here follows one idea: **the player is a capital ship in a cloud of small craft.** So new things should do at least one of these:

- Make the own ship feel big: heavy guns, broadsides, own small craft
- Ask for a decision, such as turning the right side to the enemy, or waiting for the right moment
- Give another answer to a swarm than "more small guns"

### Packs

Built in packs, so that every new threat comes together with something that answers it. Each pack can be played on its own.

| Pack | Ship | Enemies | Weapons | Utility items | Work |
|---|---|---|---|---|---|
| **1. Big guns** | Broadside | Cruiser, Fire ship | Main battery, Plasma spitter | Anchor, Fire at will | Medium |
| **2. Own swarm** | Nest | Strike wing, Screener | Drone bay, Micro missile rack | Sentry turret | Large, but all of it shares the code for small craft that fight for the players |
| **3. Boarders** | Engineer | Breacher, Leech, Aegis | Static coil, Harpoon | Supply drone, Emergency bulkheads | Medium |
| **4. Hide and seek** | Wraith | Veil, Monitor, and the elite The Silent One | Target painter, Mine launcher | Smoke screen (the Sensor pulse was removed later) | Medium |

Pack 4's elite, The Silent One, isn't built.

### Player ships

Before, there were two: the Hauler (2 medium, 6 small, 1 large to win) and the Interceptor (1 medium, 5 small). Each new one asks for another way to play. A ship can have nine guns at most, because more don't fit in the market.

| Ship | Hull | Speed | Mounts | What makes it special |
|---|---|---|---|---|
| **Broadside** | 120 | 48 | 4 medium, 4 small | Two medium guns on each side. They only reach 60° to the front and back of their side, but both fire at the same time. Turn the ship, not the mouse |
| **Nest** | 105 | 50 | 1 medium, 6 small | Four fighters of its own. The mouse tells them what to attack, and a key calls them back. A lost one comes back after 20 seconds |
| **Juggernaut** | 145 | 44 | 1 large (open from the start), 1 medium, 6 small | Starts with 30 armor, but has only three utility slots |
| **Engineer** | 100 | 60 | 1 medium, 5 small | Fifth utility slot, and all cooldowns are 25% shorter |
| **Guardian** | 120 | 50 | 1 medium, 6 small | A directed shield is built in and always up. It also covers teammates behind it |
| **Wraith** | 80 | 75 | 1 medium, 5 small | Silent running: with a key all guns are off, and enemies lose sight of it after 3 seconds. The first shot after that does double damage |
| **Arsenal** | 105 | 54 | 2 medium, 6 small | Holds 50% more ammo, but only 80 power. For missiles and kinetic guns |
| **Reactor** | 90 | 62 | 2 medium, 6 small | 180 power that comes back faster, but half the ammo. For energy weapons |

- Arsenal, Reactor and Juggernaut only need other numbers and pictures. They can come with any pack
- The Broadside takes the place of the older idea Gemini, which also fired two weapons at once

### Enemies

**Small craft,** for squads:

| Enemy | Cost | What it does | How to beat it |
|---|---|---|---|
| **Strike wing** | 4 for four | Four tiny craft fly over the ship in formation and drop a row of bombs. Their lane is shown before. Then they turn around far away and come again | Fly out of the lane, or shoot them while they come in. Flak is best |
| **Breacher** | 2 | Flies to the ship and clings to one gun, which is off for as long as it is there | Small weapons have to get it before it arrives. An EMP pulse or a Shield wave throws it off |
| **Leech** | 1 | Clings to the shield and takes 3 of it per second. Falls off when the shield is empty | Turn off shield charging with C for a moment, or shoot it |
| **Screener** | 3 | Shoots down rockets, missiles and torpedoes near it | Destroy it first, or use guns instead of missiles |
| **Veil** | 3 | Makes clouds that small weapons can't aim into | Aim yourself: a medium gun still hits what is inside |
| **Fire ship** | 2 | Burns, flies straight at the biggest group of players and explodes with a big blast | Destroy it early, best next to its friends. The blast hurts them too |

**Rare and big,** one in a fight from the fifth stop on:

| Enemy | Cost | What it does | How to beat it |
|---|---|---|---|
| **Cruiser** | 10 | Nearly as big as the Hauler. Turns its side to you and fires salvos. Its turrets and its engine can be destroyed one by one | No engine: it can't turn its side any more. No turrets: it can't shoot. Decide what comes first |
| **Aegis** | 8 | A huge shield bubble over its whole group. Shots from outside stop at it | Fly into the bubble, use torpedoes, or break it with energy weapons |
| **Monitor** | 7 | Artillery from far away. Circles show where the shells land | Keep moving, and send somebody to its back |

- The Leech was left out before, because it only made sense with two players. With this many small guns it works alone too
- The Tether pair stayed out at first, because the elite The Binary does the same. It came later, for the last third of a run

### Weapons

Before, small weapons couldn't do plasma, none of them went for big enemies, and large ones had nothing against a swarm.

| Weapon | Size | Kind | What it does | Numbers |
|---|---|---|---|---|
| **Main battery** | Large | Kinetic | The classic guns of a battleship: three heavy shells land where the mouse was, two seconds later | 3 × 155, blast, every 7 s, 10 salvos |
| **Storm array** | Large | Energy | Lightning into up to six enemies around the ship | 40 each, every 4 s, 25 power |
| **Drone bay** | Large | – | Own drones that fight for 45 seconds, up to three at once | 3 × 7 per second, 12 drones |
| **Salvo cannon** | Medium | Kinetic | Hold the button to load up to five shells, let go to fire all of them | 40 each, one second to load each |
| **Mine launcher** | Medium | Plasma | Drops mines behind the ship, up to five at once. Enemies fly around them | 100, blast, every 3 s |
| **Harpoon** | Medium | Kinetic | Pulls a small enemy closer, or turns a Bulwark around | 36, every 5 s |
| **Plasma spitter** | Small | Plasma | Slow drops, good against armor and hull, bad against shields | 7 per second, 500 px |
| **Micro missile rack** | Small | Kinetic | One small missile at a time. Goes for the **biggest** enemy, not the smallest | 30 every 4 s, 900 px |
| **Static coil** | Small | Energy | Hits up to three enemies that are very close. The last defense against what clings to the ship | 4.5 per second each, 250 px |
| **Target painter** | Small | – | Marks one enemy. Everybody does 15% more damage to it | 800 px |

### Utility items

Before, there were 13, and none of them worked with the small guns, with smoke or with ammo.

| Item | What it does | Numbers |
|---|---|---|
| **Fire at will** | All small weapons fire twice as fast and reach 30% further | 5 s, every 25 s, 25 power |
| **Anchor** | The ship stops at once and turns three times as fast. For a broadside, or to let something fly past | 2.7 s, every 15 s, 10 power |
| **Smoke screen** | A cloud around the ship. Same rules as in a nebula: enemies only see from close by | 7 s, every 30 s |
| **Sentry turret** | A turret that stays where it is and fights | 20 s, every 35 s, 20 power |
| **Supply drone** | Brings 20% ammo to the teammate closest to the mouse, or to the own ship | Every 45 s |
| **Emergency bulkheads** | Passive. The first time the hull would be gone, the ship survives with 50% hull and can't be hurt for 2.5 seconds. Then it is used up and gone | Once |

### Rules for all of it

- Nothing that pulls everything into one place. The singularity launcher was removed on purpose. The only exception is the pull of the Rift weapons, which is weak and mostly for the feeling
- Nothing that changes who gets how much damage in a collision, because both sides always get the same. The old module "Ramming prow" breaks that rule, so it needs another idea
- No way to bring back a destroyed ship during a fight, as decided before
- A new weapon or item comes with its picture, its sound, its popup and its line in the shops

### Decided

- [x] The other ships are a bit better than the Hauler: more hull, more power, and up to seven small guns. The fast ones still have less hull. A new ship should follow that too
- [x] Everyone starts with the Hauler, for now without a choice. The other ships come up at random in markets

### Tested

With bots, alone and with two and four players: every ship, weapon, item and enemy in a test arena, whole fights with all ships, the boss, all shops, and pictures of the screens.

- [x] Found and fixed: every fight crashed while loading, Strike craft and Breachers rammed the ship, the Target painter threw errors, a blocked or hidden Salvo cannon fired by itself and ignored the ammo rules of the Arsenal and the Reactor, the Juggernaut was offered weapons it couldn't pay for
- [x] Changed on the way: the Salvo cannon's fan is narrower, the Main battery costs 1,000, the Aegis has 240 shield instead of 150, and the Veil circles closer to its friends

## Audio and options

Steps 1 to 3 are built and tested with bots, but nobody has listened to them yet. Music is step 4 of the build order above.

The game is slow paced tactical combat, so sounds are low, heavy and calm. Most of them should tell the player something.

### 1. Sounds of menus and screens

- [x] Audio buses for everything from the start: Master, with UI, Combat and Music under it. Step 3 only needs to add sliders for them
- [x] A new autoload `Sounds` plays a sound by name, with a small random change in pitch and a limit for how many play at once
- [x] It finds every button by itself when one is added, so all screens get hover and click sounds without changing each of them
- [x] One volume slider in the Esc menu, so that nobody has to wait for step 3 to turn it down
- [x] 14 sounds, made with `tools/make_sounds.py`:

| Sound | When |
|---|---|
| Hover, click, back | Every button, also cards and squares |
| Not possible | Gray buttons, for example too few credits |
| Popup opens and closes | The popup about an item |
| Buy, sell, put on the ship | Loadout and market |
| Ready, everyone ready | Lobby, loadout and every stop |
| Travel | The party has voted for a stop on the map |
| Countdown, fight starts | The 3 seconds before a fight |
| Reward | Picking one after a fight |

### 2. Sounds of fights

- [x] Sounds come from where things happen: quieter far away, and from the left or right. The own ship is always easy to hear
- [x] Warnings come first and are never drowned out: shield breaks and comes back, low hull, torpedo or missile close by, the line of a Lancer, enemies about to jump in, weapon too hot, the last 5 seconds of the Convoy raid
- [x] Weapons the player aims: one heavy sound for each, 15 in all. Slow ones also have a short sound when they are ready again
- [x] Small weapons: 6 quiet ones, because they fire all the time
- [x] Beams hum while they fire, and the hum rises with the heat
- [x] Hits sound different on shield, armor and hull
- [x] Explosions in three sizes, the 11 utility items that are used with a key, collisions, and the engine of the own ship
- [x] Enemies share sounds by kind: light gun, cannon, missile, torpedo, beam, mine
- [x] Limits for how many of the same sound play at once. Four players with automatic weapons against 23 enemies would be noise otherwise

Almost everything already happens on every machine (`Gun.SpawnBullet`, `Run.UseUtility`, `Run.ShowWarning`, `ShieldBubble`), so nothing has to be sent for it. The exception is `Run.ShowExplosion`: clients only get its color, so they can't tell an explosion from an enemy that jumps in. So it sends a kind now (`BlastKind`), which makes old and new builds incompatible once more.

### 3. Options

- [x] A page with three tabs: Sound, Screen and Controls. Opens from the title screen and from the Esc menu
- [x] **Sound:** volume of everything, menus, fights and music, each with a sound to try it out, and a switch that mutes the game while its window isn't active
- [x] **Screen:** fullscreen and the size of the fight screen move here from the Esc menu
- [x] **Controls:** every action with its key. Click one and press a new key or mouse button. Esc cancels, and stays the menu key
- [x] A key that is already used by something else is shown in red, and the two can be swapped
- [x] Back to the normal keys, for one action or for all
- [x] Pressing forward or backward twice quickly keeps the ship going that way, and pressing either of them again stops that. "flying ▲" next to the hull shows it, and a switch under Controls turns it off
- [x] Everything is saved in `user://settings.cfg` with the other settings, only for this player
- [x] The texts that name a key follow the chosen ones: the F1 help, the numbers on the weapon bar and the popup about utility items. Now they are fixed texts

Keys are saved by their place on the keyboard, so WASD stays in the same place on every layout. Gamepads are not part of this.

## Engines

Built and tested with bots. The numbers are first guesses.

- [x] Every ship has its own speed, acceleration, reverse, braking, turning and power. They are in `ShipData`
- [x] The engine has its own slot and multiplies them. Every engine fits every ship
- [x] Every ship has a built-in one that changes nothing. It can't be sold or stored
- [x] The loadout always offers one, instead of the second utility item. Half of the markets do too, and rewards, salvage and events can have one
- [x] The cards show what the engine would do to your own ship, such as "Speed 55 → 77"

| Ship | Top speed | Acceleration, forward and backward | Braking | Turning per second | Power per second |
|---|---|---|---|---|---|
| Hauler | 66 | 13.7 | 15 | 30° | 6 |
| Interceptor | 99 | 29.3 | 31.5 | 80° | 7 |

| Engine | Top speed | Acceleration | Reverse | Braking | Turning | Power | Price |
|---|---|---|---|---|---|---|---|
| Standard (built-in) | – | – | – | – | – | – | – |
| Scout (built-in) | – | – | – | – | – | – | – |
| Cruise | ×1.4 | ×0.85 | ×0.7 | ×0.7 | ×0.85 | ×1.1 | 400 |
| Sprint | ×1.55 | ×0.65 | ×0.5 | ×0.5 | ×0.55 | ×0.9 | 500 |
| Tug | ×0.8 | ×2.5 | ×2.75 | ×2 | ×1.25 | ×0.9 | 400 |
| Reflex | ×0.95 | ×1.6 | ×1.8 | ×3 | ×1.2 | ×0.85 | 350 |
| Gyro | ×0.9 | – | ×1.25 | – | ×2.2 | ×1.1 | 300 |
| Feather | ×0.75 | ×1.3 | ×1.5 | – | ×2.7 | ×1.2 | 300 |
| Dynamo | ×0.85 | ×0.85 | – | – | ×0.85 | ×1.8 | 450 |
| Ion | ×1.25 | ×0.8 | ×0.85 | – | ×0.85 | ×1.35 | 350 |
| Titan (from stop 5) | ×1.35 | ×2.2 | ×2 | ×2.5 | ×1.9 | ×0.7 | 900 |
| Comet (from stop 5) | ×1.5 | ×1.7 | ×1.3 | ×1.3 | ×1.3 | ×0.5 | 900 |

## Size of the arena

- [x] The normal arena is 4,300 × 3,100 px, about 20% longer to each side than before. Capital ship grew as much
- [x] Asteroids and other obstacles grew with it, so it isn't emptier
- [x] Hitting the edge of the map does no damage. The red zone of the Minefield captain does, but it starts outside of the whole map now

## Strong, slow weapons

Built and tested with bots. The game is meant to be slow paced tactical combat, so every shot counts.

- [x] Medium and large weapons do about 2 to 3 times as much damage per shot and fire about half as often (the fast ones, such as the laser, even less often). They hold about half as many shots
- [x] Beams overheat after 3 seconds and need 4.5 seconds to cool down, 1.5 times as long. Stopping earlier lets them cool down without being blocked
- [x] Small weapons do about a third less damage
- [x] The cards show the damage of a shot and the time between two. The weapon bar shows the heat, and the time until the next shot of slow weapons

| Weapon | Damage per shot | Time between shots | Uses |
|---|---|---|---|
| Laser (changed later) | 8 to 100 per second | grows for 2.5 s | up to 24 power per second |
| Kinetic | 34 | 0.5 s | 160 shots |
| Plasma caster | 86, blast | 2 s | 40 shots |
| Scatter cannon | 7 × 20 | 1.7 s | 48 shots |
| Gatling gun | 8 | 0.13 s | 560 shots |
| Arc emitter | 56, jumps twice | 1.3 s | 12 power |
| Cryo projector (changed later) | 6 to 70 per second | grows for 2 s | up to 14 power per second |
| Flak gun | 73, blast | 1.4 s | 52 shots |
| Plasma mortar | 80, blast | 3.3 s | 20 shots |
| Rocket launcher | 240, blast | 4 s | 12 shots |
| Swarm launcher | 10 × 14 | 4 s | 14 shots |
| Railgun | 220, pierces | 5 s | 15 shots |
| Beam lance (changed later) | 15 to 240 per second | grows for 3 s | up to 30 power per second |
| Sun cannon | 120 per second nearby | 8 s | 10 shots |
| Torpedo tube | 620, blast | 10 s | 4 shots |

- The same bot took 24 damage in a fight before and 29 after, and fights took 56 and 52 seconds. Without any small weapons it takes about 90 instead of 115.

## Small weapons fire by themselves

Built and tested with bots. The numbers are first guesses.

- [x] Every small weapon aims and fires by itself at what is inside its own range. Q and E only change between medium and large weapons
- [x] Missiles and torpedoes come first, then the smallest enemy
- [x] They need no ammo, turn 3 to 7 times faster than before, and do about 40% of the damage they first did
- [x] The range, the turning speed and the inaccuracy are set by the weapon, in its `WeaponData`:

| Weapon | Fires by itself within | Shots fly | Damage per second | Turns (radians per second) | Inaccuracy to each side |
|---|---|---|---|---|---|
| Point defense turret | 400 px | 450 px | 8 | 10.5 | 5.5° |
| Light flak cannon | 500 px | 560 px | 8, to everything in the blast | 7.5 | 8° |
| Ion blaster | 700 px | 896 px | 5.8 | 6 | 4° |
| Pulse blaster | 750 px | 1,050 px | 7 | 6 | 3° |
| Needle gun | 900 px | 1,170 px | 8.8 | 4.5 | 2.5° |
| Shield charger | – | – | none: the own shield and the closest teammate within 700 px charge ×1.2 | 6 | – |

- [x] The flamethrower is gone, because there is no fire in space. The Light flak cannon takes its place: its shells burst where it aims, so they don't have to hit exactly
- [x] The Shield charger took the place of the Repair beam. Several of them add up (two are ×1.4), and what they add costs no power. A faint blue line that waves like a hair shows who is helped
- [x] They are a bit inaccurate. Up close nearly every shot hits a drone, at the end of the range about 60 to 80%. Light flak nearly always hits, because of its blast
- [x] They aim exactly where the target will be when the shot gets there. Without that almost nothing hits a circling drone
- [x] They don't fire at enemies with a gold ring, or when a rock is in the way, or gas for energy weapons
- [x] They hold their fire while the ship is in a nebula, because every shot shows enemies where the ship is
- [x] Small energy weapons need no power any more, like all other small weapons. Only the Target painter does, and it stops below 30% power
- [x] On a ship with only small weapons the mouse fires them at the cursor
- [x] The cards show the automatic range, and the weapon bar shows "auto"

## What the shops sell when

Built and tested with bots.

- [x] Weapons come in steps. Markets and rewards only have those that the party has reached:

| From | Small | Medium | Large |
|---|---|---|---|
| Start | Pulse blaster, Ion blaster, Point defense turret, Light flak cannon, Plasma spitter, Static coil, Shield charger | Laser, Scatter cannon, Plasma caster | Railgun, Beam lance, Main battery (with a large mount) |
| Stop 3 | Needle gun, Micro missile rack | Kinetic, Gatling gun, Cryo projector, Arc emitter, Salvo cannon, Mine launcher | |
| Stop 5 | | Flak gun, Plasma mortar, Rocket launcher, Swarm launcher, Harpoon | Storm array, Drone bay |
| Stop 7 | | | Sun cannon, Torpedo tube |

- [x] The loadout always has one small weapon and two bigger ones of different types. A ship with a large mount always gets a large one, and nothing costs more than the starting credits
- [x] The loadout and the markets show what comes later as gray squares
- [x] Four stops after a small or medium weapon first appears, markets sell it already upgraded to +1, for 25% more
- [x] Elites can give a weapon two stops early
- [x] Players who are alone aren't offered items that only help teammates

## Rarity

Built, but **not tested yet**.

- [x] Every item is common, uncommon or rare. In markets, rewards, salvage, events and the loadout, one uncommon item comes up half as often as a common one, and a rare one a quarter as often
- [x] This is inside of one kind of item: markets still always have a small weapon and a shield
- [x] The best items are about 10% better than before and the weakest about 10% weaker, on purpose. Those in the middle, the Basic shield and the built-in engines stayed the same
- [x] Names and frames show it: white is common, green uncommon, blue rare. The popup says it as a word
- [x] The Sensor pulse is gone. In the Ion storm event a Teleporter does what it did

| | Rare | Uncommon | Common |
|---|---|---|---|
| Large | Beam lance, Main battery | Sun cannon, Torpedo tube, Railgun | Drone bay, Storm array |
| Medium | Kinetic, Flak gun, Scatter cannon, Rocket launcher | Arc emitter, Gatling gun, Plasma caster, Laser, Swarm launcher | Salvo cannon, Plasma mortar, Cryo projector, Mine launcher, Harpoon |
| Small | Light flak cannon, Needle gun, Shield charger | Point defense turret, Plasma spitter, Micro missile rack | Pulse blaster, Ion blaster, Static coil |
| Shield | Fortress | Heavy, Efficient | Deflector, Light |
| Utility | Power wave, Armor plating, Emergency bulkheads, Repair kit | Decoy, Shield wave, Sentry turret, EMP pulse, Directed shield, Fire at will, Slow field, Supply drone | Smoke screen, Teleporter, Overcharge, Afterburner, Reserve battery, Anchor, Shield link |
| Engine | Titan, Ion, Dynamo | Comet, Tug, Cruise, Reflex | Gyro, Feather, Sprint |

## Gameplay after the first playtest

Built and tested with bots, not yet played by real people. The numbers are still first guesses. "Now" below means before these changes.

What was wrong: too many fights with the same small enemies from the same direction, ships starting too close together, shields that look too small and are only drawn, and a freighter fight that is too easy.

### 1. Start of a fight

- [x] The game is paused for 3 seconds in every fight, counted from when everyone has loaded
- [x] A panel shows every kind of enemy in the fight: picture, name, number and a short tip, such as "Shield tender ×2: destroy first"
- [x] Arrows show where the first group comes from
- [x] Ships start about 700 px apart (now 250, which leaves about 100 px between them), in a formation and place that changes

The host has to plan the fight before the pause and send the list, because only the host knows which enemies come.

### 2. Less boring fights

- [x] Squads with a job instead of loose drones. A fight is built from two or three of them:
  - *Wall:* Bulwark in front, Lancers behind it
  - *Missile nest:* missile frigates and a Shield tender
  - *Hunters:* Phantoms with a Jammer
  - *Raiders:* Splitter with a few drones
- [x] Drones are at most a third of the threat in a fight. Only Drone swarm is mostly drones
- [x] New ways to arrive: from two sides, all around, jumping in close by after a warning flash, or hiding behind rocks. Never the same way twice in a row
- [x] Lancers and Splitters from the second stop, Bulwarks and Welders from the third (now all from the fourth)
- [x] Fewer but stronger groups, and the last few small enemies flee, so nobody has to chase them

### 3. Shields with their own hitbox

- [x] The bubble is about 25% bigger. Now the corners of the Hauler stick out of it
- [x] The bubble has its own hitbox, for players and enemies. Shots, beams and missiles stop at its edge. Without any shield left they hit the ship itself
- [x] Your own shots and those of teammates pass through your bubble, and ships don't bump into bubbles
- [x] New enemy, the Torpedo bomber: slow, bright torpedoes that ignore shields. They can be dodged or shot down
- [x] The torpedo tube also goes through enemy shields

How much a shield stops stays the same: a player's shield stops a part of every hit and the rest goes on to the armor and hull, an enemy's stops everything.

### 4. Shield charging and power

The shield is its own resource that slowly charges from power all the time, and the player decides when. Now it only recharges after about 5 seconds without a hit, and then takes most of the power the ship makes: the basic shield uses 4 of the 6 power per second.

- [x] No waiting after a hit: the shield charges slowly all the time, also while the ship is being hit
- [x] **C** turns charging on and off. Off means that all power goes to weapons and utility items. The shield keeps the charge it has and still protects
- [x] Charging is on at the start of every fight
- [x] Without power the shield doesn't charge, but it never loses charge because of that
- [x] A shield that breaks comes back when it has charged to 25%. Otherwise the bubble would flicker on and off with every hit
- [x] The shield bar shows if charging is on, off or waiting for power, and the F1 help shows the button
- [x] Every shield gets new numbers, because waiting after a hit is no longer a difference between them:

| Shield | Size | Charges per second | Power per second | Empty to full |
|---|---|---|---|---|
| Basic | 40 | 2 | 1.6 | 20 s |
| Light | 40 | 3.6 | 2.2 | 11 s |
| Heavy | 90 | 2 | 1.6 | 45 s |
| Efficient | 55 | 2.5 | 0.75 | 22 s |
| Deflector | 54 | 2.5 | 1 | 22 s |
| Fortress | 130 | 3.3 | 1.16 | 39 s |

When to turn it off: to keep firing energy weapons, or to save up power for a Power wave or a utility item. When to leave it on: with ammo weapons, or while flying away.

What stays the same: how much of a hit a shield stops, full shields at the start of a fight, and that Jammers stop charging and clouds slow it down. Enemy shields also stay as they are: they wait 6 seconds without a hit, so that it pays to keep shooting at them.

The host needs to know if charging is on, so it goes into `ShipInput` as on or off, not as a key press that could get lost.

### 5. Convoy raid

- [x] One countdown of 30 seconds for the whole fight, big at the top of the screen. At zero all freighters that are left escape via hyperspace, and the fight is over
- [x] The freighters are there from the start and close enough to reach. Now they need about 80 seconds to cross the arena
- [x] New escorts about every 8 seconds (now the second group comes after 35), so the party has to destroy as many freighters as it can while fighting
- [x] In the last 5 seconds the freighters glow brighter and brighter, then vanish in a flash
- The reward still depends on how many were destroyed

The fight must end at zero even if not all escorts have come yet. Now it waits for the last group.

### 6. Power wave instead of the burst shield

- [x] The burst shield (103) is removed, so six shields are left
- [x] New utility item, the Power wave: uses all of your power and fires a strong wave toward the cursor. It gets wider and loses damage as it flies
- [x] More power makes it stronger. Now 1.65 damage for each point of power, down to 40% of that at the end of its range of 1,100 px, at least 30 power to fire, every 15 seconds
- [x] Its own picture and color, so that it can't be mixed up with the Shield wave

The price is that energy weapons and the shield have no power right after it. Turning off shield charging (C) fills the power up faster for the next one. The Shield wave (206) stays: it uses up the shield instead, has a shorter range and doesn't lose damage.

Saves can still contain the burst shield, so raise `SavedRun.Format`.

## Enemies, encounters and scaling

Built and tested with bots. How everything behaves is described in [ENEMIES.md](../ENEMIES.md).

- [x] Director: shares targets between players, limits how many enemies attack at once, leaves breathers between waves
- [x] Threat budget that grows with the party, the map row and the difficulty
- [x] New enemies: Bulwark, Lancer, Welder, Jammer, Splitter, Carrier, Phantom, and the variants Plated, Charged and Volatile
- [x] New fights: Shield wall, Carrier hunt, Escort, Blockade run, Dead zone, Salvage race
- [x] New elites: The Aces and The Foundry. Second boss: The Hive
- [x] What changes in the old fights for two, three and four players
- [x] Difficulty that the host sets in the lobby

- [x] The budget grows with every stop until the sixth. After that it stays the same, but harder fights appear: Hunter pack, Heavy column, Brood, Blackout, and the elite The Twin Wardens

### Balance

- The same bot flies all ships, so the numbers are only good for comparing.
- Four players used to win almost without losing hull. Now every extra player brings 85% more threat (it was 60%), leaders get 60% more hull (it was 25%), and more enemies attack at the same time.

### Left out for now

- **Tether pair** (two ships with a damaging beam between them). The elite The Binary is a bigger version of it. Now planned as a normal enemy for late in a run.

### Decided

- A lost Escort doesn't end the run. It only gives a small reward.
- No flanking damage for now.
- The difficulty only changes the threat budget: how many enemies come and which ones. Fixed parts of a fight, such as leaders, stay the same.

## Ammo, power, shields and weapons

Built and tested with bots.

- [x] Kinetic and plasma weapons have ammo, which stays with the weapon between fights. 25% comes back after each fight, and the Resupply reward brings 50% more together with repairs
- [x] Energy weapons, the shield and most utility items share one power reserve
- [x] Utility items: shield link, slow field, overcharge, reserve battery
- [x] Shields stop only a part of every hit: first a fixed amount, then a percentage of the rest. Six shields, and a shield slot in the loadout
- [x] Shocked: lightning, ion shots and EMP stop enemy shields from recharging
- [x] New weapons: swarm launcher, needle gun, ion blaster, plasma mortar, sun cannon

## Losing a ship

Built and tested with bots.

- [x] A destroyed ship doesn't come back after the fight, and there is no rescue during one
- [x] After every fight and in a market its owner can buy a new one for 400 credits. Equipment, upgrades and bonus hull move to the new ship, armor doesn't
- [x] After fights and in a market everyone can send credits to the others, 100 at a time
- [x] Every route has a market by the sixth stop
- Destroyed players still get the credits of a fight, but nothing to pick

## User interface

Built, and checked with pictures of every screen in normal, 4:3 and very wide windows. Not yet used by real players. The style is dark panels with thin glowing edges, to match the pixel art.

1. **Fix what is broken**
   - [x] Loadout: nothing overlaps (Ready switch, shield slot, ship)
   - [x] Map: the stops you can go to stand out, and the party list fits on the screen
   - [x] Fight: arrows don't cover the weapon bar or the party list, and the power bar is gone without a ship
   - [x] Leaving the game asks first
   - [x] Descriptions for the laser and the kinetic gun
2. **One look for everything**
   - [x] Dark background with stars
   - [x] Colors with a fixed meaning: shield blue, armor yellow, hull red, power light blue, credits gold, and one for each damage type
   - [x] Shield bubbles that don't hide the ships
   - [x] One style for panels, buttons and text
3. **Fight screen**
   - [x] Your own bars in the middle, above the weapons
   - [x] A health bar for leaders and bosses
   - [x] Red edges when you are hit or low on hull
   - [x] A color for each player: name, ship outline, arrow
   - [x] The controls help goes away after the first fight, F1 shows it again
4. **Item cards** in the loadout, the market and the rewards
   - [x] Picture, name, price, damage type and damage per second
   - [x] Compared with what you have
   - [x] Loadout and market: a click on any item opens a popup with a big picture, every number and what it means. Buying, selling and moving is in there too
   - [x] Market: repairs, armor and sending credits can always be seen
   - [x] Market: pictures are in the middle of their slots, and nothing needs scrolling
5. **Map, lobby and menus**
   - [x] Map: icons, and an explanation of every kind of stop
   - [x] Lobby: everyone's ship, and a button that copies the address
   - [x] Esc menu: fullscreen, size of the fight screen, leaving
   - [x] End of a run: damage, destroyed enemies and stops

## Decided along the way

Suggestions from the old plan that were built without a separate answer, so they can still change:

- The normal ship has six small mounts from the start, and its large mount is an elite reward.
- The shield is one bubble around the whole ship.
- Utility items are on 1 to 4, and Space also uses the first one.
