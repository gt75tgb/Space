# Several players on one ship

**Only a design. Nothing of it is built or approved.** Numbers are first guesses.

One player flies and uses the utility items. The others sit at the guns. A party of four can be one ship with four people, two ships with two each, or any other mix, and somebody can still have a ship alone.

## In short

- The **pilot** flies, uses utility items, the shield switch, the focus key and what is special about the ship.
- A **gunner** has the slots that they were given, aims them alone and fires alone. So a ship can shoot at several targets at the same time, which one player can't do.
- Whatever slot nobody has belongs to the pilot. A pilot can keep a gun.
- Small guns still fire by themselves. A gunner can take a group of them by hand.
- Power, ammo, shield, armor and hull belong to the ship, so the crew has to talk about them. That is the fun of it.

## Who does what

| | Pilot | Gunner |
|---|---|---|
| Thrust and turning | yes | – |
| Utility items, cloak, shield on and off | yes | – |
| Medium and large guns | those that nobody has | their own ones, together or one by one |
| Small guns | fire alone, the focus key tells them where to go | a battery, see below |
| Hangars | those that nobody has | their own wings and orders |
| Marks (ping) | yes | yes |

**A battery** is three to five small guns on one slot. In the hands of a gunner they all fire at the aim, 25% further than by themselves. As soon as the gunner lets go of the button for two seconds, they defend the ship by themselves again. Without this most ships have nothing for a second gunner:

| Ship | Medium | Large | Hangars | Small | Gunners that have enough to do |
|---|---|---|---|---|---|
| Interceptor | 1 | – | – | 7 | 1, or 2 with a battery |
| Wraith | 1 | – | – | 5 | 1 |
| Engineer, Nest, Guardian | 1 | – | 1 | 5 to 6 | 2 |
| Reactor, Arsenal, Hauler | 2 | 1 shut | 1 | 6 | 2 to 3 |
| Juggernaut | 1 | 1 | 1 | 6 | 3 |
| Broadside | 4 | – | 1 | 4 | 3 |
| Mothership | 1 | – | 4 (two out) | 10 | 3 |
| Dreadnought | – | 4 | – | 4 | 2 to 3 |

Everybody starts with the Interceptor. Two people are fine there. For three or four the lobby says: "Few guns for so many. Two ships are more fun."

## Giving slots

**In the lobby** every player has a line. A button on the line of somebody else says "Join their crew". The one who had the ship first is the pilot, and can make somebody else the pilot.

**In the loadout, in markets and on the map** the picture of the ship shows every slot in the color of its gunner. The pilot clicks a slot and then a name. Everybody can ask for a slot by clicking it, and the pilot sees a small question.

**Without doing anything** it still works: the biggest guns go around the crew, then the hangars, then the batteries. The pilot gets none.

**In a fight** nobody can change slots, except by "hand over": hold a gun for a second, and it goes to the pilot. That is for somebody who has to leave the keyboard.

## What a gunner sees

- The same ship in the middle. The camera moves up to a third of the screen toward the own aim, because a gunner doesn't need to see where the ship flies.
- Only the own slots are big at the bottom. The others are small, in the color of who has them, with their ammo.
- Every gun has its aim line in the color of its gunner, so nobody shoots at the same small thing twice.
- The power bar shows who takes how much right now, as colored parts.
- Forward and backward switch between the own guns, because a gunner doesn't fly.

On a phone a gunner has no stick, only the aim and FIRE. That is the easiest way to play on a phone, and a good reason to build it.

## Sharing the power

First come, first served, with one limit: gunners can't take the last 20%. That part is for the shield and the utility items of the pilot. When a gun stops because of it, the gunner sees "The pilot needs the rest".

## How hard it is

Today a player with four big guns fires one of them, or linked ones at the same target. A crew fires all of them at different ones, so a ship with a crew is stronger than the same ship alone, but weaker than two ships.

| | Counts as |
|---|---|
| A ship with one player | 1 player |
| Every further player on it | 0.4 players |

That number goes everywhere where the game asks for the number of players today: the threat of a fight, the hull of enemies and how many come at once. Two on one ship are 1.4, and four on one ship 2.2. The run log says which party did how much damage, so the 0.4 can be measured after a few runs.

## Credits and rewards

- One purse for each ship. The pilot buys, everybody can suggest with a click.
- Every fight pays a ship 1 share, and 0.4 more for every further player on it, like above.
- **Everybody picks a reward of their own**, but for their own slots: a gunner gets offers that fit their guns, and the pilot gets engines, shields and utility items.
- Upgrades of a weapon are picked by whoever has it.
- In an arena the crew gets one package together, and everybody votes.

## When something goes wrong

| What | Then |
|---|---|
| The ship is destroyed | All of the crew watch. They buy the new ship together |
| A gunner loses the connection | Their guns go to the pilot. When they come back, they get them again |
| The pilot loses the connection | The next one in the list flies. The ship must never leave together with a player |
| Nobody else is on the ship | It is a normal ship again |
| Somebody wants a ship of their own later | Only at a market: they buy a starting ship, like after losing one |

## How to build it

A ship belongs to one player everywhere in the code today, and has the same ID. The plan keeps the ID, and only adds who else is on it.

| Part | Today | Then |
|---|---|---|
| `RunState` | `PlayerState` has the ship, its hull, items and credits | The same for the pilot. New: `CrewOf` (whose ship, 0 for the own one) and `Gunners` (mount → player). Both saved |
| Leaving | `SetAway` keeps the `PlayerState` | First `HandOver` moves everything that belongs to the ship to the next one of the crew |
| `ShipInput` | One for each ship, with one aim | One for each player. The host takes thrust, turning, utility items, shield and focus only from the pilot, and aim, fire, weapon and links of every mount from its gunner |
| `Ship` | `IsFired` and `AimAt` use `_input` | They use `GetInput(mount)`. An input that is too old lets go of the button, as today |
| `Run.OwnShip` | The ship with the own ID | The ship of the own crew. `OwnShip` and the own ID are used in about 45 places, and each has to be looked at: "my ship" or "me"? |
| Shots | `Gun.OwnerId` is the player | The gunner. Awards, the log, loud own guns and the kick of the camera then work by themselves |
| Snapshots | Every turret has its angle | Nothing new, because the turrets are already sent |
| `PlayerCount` | Whole number | `PartyWeight`, a number with a part, for threat and hull. The arena sizes keep the number of ships |
| Phones | Stick, aim, FIRE | `TouchControls` without the stick for gunners |

It changes what is sent, so old and new versions can't play together.

### In this order

1. **Two on one ship, slots given by the game.** Fixed split, no buttons for it. Done when a pilot and a gunner on two PCs can win a fight, and the guns of the gunner go to the pilot when the gunner leaves.
2. **The pilot can leave.** Done when a run goes on, also from a save, after the pilot has gone, and nothing on the ship is lost.
3. **Giving slots,** in the lobby, the loadout, markets and on the map, also on phones.
4. **Difficulty, credits and rewards** as above.
5. **Batteries** of small guns, and the camera of the gunner.
6. **Phones:** the screen of a gunner.

After step 1 it can be tried. When it isn't fun with two people then, stop there.

## What only you can decide

1. **Can a pilot keep a gun?** I would say yes. Flying alone is slow in this game, because the ships are slow.
2. **One purse or one for everybody?** I would take one for each ship. Two people who buy things for the same ship with two purses get in each other's way.
3. **Mixed parties,** such as one ship with two and one with one? I would allow them, because three friends are otherwise always one too many.
4. **Only for a run, or also in the arena?** I would begin with runs.
