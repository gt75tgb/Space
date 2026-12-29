# A harder end, and somebody who was here before

**Built.** This is why it was made like this. The numbers and texts of the game are in the files that it names, and where it became different is in [What became different](#7-what-became-different). The pictures are drawn by `python concepts/make_precursors.py`.

One idea holds all of it together: **what the precursors have made happens more than once.** Their enemies attack twice, their weapons fire twice, and their ship can take back the last four seconds.

1. [The late game gets harder](#1-the-late-game-gets-harder)
2. [The Caretakers](#2-the-caretakers): five new enemies and an elite
3. [The precursors instead of the forty-one](#3-the-precursors-instead-of-the-forty-one)
4. [Three Echo weapons](#4-three-echo-weapons)
5. [The Relic](#5-the-relic): the ship
6. [Build order](#6-build-order)
7. [What became different](#7-what-became-different)

---

## 1. The late game gets harder

**Why:** of the 17 lost runs in the logs, 15 ended in sector 1, two in sector 2 and none in sector 3. Only two runs got to sector 3, both alone, so this is a hint and not a proof. On average the two winners lost 1 and 6% of their hull in a fight of sector 2, and 7 and 15% in sector 3.

**Sector 1 stays exactly as it is.** Everything here starts after the first boss.

### Everybody gets a bit stronger

`Sectors` gets a second curve, `GetLateness`: 0 until the depth 9, 1 at the end, with an exponent of 0.6. So it already helps in sector 2, where the runs were the easiest.

| What | Now | New |
|---|---|---|
| Hull, armor and shield of normal enemies (`GetNormalStrength`) | up to × 1.64 | + 0.2 × lateness, up to × 1.84 |
| Their damage (`GetNormalDamage`) | up to × 1.3 | + 0.15 × lateness, up to × 1.45 |
| Threat (`FightPlanner.EasierStart`) | A new sector starts 2 steps easier | 1 step |
| Attackers at once, at the end of a run | 6, 11, 15, 20 for one to four players | 7, 14, 19, 24 |
| Elites and bosses: strength by sector | 1 / 1.2 / 1.45 | 1 / 1.25 / 1.6 |
| Elites and bosses: damage by sector | 1 / 1.1 / 1.2 | 1 / 1.15 / 1.3 |

What that means for a normal fight that can come from the first stop on, such as Patrol, as strength × damage × threat:

| Stop | 1 to 12 | 13 | 18 | 23 | 25 | 30 | 35 |
|---|---|---|---|---|---|---|---|
| Harder by | 0% | 10% | 17% | 21% | 26% | 29% | 31% |

- **The Mirror and The Maw stay as they are.** Bots already lose more than twice their hull there. The `Toughness` in their waves goes down by the same 10%.
- **The arena uses the same curves,** so its waves get harder too, from wave 6 on. If that is too much, `RunMode.Arena` leaves the new part out.

### Some enemies get a bit busier

More hull only makes a fight longer, so these get less rest instead. Only the two fleets, and not their elites, because those are hard enough.

| Enemy | Now | New |
|---|---|---|
| Obelisk | 2 slugs, then 6 s of rest | 3 slugs, 5 s |
| Basalt | Two Spikes every 12 s | Every 10 s |
| Geode | A new Shard every 7.5 s | Every 6 s |
| Sickle | Its laser rests for 5 s | 4 s |
| Spindle | Rests for 6 s | 5 s |
| Pincer | 2 Stingers every 11 s | 3 Stingers |
| Husk | Its laser rests for 5.5 s | 4.5 s |
| Harrow | A new Barb every 7 s | Every 6 s |

---

## 2. The Caretakers

![The Caretakers](Caretakers.png)

Machines that the precursors have left behind. They close mornings that somebody has left open, and nobody has left more of them open than you. They aren't angry. They clean up.

**Where:** first one small group in the second half of sector 2, as a sign. Then more and more of them in sector 3, and most of all at the Loom, which has no enemies of its own until now.

### The rule: everything comes twice

![How an echo works](Fight_Echo.png)

When a Caretaker attacks, a **red afterimage** stays where it was. Three seconds later the afterimage does the same attack again, from the same place in the same direction, and is gone.

- **What the player learns:** don't fly back to where you have just dodged.
- An echo does 60% of the damage. It comes even when the Caretaker is destroyed in between.
- Rocks stop an echo like any other shot.
- An afterimage can't be hit, except for those of Midnight.

### All of them

| Enemy | Size | Hull | Armor | Speed | Cost | From stop | Attack |
|---|---|---|---|---|---|---|---|
| Tick | 46 | 14 | – | 150 | 2 | 21 | One small bolt, 4 damage |
| Pendulum | 130 × 190 | 110 | 55 | 75 | 7 | 21 | A beam that swings, 16 per second |
| Sundial | 180 | 120 | 70 | 45 | 8 | 25 | Three circles, 14 damage each |
| Hourglass (rare) | 170 × 230 | 170 | 80 | 50 | 10 | 27 | None. It turns others back |
| Escapement (rare) | 270 | 270 | 160 | 38 | 13 | 31 | Slugs in four directions, 12 each |
| Midnight (elite) | 400 × 440 | 850 | 320 | 42 | 9 | 27 | Everything, and all of it again |

The numbers are those in the scenes, before the sector and the party make them stronger.

- **Tick:** comes in groups of five. All of them fire in the same moment, every 2.5 seconds, and in between they only fly. **Beat it:** small weapons, and listen to the rhythm.
- **Pendulum:** stays about 450 px away and swings a beam of 620 px over 70 degrees, in 3 seconds. A thin line shows where it starts, 0.8 seconds before. Then it rests for 5 seconds, while its echo swings. **Beat it:** cross behind the beam and not in front of it, and hit the Pendulum while the echo swings, because then it can't fire.
- **Sundial:** stays about 900 px away. Three circles of 110 px: one where you are, one where you will be in 2 seconds, one between you and the closest rock. They burst after 2 seconds, and again 3 seconds later. **Beat it:** turn instead of flying on, and don't go through the old circles.
- **Hourglass:** every 12 seconds it picks the enemy within 600 px that has lost the most, and turns it back to what it had 6 seconds ago. A line shows which one, 2.5 seconds before. It can't turn back itself, another Hourglass, or anybody who is already destroyed. **Beat it:** finish what you have started, or hit the Hourglass for 60 damage while the line is there. That breaks it off.
- **Escapement:** four long guns, like the hands of a clock. Every 5 seconds they fire along four lanes of 1,000 px, then the whole wheel turns by 30 degrees, always the same way. The lanes show for 1.6 seconds. The echo is the cross from before. **Beat it:** stay in a gap and turn with it. Close to it the gaps are narrow, but its guns can't follow anybody.

### Midnight

![Midnight](Fight_Midnight.png)

It has twelve lamps, and one more lights up every 8 seconds. With each lamp it attacks once: a volley, a swinging beam or three circles, in turns. **Its afterimages don't fire after three seconds. They wait.** When the twelfth lamp is lit, all that are left fire at once, and then the lamps go out and it starts again.

- An afterimage has 15 hull. Whoever flies through it or shoots it gets rid of it. Small weapons don't aim at them by themselves.
- Each one that is left does 12 damage. Twelve of them, all aimed at where the ships are then, are the end of most ships.
- **The choice:** hurt Midnight, or clean up. In a party one player can clean while the others fire.
- With more players two or three attacks come with each lamp, so there is more to clean, and never more than 24 afterimages.
- It has two squads of Ticks with it, like other elites.

### Fights and squads

| Fight | Type | From stop | Threat | Squads |
|---|---|---|---|---|
| Caretakers | Normal | 25 | 18 | Ticks (always), Pendulums, Sundials, Hourglass, Escapement |
| Midnight | Elite | 27 | 4 | Ticks, Pendulums |

| Squad | Who | |
|---|---|---|
| Ticks | 5 Ticks, up to 10 | Also in other fights from stop 21 on |
| Pendulums | 1 Pendulum and 3 Ticks, up to 3 Pendulums | Also in other fights from stop 21 on |
| Sundials | 1 Sundial and 1 Pendulum, up to 2 Sundials | Also in other fights from stop 25 on |
| Hourglass | 1 Hourglass, 2 Pendulums | `IsRare`, `KeepsTogether` |
| Escapement | 1 Escapement, 4 Ticks | `IsRare` |

All of them have `NeverEarly`, so that NG+8 doesn't bring them into sector 1.

### How it works inside

- A new node `EchoCycle` in the scene of an enemy, like `LaserCycle`. It writes down place, direction, time and what was fired.
- Every machine sees every shot already, so every machine can repeat it by itself after 3 seconds. **Nothing new is sent,** except for the afterimages of Midnight, because those can be destroyed. They are small enemies with `Counts` off.
- Only the host does damage, as with all shots.
- An Hourglass needs what every enemy had 6 seconds ago. Only the host knows it, one number each second.

---

## 3. The precursors instead of the forty-one

### What really happened

No text says all of this, but new texts must fit to it.

- The Accord could build everything for Daybreak but the Keystone. **That can only be found, because the precursors have made it.** This is already in the story. Until now nobody asks who left it there.
- They had lost something, like you. They went back to change it, and it worked, but something else was lost instead. So they went back again, each time a bit further.
- Every time fewer of them came along. In the end they were so early that there was nobody else. People call them the first ones. **They were the last ones, and only walked the wrong way.**
- That is why deeper finds are newer and have higher numbers.
- A morning that somebody leaves doesn't close by itself. They built the **Caretakers** to close them. Those don't ask who is still inside.
- At the very end they put the Keystone to sleep and took it past the last star, so that nobody finds it. Only somebody who can't bear a loss flies that far. So exactly the wrong ones have found it.
- **They also knew how it can be done:** a ship leaves a morning open, a voice doesn't. They found that out when there was nobody left to call.
- They never get a name, a face or a picture. Everybody only says "they".

### How clues are found

It stays what works today: something drifts in one of the normal fights and calls every nine seconds, and whoever stays next to it for a moment reads it. What changes:

| | Now | New |
|---|---|---|
| What it is | A wreck of the Accord | A piece of something pale and round, with a cold light |
| How many in a run | One | **One in every sector** |
| Which one | A ship by chance | The next clue of this sector, always in the same order, so that it is a story |
| For whom | The same for everybody | **Everybody gets their own next one,** because one player has found more than another |
| When all are found | An old one again | It repairs 10% hull |

There are 22: seven for each sector, and one last one. It only shows up at the Loom, for a player who has all the others.

### What clues open

The levels of the factions already work like this. As there, the clues of the **host** count for the whole party and are fixed when a run starts.

| Clues | Opens |
|---|---|
| 3 | Echo blaster |
| 7 | Echo cannon |
| 12 | Echo battery |
| 16 | The Relic |

Somebody who mostly loses in sector 1 finds one in a run, and has seven after seven runs. So the first two weapons can be reached without ever beating a boss.

### All clues

**The human worlds: what people have dug up**

| | Clue | Text |
|---|---|---|
| 1 | The cup | A cup of white china, older than the star it was found at. It is still warm. The museum has written: purpose unknown. Somebody has written below that: tea? |
| 2 | The step | One step of a staircase, worn down in the middle. It takes three hundred years of feet to do that. There is nothing above it and nothing below it, and there never was. |
| 3 | No dust | The farmers plough around it. In four hundred years no dust has ever settled on it. The children say that is because it hasn't happened yet. |
| 4 | Rows of five | Eleven thousand scratches, in rows of five. A professor has proved that they count days. A student asked why it is always the same day, and got a bad mark. |
| 5 | The deep layer | The deeper they dug, the newer it looked. The report ends there, because the money did. |
| 6 | Number 9,114 | A piece of a ship, with a number: 9,114. In the rock below it lies 9,115. Everybody thinks that they were counting down. |
| 7 | Return to sender | A customs form from the first year of the Accord. One stone, small and gray, always a bit warm. Not accepted. The address of the sender is behind the last star of the rim. |

**The stone front: what stone remembers**

| | Clue | Text |
|---|---|---|
| 8 | The first sound | Lithoids are named after the first sound that they have kept. The oldest one of all was called Footsteps. |
| 9 | In that order | There is a song about everybody who has ever come here. About them it says that they left, and then that they came. We asked again. It says: in that order. |
| 10 | The chairs | A hall below the rock, with ninety thousand chairs. Below it is one with nine hundred, and below that a room with nine. At the bottom there is one chair, and it looks at the door. |
| 11 | One word | The lithoids have kept a word that was said to them before they could hear. It means either "sorry" or "again". |
| 12 | The lamp | It lights up when somebody comes close. It has no battery. "It borrows the light from later," says the engineer, and then she goes for a walk. |
| 13 | Three pictures | Burned into the stone: a city, and something that falls on it. Next to it the same picture, without the thing that falls. Next to that the same picture, without the city. |
| 14 | The list | A machine sweeps the same piece of rock, again and again. It has a list of mornings, and nearly all of them are crossed out. Yours isn't. |

**The nests: what they have written themselves**

| | Clue | Text |
|---|---|---|
| 15 | First page | We had lost, and we had a machine. You would have done it too. |
| 16 | Second page | We came nine days too late. So we built a better one, and went back further. It worked. Something else was lost instead. |
| 17 | A page with a stain | Every time some of us stayed, because they liked it there. We didn't blame them. We should have counted them. |
| 18 | About the machines | A morning that you leave stays open. So we built the Caretakers, who close it from the outside. They are good machines. They don't ask who is still in there. |
| 19 | A page about rain | There is nobody before us any more. We have looked. There are oceans, and it rains. They will say that we were the first. We were the last, and only walked the wrong way. |
| 20 | Past the last star | We have put it to sleep, and carry it to where nobody goes. Only somebody who can't bear a loss would fly that far. We are sorry. That is exactly who shouldn't find it. |
| 21 | The last page | If you read this, it is awake, and you are late. A ship leaves a morning open. A voice doesn't. We only understood that when there was nobody left to call. |

**At the Loom**

| | Clue | Text |
|---|---|---|
| 22 | Another hand | Below the last page there is one more line, in another hand. You know the hand. It says: we have read it. Thank you. We will pass it on. The ink is older than the star. |

### The endings

The first two stay as they are. In **Nine seconds** (after both bosses of NG+10) the names go, and the voice gets another meaning.

Page 1, the second half:

> A ship can't go back further than the day on which the Keystone woke up. That is why you are always late. But a voice weighs nothing. Somebody has written that down for you, a very long time ago.

Page 2, the second half:

> "Leave the city. Take the children first. Don't wait for us, we are going to be late." There is still a second left. You think of a single chair that looks at a door, and so you say: "And whoever else can hear this: we have found your letter."

Page 3:

> Day 4,018. The city has fallen, and nearly everybody got out.
>
> "Welcome home," says Slow Rain, and then nothing for a long time. "Something is different. The oldest song has one more line."
>
> So that is how it is done, you think. One voice at a time. And you turn your ship around.

With all 22 clues, page 3 is this instead:

> Day 4,018. "Welcome home," says Slow Rain. "There is a call for you. It is very old. It came before there was anybody who could have answered it."
>
> For nine seconds you hear rain, and somebody who moves a chair. Then a voice says a word that means either "sorry" or "again". But this time you are quite sure that it means "thank you".

### What has to change

| Where | What |
|---|---|
| `LostShips` → `Clues`, `LostWreck` → `ClueSite` | The 22 texts, and which one is next. New picture `Clue_site`, normal and pencil |
| `RunState` | Three stops instead of one (`_clueStops`), and which were read. Raise `SavedRun.Format`, and give old saves new stops |
| `RunManager`, `Run` | The message only says that it was read. Every machine opens the next clue of its own player |
| `Progress` | New part `[clues]`. The old `[lost_ships]` stays in the file and isn't read any more |
| `FactionLevels` | A third number, `Clues`, and `NeedsClues` in `ItemData` and `ShipData`. `UnlockPopup` shows what is new |
| `Logbook` | The page "The forty-one" becomes "Clues": three columns with seven lines, and the last one below |
| `Endings`, `EndingPicture` | The texts above. `GatePicture` has 22 lamps, and as many are lit as clues were found. `VoicePicture` without a name |
| `MenuArt` | "Clues found: 3 of 22" |
| Event 17, "First the names" | Stays. The Morning Debt is just a ship then, and isn't counted any more |
| `EnemyBook` | Lines for the five Caretakers and Midnight |
| Translations | About 80 new texts in three languages |
| [STORY.md](../story/STORY.md), CLAUDE.md | The parts about the forty-one |

**What is lost:** the forty stories about ships, and which of them somebody has found. The clues start at 0 for everybody.

---

## 4. Three Echo weapons

![The Echo weapons](Echo_weapons.png)

Tuning forks with light between the prongs. **Every shot happens more than once,** and one can see on the weapon how often. All three do energy damage, so they are weak against shields.

| | Echo blaster | Echo cannon | Echo battery |
|---|---|---|---|
| Size | Small | Medium | Large |
| What it does | The bolt flies through everything, turns around at its end and flies back to the ship | 2 seconds later the same shot comes again, from where the ship was | It comes again after 2 seconds, and once more after 4 |
| Damage | 3.8 on each way | 58, two times | 190, three times |
| Shots per second | 1.2 | 0.6 | 0.25 |
| Damage per second, if only the first one hits | 4.6 | 35 | 48 |
| If all of them hit | 9.1 | 70 | 143 |
| Power for a shot | – | 14 (8.4 per second) | 40 (10 per second) |
| Range | 650 | 1,100 | 1,300 |
| Price | 300 | 1,000 | 2,300 |
| Rarity | Rare | Rare | Rare |
| Sold from stop | 6 | 13 | 18 |
| Style and firing type | Bullet, Small | Bullet, Gun | Bullet, Gun |

**Next to others,** in damage per second against one target: Pulse blaster 7, Mass driver 68, Plasma caster 43 with a blast, Railgun 135, Main battery 103 with a blast.

- **How it plays:** an Echo cannon is the best energy weapon against somebody who stands still, and a bad one against somebody who flies away. A player who thinks ahead fires, flies on, and catches an enemy between both shots. And whoever holds something in place helps a lot: Cryo projector, Paralysis, a Slow field.
- **An echo costs nothing** and needs no line of sight when it starts, but rocks and walls stop it. It also comes when another weapon was picked in between.
- **Augments** work on every shot, also on the echo. Ranging and Grudge gain the most from that, so look at those first.
- **The rule for large weapons:** the battery is about twice as strong as the cannon and reaches a bit further. The pair goes into the list in CLAUDE.md: Echo battery (Echo cannon).
- **Pivot and sizes** follow the rule: middle of the round base, 19 × 38, 25 × 50 and 33 × 65.

**Inside:** `EchoGun` repeats its own shot after a while. Every machine does that by itself, so nothing is sent. `EchoBolt` overrides `Steer` for the way back. `BadShip.FiresLike` needs a line for both big ones, and enemies that carry weapons of players may only get the cannon.

---

## 5. The Relic

![The layout](Layout_Relic.png)

Pieces that belong together and don't touch each other. Nobody knows what holds them. The crew says that one gets used to it.

![Sizes](Sizes.png)

| | Relic | *Juggernaut (now)* | *Reactor (now)* | *Wraith (now)* |
|---|---|---|---|---|
| Weapons | 1 L, 2 M, 4 S | *1 L, 1 M, 6 S, 1 H* | *2 M, 6 S, 1 H, and a large one to open* | *1 M, 5 S* |
| Hull | 90 | *145* | *90* | *80* |
| Starting armor | 0 | *30* | *0* | *0* |
| Top speed | 66 | *52.8* | *74.4* | *90* |
| `TurnForce` | 0.42 | *0.28* | *0.49* | *0.81* |
| Power | 150, 9 per second | *110, 7* | *180, 11* | *110, 7* |
| Utility slots | 3 | *3* | *4* | *4* |
| Mass | 0.9 | *1.3* | *0.95* | *0.75* |
| Body | 200 × 325 px | *184 × 290 px* | | |
| Price | 1,700 | *1,100* | *1,000* | *500* |

It is empty when it is bought, has no hangar, and is sold from sector 2 on.

### What only it can do: four seconds back

The key that hides the Wraith (`ship_special`) takes the Relic back to **where it was four seconds ago, with the hull, armor and shield that it had then.**

- A pale outline always shows its own player where that is.
- It takes 40 power and is ready again after 45 seconds. A fight starts with 15 seconds left to wait.
- Ammo, power and everything that others have done stay as they are.
- It can't bring back a ship that is already destroyed. So one has to press it in time, and that is the skill.
- When something stands there now, it takes the closest free place, like the Teleporter. When there is none, nothing happens and nothing is used up.
- Whatever holds on to the ship (a Leech, a claw of the Kraken) lets go.

**How it plays:** fire everything, take the hit that everybody else would have to dodge, and take it back. Two Echo cannons then fire from two places at once. **Its weakness:** little hull and no armor for a ship with a large gun, and for 45 seconds after that nothing helps.

### The mounts

Places from the middle of the ship, for both scenes. The picture is 210 × 330. They start at 1, because 0 is the large mount that has to be opened on other ships.

| `MountId` | Size | Place | Points to |
|---|---|---|---|
| 1 | Large | (0, 27) | Front |
| 2, 3 | Medium | (∓81, 27) | Front |
| 4, 5 | Small | (0, -104), (0, -60) | Front |
| 6, 7 | Small | (∓43, 114) | Back |

**Inside:** `ShipData.TurnsBack`, and `SpecialName` for the help. The host keeps the last four seconds of every Relic, 10 times a second, and sends the jump like the one of the Teleporter. The button on phones says CLOAK now and needs a word of its own.

---

## 6. Build order

Each step can be played alone. After each one `dotnet build Space.csproj`, a few fights, and the numbers from `python tools/read_runs.py`.

1. **The curves and the busier enemies** (part 1). Only numbers. Done when stops 1 to 12 are the same as before, and stops 13 to 36 follow the table.
2. **Echo weapons.** Done when an echo hits the same on host and client, and all augments that fit do something sensible.
3. **Tick, Pendulum and Sundial,** with their squads and the fight. Done when bots and a player can tell the echo from the real one.
4. **Hourglass, Escapement and Midnight.** Done when Midnight can be won alone and with four, and isn't won by ignoring the afterimages.
5. **The Relic.** Done when going back works on host, client, controller, phone and in split screen.
6. **Clues instead of the forty-one,** with the logbook, the ending, the unlocks and the translations. Done when nothing mentions the forty-one any more, and an old save still opens.

Until step 6 the weapons and the ship can be found by everybody, so that they can be tried.

**Old and new builds can't play together after step 2,** because the old one doesn't know the new items and enemies. So `config/version` has to go up then, and that needs your yes.

---

## 7. What became different

**Decided by the user:** the 31% at the end are fine. Clues open the weapons and the ship. The stories about the forty-one are gone. And the clues slowly show that the precursors were time travellers, and at the very end that **they were yourself from the future**. So the texts of the clues and of the last ending are different from those above: see `Clues.cs`, `Endings.cs` and [STORY.md](../story/STORY.md).

- **Midnight is much faster,** because elite fights in the logs only last 11 to 50 seconds. A lamp lights up every 2.5 seconds, and every second one leaves afterimages. After the twelfth there are 2 seconds of silence, and then a finale of 3 seconds. It has 950 hull and 380 armor, and one to three attacks for each lamp, for one to four players.
- **The echo of the Pendulum** comes after 4.5 seconds and not after 3, so that both beams never burn at once.
- **There is no `EchoCycle`.** The guns of the Caretakers are `EchoGun`s, like the Echo weapons, and what they leave behind is an `Echo`.
- **The Relic** never loses anything by going back: hull, armor and shield are at least what they are now.
- **The outline of the Relic** is drawn by `TrailOutline`, only for its own player, with a dial for the time until it is ready.
- **Whoever finds nothing new** at a site gets 10% hull instead, also when others in the party still find a clue.
