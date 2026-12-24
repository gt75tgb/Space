# Rescue: a station under fire

**Built.** The fight is called Rescue and comes from the sixth stop on. The numbers here are those of the game for one player, before the sector and the party make enemies tougher. The pictures are now drawn by `tools/make_rescue.py`, and the ones in this folder are the first designs.

![The fight](Fight.png)

The distances in this picture are much shorter than in a real fight.

![Sizes](Sizes.png)

## The station

![The station](Station.png)

A ring where people live, around a garden under glass. Two docks with freight, solar panels, and no guns at all.

- Green like the transport, so everybody sees that it is a friend.
- 620 × 620 px, more than twice as long as the Hauler. It never moves.
- **650 hull, 150 armor.** The transport has 290 and 70.

## The Bandit

![The Bandit](Bandit.png) ![Its laser](Bandit_laser.png)

A pirate with a stolen Laser. It has a mask over its eyes, and its two claws don't match: one is rusty, the other was cut out of a player's ship. It belongs to the Corsair and the Reaver.

| | Bandit | Laser of the players |
|---|---|---|
| Damage per second | 1, grows to 9 | 6.4, grows to 80 |
| Width | 1 to 5 px | 1 to 11 px |
| Grows for | 2.5 seconds | 2.5 seconds |
| Reach | 650 px | 1,800 px |
| On for | 4 seconds, then 5 seconds of rest | As long as there is power |

- **70 hull, 30 armor, speed 85, cost 5.** Middle size, a bit smaller than the Corsair.
- A thin red line shows for 0.6 seconds where it will fire. While the beam grows it turns slower and slower, like yours.
- The beam comes in many tiny hits, so a shield stops all of it, but is empty sooner. Without a shield it hurts.

**How to beat it:** fly sideways, so that the beam can't follow, and hit it while it rests.

**Not built:** Bandits in other fights too. Two of them with Darts would be a good squad from about the seventh stop on.

## The Trebuchet

![The Trebuchet](Trebuchet.png) ![Its bomb](Trebuchet_bomb.png)

A long rail with a ring at its end, and heavy weights on both sides. It throws a bomb into the ring, and the bomb comes out of a small hole at the target.

| | Seconds | What everybody sees |
|---|---|---|
| Loading | 9 | The bomb lies on the rail, and the lights of the ring go on one after the other |
| Aiming | 2.5 | A red circle at the target, and the hole in the ring opens |
| Throw | 0.5 | The bomb flies into the ring |
| The hole | 1.5 | It opens in the middle of the circle with the bomb in it, and then it explodes |

- One bomb every 12 seconds, **45 damage** to everything within 170 px. A shell of the Monitor does 13.
- **220 hull, 110 armor, speed 45, cost 8.** As long as the Monitor. Only in this fight for now.
- Rocks and walls don't help, because the bomb never flies past them.
- **The bomb can be shot down** (26 hull) while it is in the hole. Small weapons aim at missiles first anyway, so whoever stays at the station really protects it.
- **Destroyed while it is loaded,** it explodes with its own bomb and hurts what is around it.
- It can't hit anything within 400 px of itself.

**How to beat it:** go there. It is slow and helpless up close, so it needs Bandits around it.

## The fight

The station is already under fire when the party arrives. **It is won when all Trebuchets are destroyed.**

- **The choice:** fly out and end it, or stay and shoot bombs down. In Stranded and Escort the party waits next to what it protects. Here waiting never wins.
- **Start:** two Trebuchets on different sides, about 1,440 px from the station, with squads that guard them. One Bandit attacks the station itself.
- **Later:** a third Trebuchet comes when the first one is destroyed, or after 35 seconds.
- **The clock:** when nobody does anything, the station is gone after about 95 seconds.
- **More players:** one more Trebuchet for every further player, on another side, so that the party has to split up.
- **Reward:** depends on the hull of the station, from 50 to 100%. A lost station still gives 25%, and the run goes on. Not built: a small market above 75%.

Pencil versions of the designs are in [workshop](workshop), and [Pencil_style.png](Pencil_style.png) shows all of them.
