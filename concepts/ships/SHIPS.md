# Two big ships: the Mothership and the Dreadnought

**Built,** and tested with two games on one PC, but not yet by a player. The numbers are first guesses. The ships are drawn by `tools/make_pictures.py`, and the sheets here by `python concepts/make_ships.py`.

![Sizes](Sizes.png)

| | Mothership | Dreadnought | *Broadside (now)* | *Juggernaut (now)* |
|---|---|---|---|---|
| Weapons | 4 H, 1 M, 10 S | 4 L, 4 S | *4 M, 4 S, 1 H* | *1 L, 1 M, 6 S, 1 H* |
| Hull | 140 | 165 | *120* | *145* |
| Starting armor | 0 | 30 | *0* | *30* |
| Top speed | 48 | 52 | *57.6* | *52.8* |
| Turning | 23°/s | 37°/s | *43°/s* | *23°/s* |
| Power | 100, 6 per second | 130, 7 per second | *120, 7* | *110, 7* |
| Utility slots | 4 | 3 | *4* | *3* |
| Mass | 1.4 | 1.5 | *1.05* | *1.3* |
| Body | 196 × 376 px | 160 × 396 px | *148 × 296 px* | *184 × 290 px* |
| Price | 1,500 | 2,000, with two guns | *900* | *900* |

- **They need each other.** The Dreadnought can't stop craft and missiles, and the Mothership can't break anything big quickly without its bombers.
- **This is about as big as a ship can be.** The narrowest corridors of The Hulk and the Wreck field are 480 px wide, and from corner to corner these two have about 425 px. Any longer, and they couldn't turn around in there.
- **Only sold from sector 2 on.** They cost a lot to fill, and nobody should get one at the first market.

## The Mothership

![The Mothership](Layout_Mothership.png)

Two hulls with a flight deck between them, and small guns all around. The big sister of the Nest.

![The Mothership in a fight](Fight_Mothership.png)

- **Only two wings are out at once,** the user wants that. The other two wait inside, where lost craft are replaced too.
- **How it plays:** choose a hangar with Q and E and give an order. If its wing is inside, it flies out, and of the two outside the one that has waited longest for an order of its own lands first. That takes about 5 seconds. A right click is still for all that are outside.
- **A lost wing is replaced:** when a hangar has no craft and no spare ones left, one that waits takes its place by itself.
- **What it can carry:**

| Out at the same time | Craft in the air | Damage per second on the cards |
|---|---|---|
| 2 Fighter hangars | 10 | 12 |
| 2 Bomber hangars | 8 | 64 |
| 2 Fighter decks | 20 | 24 |
| 2 Bomber decks | 16 | 128 |

- **Its weakness:** it is slow, wide and has no armor. When its craft are lost, one medium gun is all that is left to aim.

**The catch:** the small guns and the craft fight by themselves, so there may be too little to do. If a playtest shows that, its own key could do something with the wings.

## The Dreadnought

![The Dreadnought](Layout_Dreadnought.png)

A long ram with four big turrets. Like on the Broadside, all guns that can point at the mouse fire together, and each only reaches its own side: two to the left, two to the right, and nothing big straight ahead or behind.

![The Dreadnought in a fight](Fight_Dreadnought.png)

- **How it plays:** fire one side, swing the bow across the target, and fire the other side while the first one loads. The Broadside doesn't need that, because most medium guns load too fast.
- **The slower the gun, the more it is worth to turn.** Going back and forth, one of the sides fired every 4.7 seconds in the test:

| Gun | Loads for | Damage from turning |
|---|---|---|
| Torpedo tube | 10 s | 2 times |
| Sun cannon | 8 s | 1.7 times |
| Main battery | 7 s | 1.5 times |
| Railgun, Rift battery | 5 s | Hardly anything |
| Storm array | 4 s | Nothing |
| Beam lance | Takes power all the time | Nothing, and two at once empty the ship within a few seconds |

- **It comes with two Main batteries,** one for each side. Medium guns don't fit on it, so without them a new one couldn't fire anything big. They are worth 2,000, but selling them only gives 1,000. So the ship never costs less than that, whatever the old one was worth.
- **Its weakness:** four small guns and no hangar. Craft, missiles and Darts get through, and whatever stays in front of it or behind it is safe from the big guns.

**The catch:** when it doesn't turn, two large guns do about as much as the two medium ones of a Broadside (133 with Main batteries, 136 with Kinetics). It only pays off for somebody who learns to swing it.

**Not built:** the four turrets in one line in the middle, so that all of them reach both sides. That is easier to play, but twice the damage without any skill, and too close to simply being the best ship.

Pencil versions are in [workshop](workshop), and [Pencil_style.png](Pencil_style.png) shows them next to the others.
