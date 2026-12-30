# Several players on one ship

**Only a plan from 30 December 2026. Nothing of it is built or approved.** Numbers are first guesses. It replaces the first design from before split screen, which made much of it easier.

One player flies and uses the utility items. The others sit at the guns. A party of four can be one ship with four people, two ships with two each, or any other mix, and somebody can still have a ship alone.

## In short

- The **pilot** flies, uses utility items, the shield switch, the focus key and what is special about the ship.
- A **gunner** has some of the guns, aims them alone and fires alone. So one ship can shoot at several targets at once.
- Power, ammo, shield, armor and hull belong to the ship, so the crew has to talk about them. That is the fun of it.
- **It can be tried on one PC,** with two controllers in split screen, before anything is sent over the internet. That is step 1.

**Why it could be worth it:** in your logs there are 33 fights with two or more different big guns on the ship, and 70% of what those did came from only one of them. A second person would use the rest.

## Who does what

| | Pilot | Gunner |
|---|---|---|
| Thrust and turning | yes | – |
| Utility items, special, shield on and off | yes | – |
| Focus key for the small guns | yes | – |
| Medium and large guns | those that nobody has | their own ones, linked or one by one |
| Small guns | fire alone, or one battery by hand | a battery by hand |
| Hangars | those that nobody has | their own wings and their orders |
| Marks (ping) | yes | yes |

### Batteries

A battery is three to five small guns that one person aims together. In a hand they all fire at the aim, 25% further than by themselves. Two seconds after the button is let go, they defend the ship by themselves again.

**They have to come early.** Everybody starts with the Interceptor, which has one medium gun. Without batteries one of two people has nothing to shoot with for most of the first sector, and that is the first thing anybody would see of this mode.

Point defense turrets never go into a battery. They are there for missiles, and nobody should have to remember that.

### Which ships fit

| Ship | Large | Medium | Hangars | Small | Good for |
|---|---|---|---|---|---|
| Interceptor | – | 1 | – | 7 | 2 |
| Wraith | – | 1 | – | 5 | 2 |
| Engineer, Nest, Guardian | – | 1 | 1 | 5 to 6 | 2 to 3 |
| Relic | 1 | 2 | – | 4 | 3 |
| Juggernaut | 1 | 1 | 1 | 6 | 3 |
| Hauler, Arsenal, Reactor | 1 shut | 2 | 1 | 6 | 3, or 4 with the large mount open |
| Broadside | – | 4 | 1 | 4 | 4 |
| Dreadnought | 4 | – | – | 4 | 4 |
| Mothership | – | 1 | 4 (two out) | 10 | 4 |

With three or four on an Interceptor the lobby says: "Few guns for so many. Two ships are more fun." It doesn't forbid it.

**Broadside and Dreadnought** fire everything that can point at the aim (`FiresTogether`). With a crew that counts for the guns of each person. Because their mounts only reach one side, guns are given by side: one gunner has the left and one the right.

## Who gets which gun

**By itself,** so that nobody has to do anything: the biggest guns go around the gunners, then hangars, then batteries. The pilot gets one battery when there are enough. A new weapon goes to whoever has the fewest guns.

**By hand,** between fights, on the page "Your ship": every slot has a ring in the color of its gunner. The pilot chooses a slot and then a person. A gunner who chooses a free slot takes it, and one who chooses a taken slot asks for it. Everything works with two presses and without dragging, as split screen needs it.

**In a fight** nobody can change anything, except give a gun to the pilot: hold it for 1.5 seconds. That is for somebody who has to put the controller down.

## Controls

| | Keys | Controller | Phone |
|---|---|---|---|
| Pilot | As today | As today | As today |
| Gunner aims | Mouse | Right stick | Finger on the arena |
| Gunner fires | Left button | As today | FIRE |
| Next gun | Q and E, also W and S | RB, also left stick up and down | Tap on it |
| Link own guns | As today | Hold RB | Hold a finger on it |
| Orders for own wings | Right button | As today | Drag |
| Look around | Ctrl | LB, or the left stick to the sides | – |

A gunner on a phone has no stick for flying. That is the easiest way to play on a phone.

## What a gunner sees

- The same ship in the middle. The camera moves up to a third of the screen toward the own aim, because a gunner doesn't have to see where the ship flies.
- The own guns are big at the bottom. The others are small, with a line in the color of who has them.
- Every gun has its aim line in the color of its gunner.
- The power bar shows with small colored parts who takes how much right now.
- A small arrow at the ship shows where the pilot is steering. Ships turn slowly, and a gunner has to know which side comes next.

**In split screen** each of them has a part of the screen, as with two ships. One big picture for both would look better on a sofa, but it needs two aims and two bars in one `FightView`, so it comes last and only if somebody misses it.

## Sharing the power

First come, first served, with one limit: the guns of gunners stop at 20% of the power. The rest is for the shield and the utility items of the pilot. Then the gunner sees "The pilot needs the rest". A pilot who fires guns has no limit.

What costs power together is the main thing to talk about, so nothing else about it should be automatic.

## How hard it is

| | Counts as |
|---|---|
| A ship with one player | 1 player |
| Every further player on it | 0.4 players |

Two on one ship are 1.4, four on one ship 2.2, two ships with two each 2.8. The game asks for the number of players in about 40 places, and most of them count things: circles, claws, squads. Nobody can place 0.4 claws, so there are two numbers:

| Number | What it is | Used for |
|---|---|---|
| `Run.PartyWeight` | 1.4 | The threat budget, and the hull, armor and shield of enemies |
| `Run.PlayerCount` | The weight rounded, never fewer than the ships: 1 for two on one ship, 2 for four | Everything that is counted, and the size of arenas |

The 0.4 is a guess. The run log has to say who was on which ship, and then it can be measured: when two on one ship lose as much hull as one alone, it is right.

## Money and rewards

- **One purse for each ship,** the one of the pilot. Every fight pays a ship 1 share, and 0.4 more for each further person.
- **Everybody can buy,** but gunners only for their own slots. Ships, engines, shields, reactors, repairs and selling are for the pilot. When two buy at the same moment, the second one hears that there isn't enough money, as today.
- **Everybody picks a reward of their own:** gunners get offers that fit their slots, the pilot gets the rest of the ship. All of it goes on the same ship.
- **Augments** are placed by whoever has that weapon.
- **Votes on the map** are one for each person, not for each ship.
- **In an arena** the ship gets one package, and the crew votes.

A crew of four gets four rewards for one ship. That is much for one ship, but it has only 2.2 shares of money. If a crew gets too strong, gunners pick a reward only after every second fight.

## When something goes wrong

| What | Then |
|---|---|
| The ship is destroyed | All of the crew watch. The pilot buys the new ship, from one purse with one gift of 1,000 credits |
| A gunner loses the connection | Their guns go to the pilot at once, and come back with them |
| The pilot loses the connection in a fight | The next one in the list flies, at once. Until the end of the fight the ship keeps its ID |
| The pilot is still gone after the fight | The ship and everything on it is handed over to the next one (`HandOver`). When the old pilot comes back, they are a gunner |
| The last one of the crew leaves | As today: the ship waits for whoever comes back (`SetAway`) |
| Somebody wants a ship of their own later | In a market. They leave the crew and buy a starting ship from their part of the purse |
| A duel | The ship of the picked player fights with all of its crew |

## How to build it

A ship belongs to one player everywhere in the code and has the same ID. The plan keeps that: **the ID of a ship is the ID of its pilot,** and there is only one new question, whose ship somebody is on.

### New

| Part | What it does |
|---|---|
| `PlayerState.CrewOf` | The ID of the pilot, 0 for somebody with a ship of their own. Saved |
| `PlayerState.Gunners` | On the pilot: mount → person. Mounts that aren't in it belong to the pilot. Saved |
| `Crews` | Plain class that only answers: `GetPilot(id)`, `GetCrew(pilot)`, `GetGunner(pilot, mount)`, `CanTouch(id, mount)`, `Share()`, `HandOver()` |

### What changes

| Part | Today | Then |
|---|---|---|
| `FightView.OwnShip` | `Run.FindShip(PlayerId)` | The ship of the pilot. Nearly everything on the fight screen asks this one property, so most of it follows by itself |
| `Run.SetShipInput` | One input for each ship | `Ship.SetInput(person, input)`. The message stays the same, because the host knows who sent it |
| `Ship` | `_input` for everything | Thrust, turning, utility items, shield, special and focus from the pilot. Aim, fire, weapon and links from `GetInput(mount)`. About 20 places, all in `Ship.cs` |
| `Ship.Power` | `HasPowerToSpare` for small guns | The same kind of limit for guns of gunners, at 20% |
| `HasShip` | "Has some hull", asked in about 55 places, 32 of them in `RunState` | A gunner has no hull of their own and must not count as somebody who has lost their ship. Every place needs a decision: "is there a ship" or "can this person play" |
| `RunManager.RemovePlayer` | Removes the ship at once | Only when nobody else is on it |
| `RunLog` | A line for each player | The ship once, and who did which damage |

### The trap: whose shot is it

`OwnerId` of a gun and a shot means two things today: **which ship** it came from, and **who** gets the credit. For a crew those are different.

- Augments are found by it (`Run.FindAugments`). With the ID of the gunner there, **no augment on a ship with a crew would do anything.**
- So `OwnerId` stays the ship. The credit is worked out where it is counted (`CreditDamage`, `CreditKill`): the item ID of a shot already carries its mount (`Attacker.WithMount`), and the mount says who the gunner is.
- Sounds and the kick of the camera ask `Seats.Find(OwnerId)`. They have to ask for the gunner of the mount instead, or the pilot feels every shot and the gunner none.

### Old versions

Old and new builds can't play together, because old ones would show a gunner as somebody without a ship. So **`config/version` has to be raised, and only the user decides that.** `SavedRun.Format` goes up too, but saves from before can still be read: without `CrewOf` everybody has their own ship.

## Steps

Each one can be played by itself.

### 1. Two on one ship, on one PC

- Split screen with two controllers, started with `-- --crew` and a ready loadout. Fixed split: the pilot flies, the gunner has the medium gun. No menus, no saving, difficulty as for one player.
- `Crews`, `Ship.GetInput(mount)`, `OwnShip`, and the credit of shots.

**Done when** two people can win a fight, augments work, the damage of the gunner is counted for the gunner, and you say that it is fun. **If it isn't, stop here.** Not much is lost then.

### 2. Batteries, and what a gunner sees

- Batteries for both, the camera of the gunner, colors on guns and aim lines, the power limit and the arrow for steering.

**Done when** both have something to do in the whole first sector with an Interceptor.

### 3. A whole run

- Purse, buying, rewards, augments and the slots on "Your ship". `HasShip` in all places. Saving. `PartyWeight`.

**Done when** two people in split screen can play a run up to the first boss, save it, and continue it.

### 4. Choosing a crew

- In the menu of split screen and in the lobby: "Join their crew" on the line of somebody else, and who is the pilot. Also a mix of ships.

**Done when** 1 + 2, 2 + 2 and 4 on one ship can all start.

### 5. Over IP, and leaving

- Guns go to the pilot, the next one flies, `HandOver`, coming back.

**Done when** the pilot can pull the plug in the middle of a fight, the fight goes on, and nothing on the ship is lost. Tested with two real PCs.

### 6. Phones

- The screen of a gunner without the stick.

### 7. Only if wanted

- The arena with a crew, and one big picture for a crew in split screen.

## How to test

- With `-- --pad-check` made-up controllers can play both people, so steps 1 to 4 can be checked without real ones.
- Always once more alone, in normal split screen and with `--touch`: a ship without a crew must be exactly as before.
- The run log of ships with one and with two people says if 0.4 is right.
- How it feels needs two people and two controllers.

## What only you can decide

1. **Can the pilot keep a gun?** I would say yes, one battery. Ships are slow, and flying alone leaves much time to do nothing.
2. **One purse for each ship?** I would say yes. Two purses for one ship get in each other's way.
3. **Mixed parties,** such as one ship with two and one with one? I would allow them, because of three friends one is otherwise always left over.
4. **Does everybody on a ship pick a reward?** I would begin with yes, because waiting while somebody else picks is no fun, and take it back if crews get too strong.
5. **Is it right to begin in split screen?** It is by far the quickest way to find out if it is fun, but you need two controllers and somebody beside you.
