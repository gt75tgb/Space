# Themes for sectors 2 and 3

**These are only designs.** Nothing of it is in the game or tested. All numbers are first guesses for one player, before the sector and the party make enemies tougher.

Now all three sectors use the same enemies, and later ones only add more of them. The idea here: each sector after the first one has a **theme** with its own look, its own enemies and one rule that all of them share. After two stops the party should know what kind of place this is.

![All of them](All_enemies.png)

## The six in short

| | Theme | The rule they share | What the player learns | Boss that fits | How much is new |
|---|---|---|---|---|---|
| **1** | *The border (now)* | *None, it is where one learns the game* | | *Vanguard, Flagship* | |
| 2A | [The Brood](#2a-the-brood) | What dies feeds the others | Fight where the flesh is | Hive, Kraken (both in the game) | Middle |
| 2B | [The Drowned Fleet](#2b-the-drowned-fleet) | A wreck can get up again | Finish what you started | Angler (already designed) | Middle |
| 2C | [The Long Winter](#2c-the-long-winter) | Every hit leaves frost | Never stand still | None yet | Much |
| 3A | [The Crown](#3a-the-crown) | In formation they share damage | Break the formation first | Capital ship (in the game), Lance | Little |
| 3B | [The Assembly](#3b-the-assembly) | They learn what hurts them | Use more than one weapon | Ring (in the game) | Middle |
| 3C | [The Furnace](#3c-the-furnace) | Hits set you on fire | Know when to slow down | None yet | Much |

**How a theme is picked:** by the boss. `RunState.PickBosses` already picks one for each sector when a run starts, so the theme comes with it and nothing else has to be decided. The map can show it from the first stop.

**Suggested first: 2A and 3A.** Their bosses are in the game, and many enemies that exist now already fit them. Then 3B for the Ring. After that 2B with the Angler, because until then sector 2 is always the Brood.

**Winter and Furnace are opposites:** frost falls off when you are fast, and fire goes out when you are slow. They are the most work, because both need something new on the ships of the players.

## Enemies that exist now

About two thirds of a fight can be enemies that are there already, if they are sorted:

| Theme | Fits already |
|---|---|
| The border | Drone, Gunship, Missile frigate, Minelayer, Splitter, Freighter, and all of the scavengers: Dart, Cutter, Breacher, Corsair, Bandit |
| The Brood | Leech, Carrier (its craft as young ones), The Harvester |
| The Drowned Fleet | Phantom, Veil, Jammer, Fire ship, The Silent One |
| The Long Winter | Lancer, Aegis, The Mirror |
| The Crown | Bulwark, Cruiser, Battle carrier, Assault gunship, Shield tender, Escort carrier, The Commander, The Twin Wardens |
| The Assembly | Welder, Screener, Tether pair, Swarm frigate, The Foundry, The Binary |
| The Furnace | Monitor, Torpedo bomber, Trebuchet, The Siegebreaker |

They keep their pictures at first. A second color for each theme would help a lot and is little work.

## What all of them have in common

- **Something red glows on every enemy**, whatever it is made of. So nobody mistakes the pale light of the Drowned for a friend.
- **Nothing is violet**, because only wormholes and Rift weapons are.
- Normal ones are small. Those that come close to the size of the players are **rare**, with a cost of 7 or more.
- The gold of the Crown is darker than the yellow of targets. Whether that is enough has to be tried in a fight.

---

## 2A. The Brood

![The Brood](Theme_Brood.png)

**Rule: nothing goes to waste.** Each one that dies leaves a piece of flesh for 20 seconds. Whoever eats it gets 30% of its hull back. Plasma and explosions burn it.

**Where:** nebula, and rocks covered with eggs.

![A fight against the Brood](Fight_Brood.png)

| Enemy | Size | Hull | Armor | Speed | Cost |
|---|---|---|---|---|---|
| Mite | 48 × 50 | 8 | – | 165 | 1 |
| Mantis | 130 × 140 | 48 | – | 120 | 3 |
| Spitter | 120 × 144 | 55 | – | 70 | 4 |
| Ray | 270 × 250 | 85 | – | 95 | 6 |
| Brooder (rare) | 220 × 250 | 190 | 60 | 45 | 8 |
| Matriarch (elite) | 380 × 440 | 650 | 120 | 50 | – |

- **Mite:** comes in groups of six and bites. It flies to flesh first and to you second. After two pieces it stops for 3 seconds and becomes a Mantis. **Beat it:** destroy the first ones far away from the others.
- **Mantis:** stays behind you, about 450 px away. When your front points at something else for 3 seconds, a short lane shows and it jumps for 14 damage. **Beat it:** turn around, and it backs off.
- **Spitter:** throws acid where you are flying to. The puddle stays for 10 seconds and takes 3 armor per second. **Beat it:** hit the sack from behind. It bursts and hurts everything around it.
- **Ray:** flies over everything, in a straight line across your ship, and drops five spores that explode after 1.5 seconds. A lane shows its way. **Beat it:** fly to the side of the lane. Its tail hits whoever chases it, so shoot it from the side.
- **Brooder:** has no weapon. It glues five eggs to a rock, and three Mites come out of each after 12 seconds. **Beat it:** eggs have 10 hull, and one explosion gets all of them.
- **Matriarch:** her three sacks are parts. The red one makes Mites, the green one Spitters, the white one Mantises. Below half of her hull she calls everybody back and eats them. **Beat it:** choose which young ones you never want to see again.

## 2B. The Drowned Fleet

![The Drowned Fleet](Theme_Drowned.png)

**Rule: nothing stays dead.** What you destroy stays as a wreck for 15 seconds. When a Wisp or the ring of a Bell reaches it, it gets up with half of its hull, but only once. A wreck has 20 hull, and when that is gone, it is over.

**Where:** the ship graveyard, the Wreck field, and dark space.

![A fight against the Drowned Fleet](Fight_Drowned.png)

| Enemy | Size | Hull | Armor | Speed | Cost |
|---|---|---|---|---|---|
| Wisp | 48 × 72 | 10 | – | 150 | 2 |
| Hollow | 120 × 176 | 45 | – | 75 | 2 |
| Lamplighter | 130 × 200 | 60 | 15 | 65 | 4 |
| Bell | 170 × 190 | 110 | 50 | 35 | 6 |
| Drifter (rare) | 190 × 310 | 180 | 90 | 60 | 8 |
| Ferryman (elite) | 250 × 540 | 700 | 200 | 45 | – |

- **Wisp:** can't hurt you. It waits far away until there is a wreck, and is gone after it has woken it up. **Beat it:** small weapons get it easily when somebody is close to the wreck.
- **Hollow:** a broken frigate with one light gun. The most common one, and cheap because it is meant to be destroyed twice.
- **Lamplighter:** shines a cone of light 700 px far that turns slowly. All others aim better at whoever is in it, and see them behind clouds too. **Beat it:** leave the light, or go behind it.
- **Bell:** rings every 12 seconds. The ring wakes up all wrecks within 600 px and stops small weapons for 2 seconds. It swings for 3 seconds before that. **Beat it:** any big hit while it swings stops the ring.
- **Drifter:** throws its anchor next to you and swings around it once, with the chain between them. A circle shows its way. A hit does 20 damage and pushes you out. **Beat it:** stay outside. After that it hangs still for 4 seconds.
- **Ferryman:** collects wrecks and carries up to five. Every 20 seconds it unloads all of them at once, awake. **Beat it:** leave it no wrecks. Each hit on a loaded wreck also hurts it.

## 2C. The Long Winter

![The Long Winter](Theme_Winter.png)

**Rule: keep moving.** Every hit leaves one step of frost on the ship, five at the most. Each step makes it turn and charge 8% slower. Above half of its top speed one step falls off every 2 seconds.

**Where:** a belt of ice instead of rocks. Some of it breaks.

![A fight against the Long Winter](Fight_Winter.png)

| Enemy | Size | Hull | Armor | Speed | Cost |
|---|---|---|---|---|---|
| Splinter | 36 × 76 | 7 | – | 140 | 1 |
| Prism | 130 × 126 | 40 | – | 80 | 3 |
| Rime | 150 × 190 | 70 | 30 | 90 | 4 |
| Halo | 210 × 210 | 100 | 40 | 40 | 6 |
| Glacier (rare) | 250 × 280 | 120 | 7 × 30 | 40 | 8 |
| Winter Queen (elite) | 380 × 420 | 600 | 6 × 50 | 30 | – |

- **Splinter:** six of them line up, aim together and shoot themselves at you one after the other, every 0.4 seconds. **Beat it:** keep turning the same way until the last one is gone.
- **Prism:** stays in front of a friend. Every shot that goes through it becomes three. Your energy shots do too when you hit it from behind. **Beat it:** kinetic breaks it at once, or use it for yourself.
- **Rime:** flies past you and leaves a wall of ice for 20 seconds. Each piece has 15 hull and stops shots of both sides. **Beat it:** fly in front of it, or break one piece.
- **Halo:** four beams of 450 px that turn slowly, for 7 damage per second. They change direction every 10 seconds and stop for a second before that. **Beat it:** fly with the beams, and shoot the middle through the ring.
- **Glacier:** seven pieces of ice around an old frozen ship. A piece that breaks off flies on as a rock. Without ice it is twice as fast and has a cannon. **Beat it:** only open one side, and stay there.
- **Winter Queen:** her six spires fire in turn and grow back 20 seconds after they break. With all six broken at once her heart is open for 8 seconds. **Beat it:** hurt all of them first, and then break them quickly.

---

## 3A. The Crown

![The Crown](Theme_Crown.png)

**Rule: they fight as one.** Thin lines connect those that stand in formation. A third of every hit is shared between the others in it. A formation breaks for 10 seconds when its Herald is lost or when somebody flies through it.

**Where:** open space, and walls of fortresses.

![A fight against the Crown](Fight_Crown.png)

| Enemy | Size | Hull | Armor | Shield | Speed | Cost |
|---|---|---|---|---|---|---|
| Squire | 62 × 70 | 14 | 8 | – | 150 | 1 |
| Pikeman | 110 × 250 | 65 | 40 | – | 65 | 4 |
| Herald | 204 × 190 | 55 | – | 30 | 80 | 4 |
| Organ | 200 × 220 | 90 | 40 | – | 45 | 6 |
| Executioner (rare) | 270 × 310 | 220 | 110 | – | 60 | 9 |
| Regent (elite) | 360 × 440 | 700 | 200 | 150 | 50 | – |

- **Squire:** has a light gun, and flies into the way of big shots that are meant for its knight. **Beat it:** small weapons first, the big shot second.
- **Pikeman:** a beam of 300 px in front of it that is always on, for 12 damage per second. Three or four come toward you in a row. **Beat it:** they turn slowly, so go around the end of the row.
- **Herald:** blows its horn every 15 seconds. 2 seconds later everybody near it fires at the same time. **Beat it:** destroy it first, or get behind a rock when you hear the horn.
- **Organ:** nine shells land in three rows, one row every 0.7 seconds, always away from it. Circles show all of them at once. **Beat it:** fly toward it, through the row that has already landed.
- **Executioner:** marks the ship with the least hull, follows it for 6 seconds and strikes along a lane for 40 damage. 80 damage in that time make it stop. **Beat it:** everybody helps the one who is marked. In a party of four this is the most fun of all of them.
- **Regent:** four jewels fly around it. Red: its guns fire faster. White: its armor comes back. Black: you can't see who is marked. Blue: a shield for everybody. **Beat it:** every jewel is a part, and what you leave for the end stays until the end.

![](Regent_jewel_red.png) ![](Regent_jewel_white.png) ![](Regent_jewel_black.png) ![](Regent_jewel_blue.png)

## 3B. The Assembly

![The Assembly](Theme_Assembly.png)

**Rule: they learn.** When three of them were destroyed by the same kind of damage, all others take 30% less of it. Their lamps show which kind. It changes as soon as another kind has destroyed three.

**Where:** built arenas with corridors, and station ruins.

![A fight against the Assembly](Fight_Assembly.png)

| Enemy | Size | Hull | Armor | Speed | Cost |
|---|---|---|---|---|---|
| Cell | 56 × 50 | 12 | – | 130 | 1 |
| Metronome | 130 × 160 | 50 | 20 | jumps | 4 |
| Magnet | 170 × 180 | 80 | 50 | 55 | 5 |
| Observer | 180 × 180 | 85 | – | 70 | 5 |
| Printer (rare) | 260 × 280 | 200 | 100 | 35 | 9 |
| Architect (elite) | 400 × 400 | 650 | 250 | 40 | – |

- **Cell:** weak alone. Six of them form a ring and fire one strong beam every 8 seconds, for 25 damage. **Beat it:** destroy one, and the ring falls apart until another Cell comes.
- **Metronome:** jumps 200 px every 2 seconds and fires right after it. A circle shows where it will be. **Beat it:** it never changes its rhythm, so shoot at the circle.
- **Magnet:** bends shells, rockets and torpedoes away within 350 px. Energy and beams go straight through. **Beat it:** use energy, or fly close, where there is no time to bend anything.
- **Observer:** looks at one ship. After 5 seconds it has a copy of the active weapon of that ship and fires it back, weaker. **Beat it:** break its view, or show it your worst weapon. `ReaverShip.PutWeapon` already puts weapons of players on enemies.
- **Printer:** prints a copy of the last enemy you destroyed, in 10 seconds. One sees it grow. **Beat it:** destroy something small last. Half-done prints break with one hit.
- **Architect:** puts blocks of wall around the party until only one way out is left, and there it waits. **Beat it:** every arm is a part. With two arms it builds half as fast, and without arms it can't build at all.

![](Cell_ring.png) ![](Architect_block.png)

## 3C. The Furnace

![The Furnace](Theme_Furnace.png)

**Rule: fire.** Hits set your ship on fire: 1.5 damage per second to the armor, then the hull. It goes out after 6 seconds, or after 2 when you fly slower than a third of your top speed.

**Where:** close to a sun, with solar flares. Rocks are the only shadow.

![A fight against the Furnace](Fight_Furnace.png)

| Enemy | Size | Hull | Armor | Speed | Cost |
|---|---|---|---|---|---|
| Cinder | 52 × 60 | 10 | – | 145 | 1 |
| Salamander | 140 × 220 | 60 | 25 | 110 | 4 |
| Bellows | 180 × 200 | 75 | 30 | 55 | 4 |
| Corona | 230 × 230 | 110 | 60 | 40 | 6 |
| Crucible (rare) | 230 × 270 | 170 | 130 | 40 | 8 |
| Icarus (elite) | 620 × 420 | 600 | 150 | 60 | – |

- **Cinder:** flies at you, and leaves fire for 8 seconds where it bursts. **Beat it:** choose where it dies.
- **Salamander:** comes close and breathes fire in a cone of 260 px for 3 seconds. Its armor is only in front. **Beat it:** stay beside it, it turns slowly while it breathes.
- **Bellows:** blows everything in front of it away: ships, fire and shots. It likes to blow you into the fire of others. **Beat it:** fly to its side. An explosion right in front of it sets it on fire.
- **Corona:** every 9 seconds a ring of fire goes out from it, up to 700 px. There is one gap, and its cold vent shows for 3 seconds where. **Beat it:** find the gap, or hide behind a rock.
- **Crucible:** pours a river of metal in front of it that stays for 12 seconds and burns everybody, also its friends. **Beat it:** a big hit from the side while it pours spills the pot over itself, for 100 damage.
- **Icarus:** six sails feed its gun with sunlight. With all of them it fires every 4 seconds, with one every 16. In the shadow of a rock they don't work. When all are gone, it burns and dives at you again and again. **Beat it:** leave it one sail until its hull is low.

---

## Ideas for the two bosses that are missing

- **Winter: the Comet.** It flies around the whole arena on a fixed path, too fast to follow. Every round it comes closer to the middle, and its tail freezes everything it goes over.
- **Furnace: the Second Sun.** A small star in chains. The party breaks the chains, or the light goes on and off between four anchors, and only shadow is safe.

## What else a theme could change

- **Color:** `Sectors.GetColor` already tints the map and the stars. It would ask for the theme instead of the sector.
- **Arenas:** a theme picks which layouts and conditions come more often.
- **Rewards:** one weapon for each theme that only comes there. An acid thrower, an anchor, a prism.
- **Radio:** one line when the party arrives, so that everybody understands the rule.

## Files

| | |
|---|---|
| `Theme_*.png` | Close pictures and true sizes of a theme |
| `Fight_*.png` | A sketch of a fight. Distances are much shorter than in a real one |
| `Mite.png` and so on | Each enemy as big as in the game, without a background |
| `large/` | The same ones three times as big |
| `workshop/` | The same ones as pencil on paper |

They come from `make_sector_enemies.py` and `make_sector_sheets.py` one folder up.

![All of them as pencil on paper](Pencil_style.png)
