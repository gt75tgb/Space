# Invasion: other players fly the enemies

**Built on 30 December 2026.** What is missing is a playtest with real people, see [PLAN.md](../../PLAN.md). Where the parts are is in [CLAUDE.md](../../CLAUDE.md). This file says why it is like this.

What the user decided:

1. Invaders **spend a part of the threat** of a fight, and only enemies that fit are offered.
2. After a loss they can take over **any** enemy that no other invader flies, also elites and turrets.
3. They fly with the same limits as the enemies do when the game flies them.
4. The party sees the same list before the fight, with names: "Gunship (Bob)".
5. They are called invaders, and it is **a kind of multiplayer of its own** (`RunMode.Invasion`), not a side in a normal run.

One or more players do a normal run: the party. The others are **invaders**. When a fight begins, the invaders spend a part of its threat on enemies and each of them flies one. Then the fight starts.

## In short

- **The party plays exactly as today:** loadout, map, markets, rewards, augments. Nothing in the run changes for them, only who sits in some of the enemies.
- **The threat of a fight stays the same.** The invaders get 40% of it to spend, the game spends the rest as always.
- **Whoever is destroyed takes over another enemy** of the same fight a few seconds later. So all enemies together are the lives of the invaders, and nobody watches for long.
- **It is a mode of its own in the lobby,** where everybody picks a side. It has its own save. NG+ and the difficulty are the same as in a normal run.

## What the logs say

From the 21 runs in `user://runs` with at least three fights that weren't continued:

| | One in the party | Two or three in the party |
|---|---|---|
| Runs | 19 | 2, so only a hint |
| Length of a fight, from `read_runs.py` | 48 s | 58 to 59 s |
| Time between two fights | about 45 s | 2.5 and 4 min |
| Part of the run that is a fight | about 55% | 20 to 30% |

This decides three things:

1. **One against up to three is the best form.** With two or more in the party, the invaders would wait for most of the evening. It stays possible, but the lobby says so.
2. **A fight is short.** A Gunship has 60 hull and is gone in seconds, so one enemy for each invader is not enough. That is why they take over others.
3. **The party already loses most runs** (22 of 33 on all difficulties). The invaders must not make a fight stronger on top of what it is.

## How a fight goes

| | What happens | How long |
|---|---|---|
| 1 | The party travels to a fight. The arena opens and is paused, as today | – |
| 2 | **The invaders choose.** The party sees "The invaders are choosing" and can look at the arena | Until all are done, 25 s at the most |
| 3 | The game adds its own enemies with the rest of the threat | At once |
| 4 | Everybody sees the list of enemies, as today. Those that are flown have the name of their invader | 3 s |
| 5 | The fight | About a minute |

Whoever doesn't choose in time gets a Gunship, or what is the closest to it in that sector.

### What they can spend

The threat of real fights on Normal, for one in the party, worked out with the formula of the `FightPlanner`:

| Fight | Whole threat | For the invaders | One invader | Each of three |
|---|---|---|---|---|
| First stop, Patrol | 16 | 6, or 9 for three | 6 | 3 |
| Sector 1, Shield wall | 35 | 14 | 14 | 4 to 5 |
| Sector 2, Hunter pack | 45 | 18 | 18 | 6 |

- Everybody gets the same part, and **never less than 3,** which is a Gunship. Together never more than 60%.
- The first card is what you fly. What is left buys more of the same page: helpers that the game flies.
- What nobody spends goes back to the game, so saving it brings nothing.
- A kind costs what it costs today (`Enemy.Cost`), also when somebody flies it. The run log will show if that is right.

### The page

Cards with picture, name, cost, hull, speed and one line on how it is flown. Those that are too expensive are gray. At the top is what the ships of the party carry and which damage they do, because "what is good against a Laser?" is the interesting question here.

## Flying an enemy

Enemies don't fly like the ships of the party: they can move in every direction and turn separately. So the controls are different, and that also makes it feel like another side.

| | Keys | Controller | Phone |
|---|---|---|---|
| Move, in the direction on the screen | W A S D | Left stick | Left stick |
| The ship turns to the aim by itself, as fast as it can | Mouse | Right stick | Finger on the arena |
| Main weapon | Left button | As today | FIRE |
| Second one: launch, or an order for its wing | Right button | As today | WINGS |
| Leave this ship to the game and take another | Hold the special key | Hold | Hold |

**What keeps it fair for the party:**

| Rule | Why |
|---|---|
| Same hull, speed and damage as when the game flies it | The threat has to stay true |
| **The trigger has a store.** A Gunship fires 1.3 of every 3.2 seconds today. Its invader gets the same 1.3 seconds, but decides when to use them | Holding the button would be about 2.5 times the damage |
| Warnings stay: the line of a Lancer and the thin line of a laser are always shown before the shot | They are how the party can dodge |
| It counts as one of those that attack (`EncounterDirector`), so the others wait more | Or the pressure would be higher than planned |
| Other ships still push it away | A ram goes right to the hull. For an invader it would be free, because they get a new ship |
| An invader doesn't see a cloaked Wraith | They see what an enemy sees |
| 15 seconds without moving, aiming or firing, and the game flies it on | Nobody can hide until the others are bored |

### When it is destroyed

The camera stays there for a moment. Then the next and previous weapon keys go through the enemies that are left, and fire takes one. That is possible 5 seconds after the loss, and what it takes over keeps its damage. When nothing is left that can be flown, the fight is nearly over anyway.

The same rule solves other things without extra work:

- **A lost connection:** the game flies the ship on.
- **Fights with many small waves:** the invaders move into those that come later.
- **Bosses:** the invaders fly the helpers.

### Which ones can be flown

| | Who |
|---|---|
| **Can be bought** | The 27 kinds in `InvasionOffer.Texts`, at most 8 on the page: those of this fight first, then the newest. In a built arena only its own kinds. The Gunship is always there |
| **Can be taken over** | Everything that counts and can fly or fire (`Enemy.CanBeFlown`): also Drones, Darts, elites and turrets, because the user wants any enemy |
| **Never** | Freighters, thieves, siege platforms, missiles, mines, craft, and leaders that can't move, such as the core of a boss |

All of them were flown once by a test. Each kind keeps its own attack, and `Enemy.MayStrike` only says when. The Phantom jumps to where its invader aims, or behind the ship that they aim at.

## Which fights

| Fight | How |
|---|---|
| Normal ones, and Danger stops | All of it |
| Escort, Rescue, Hold the beacon and others with a goal | All of it. The invaders see the goal, because stopping it is theirs |
| The Hulk, the Wreck field | They start in one of the rooms, and are awake |
| Elites | They buy helpers, and can take over the leader after a loss |
| Bosses | They buy helpers, and can take over turrets that have a gun |
| A duel | They watch. One of them as the opponent would be a good later step |
| The very first fight of somebody new | No invaders, as it has nothing special today either |

## Between the fights

The party needs about 45 seconds. In that time the invaders see the map and the ships of the party with all weapons and augments, and can't change anything. That is what they plan with. On that page is also who has done how much.

With two or more in the party, a page of a stop could end after 90 seconds. I would only build that when somebody misses it.

## Who wins

- **The party** wins when it finishes the run. **The invaders** win when it is destroyed.
- The last screen has a list for the invaders: damage to the party, ships destroyed, and the best single ship.
- **Change sides:** after a run the lobby stays open and has one button for "Next one flies". Whoever got furthest wins the evening. This is the easiest way to be fair, because everybody plays both sides.
- XP: 10 for each stop, as for the party. The logbook and the clues are only for the party.
- Difficulty is chosen by the host as today. On Easy there is 30% less threat, which is the way out when the invaders are too good.

## How to build it

### The most important decision

**Invaders are not in `RunState.Players`.** They get a list of their own, `RunState.Invaders`.

Votes, rewards, markets, credits, "is the whole party destroyed", the number of players in a fight and the colors all go through `Players`. If invaders were in there without a ship, they would be offered new ships and could vote on the map. And `Run.PlayerCount` has to stay the party alone, or three invaders would give every enemy 75% more hull.

The price: every place that looks up "me" in `Players` fails for an invader. In `FightView` those are only two, and the pages of the stops are never opened for them.

### New

| Part | What it does |
|---|---|
| `RunState.Invaders` | ID, name, and what they have done. Sent and saved |
| `EnemyPilot` | Host, one for each flown enemy: the input, moving, aiming, the store of the trigger, and the 15 seconds |
| `InvasionOffer` | Plain class that only answers: who can be flown here, what it costs, and how much everybody has |
| `InvasionScreen` | The page with the cards |
| `InvaderPage` | What they see between the fights |
| `InvaderBar` | Hull, the store and the next launch, in the place of the `ItemBar` |

### What changes

| Part | Today | Then |
|---|---|---|
| `Enemy._PhysicsProcess` | `FindTarget`, `Move`, lasers, `FireGuns`, `LaunchMore` | With a pilot, `EnemyPilot.Tick` instead of all of those. What comes before it stays: stunned, pulled, slowed and shocked also count for an invader |
| `Enemy` | – | `virtual void Attack()` for groups B, C and D: what the button does |
| `Enemy.Fly` | Flies around rocks by itself | Not with a pilot. The push away from ships stays |
| `CombatEncounter.Prepare` | Plans everything | Waits for the choice. What was bought is a `PlannedWave` that is there from the start, and `FightPlanner.Plan` gets a smaller `part` |
| `Run.SetShipInput` | Finds the ship of whoever has sent it | When that is an invader, their `EnemyPilot`. **The message stays the same:** `Thrust` and `Turn` are the two directions of the stick |
| `FightView` | `OwnShip`, or it watches somebody | Also `OwnEnemy`: camera, aim, pointer and bar. Watching without a ship already works and is a good start |
| `EnemyArrows` | Shows enemies that were found | For an invader: the party, always |
| `RunManager` | Ready marks count everybody in the lobby (`AreAllPlayersReady`), the start of a fight everybody in `Players` | Stops only wait for the party, the start of a fight for both |
| `RunManager.RemovePlayer` | Puts the ship of somebody away | For an invader, only lets go of the enemy |
| `CombatEncounter.LetStragglersFlee` | The last small ones flee | Not those with a pilot |
| Pings | Go to everybody | Only to the own side |
| `RunLog` | – | Which kinds were flown, for how long, and their damage. `read_runs.py` compares it with the same kind flown by the game |

### Traps

- **Being late.** Whoever isn't the host sees everything 0.1 s late plus the connection. Ships of the party already have that today, so it is known to work, but an enemy that turns faster feels it more. The one in the party should be the host, because they are the one who can lose something.
- **`Target` has to stay set** while somebody flies. Missiles, warnings and `CanSee` use it. It is the ship that is closest to the aim.
- **`Boldness` and `PauseFactor`** make enemies faster later in a run. The store of the trigger has to use them too, or flown ones fall behind.
- **Tricks of prime enemies** go on by themselves. Nobody can buy a prime one at first, because it costs twice as much and does things that its invader hasn't asked for.

### Old versions

Old and new builds can't play together, because of the new messages and the new list. So **`config/version` has to be raised from step 2 on, and only the user decides that.** Saves from before it can still be read.

## Checked

- Two and three copies on one PC, as the host on both sides: from the lobby to the last screen, won and lost, with a lost connection and coming back, a party that leaves, and a saved run.
- **The threat of a fight is the same** with 0 to 3 invaders: 0% more in the first half of sector 1, and up to 8% more late in a run, because a bought ship is never as small as what is left over.
- Alone, a normal party, the arena, the daily run and split screen are as before.
- **Not yet:** how it feels, two real PCs, a real controller, a real phone.

## Later, only if wanted

- Being the opponent in a duel, and threat that can be saved for a boss.
- **Invaders in an arena.** It has no map and no markets, so there is hardly any waiting. It could turn out to be the better home for this with two or more in the party.
- Split screen. It isn't offered there now, because both sides would see the screen of the other.
- When `read_runs.py --mode invasion` says that a flown kind does far more or less than the same one flown by the game, change its price and not its numbers, so that normal runs stay as they are.

## How to test

- Always once more without invaders: a run has to be exactly as before.
- Two copies on one PC with 100 ms added to the connection, before anybody says how it feels.
- How it feels needs two people. Nothing made-up can answer that.
