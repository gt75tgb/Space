# Tricks for prime enemies

**Built on 30 December 2026,** 11 of the 13 tricks. What each one does, with its numbers, is in [ENEMIES.md](../../ENEMIES.md). This page only says why. The numbers are first guesses, and `python tools/read_runs.py` shows how each trick does in real runs.

Before this a prime enemy only had higher numbers. It took longer, but nobody did anything different. Now each one has **one trick**, and each trick asks the party for something else.

The user decided that nobody gets paid for a prime enemy: it only takes more of the threat. So the two tricks that were about a prize were left out, **Stolen weapon** (destroy it to get its weapon) and **Smuggler** (flees with credits).

## Rules for every trick

1. **It changes what you do,** not only how long it takes.
2. **You can see it** before the fight (a line in the list of enemies) and during it (a sign on the enemy itself).
3. **There is an answer for one player with one weapon.** Tricks that need more people only come with more people.
4. **Nobody gets faster,** and nothing kills by surprise. Ships are slow and can't jump out of the way.
5. **Signs are red,** or have the color of a kind of damage. Yellow is for targets, gold for "can't be hurt", blue for shields and violet for wormholes.

## Who can have which

A trick that doesn't fit makes no difference, so the planner only picks from those that do.

| Trick | Not for |
|---|---|
| Battle orders, Avenger, Blood bond | Those that come without at least two others |
| Hot guns | Enemies without guns, and those with lasers, which have pauses of their own |
| Last stand | Those that explode or break up anyway: Fire ship, Dart, Splitter, Cairn |
| Decoys | All but the Gunship, the Assault gunship and the Flint. Big ones would be too much to look at |
| Static field | Those that stay far away: only fighters and tanks have it |
| Distress call | Fights where squads come all the time anyway, the Tether pair, and when the threat can't pay for the squad |
| Vendetta | A single player, enemies without guns, and helpers |
| Self-repair, Adaptive plating | Fit everybody |

**From when on:** sector 1 has the four that are easy to read: Battle orders, Hot guns, Self-repair and Last stand. All others come from sector 2 on. Two prime enemies in one fight never have the same trick, and Battle orders and Avenger never come together.

## Left out on purpose

| Idea | Why not |
|---|---|
| Faster ones, or some that jump away | Fights should stay slow, and hunting is no fun with a ship that turns slowly |
| Drinks from your shield | The answer is to turn the shield off, and phones and controllers can't |
| Explodes at the end | That is the Volatile variant |
| Sends shots back | That is The Mirror |
| Fighters that defend it | The Escort carrier does that, and it adds many small things to the snapshots |
| A change to the attack of every single kind | A class and a test for each of about 50 enemies |

## Names

Two tricks have other names than in the first design, because the game already had those: Commander is now **Battle orders** (The Commander is an elite), and Grudge is now **Vendetta** (Grudge is an augment).

## Traps

- Last stand gives armor and not a shield, because an enemy without a shield has no bubble, and one can't be added later.
- What Blood bond passes on is never passed on again, and no augment works on it (`Enemy.TakeShare`).
- The trick is picked with exactly one roll of the dice, so that a daily run is the same for everybody.
- Nothing about tricks goes into the snapshots, because those are already bigger than one packet.
- Adaptive plating only takes 30% off, because somebody alone often has just one kind of damage.
