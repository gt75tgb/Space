# Events with a longer story

**Old.** Since version 0.9.0 the story is [Daybreak](../story/STORY.md). The events 16 to 18 here are not in the game any more, and 19 has other words. This file is only for looking things up.

**Built.** They are the events 16 to 19 in `data/EventDatabase.tres`. The texts of the game are there, and some choices are worded shorter than here. The numbers are first guesses.

The older events have one to three sentences. The first three here have two or three pages each, and whoever doesn't want to read can decide on the first page.

## What they have in common

All of them are about the same day, and none of them explains it alone:

> Forty years ago the core went silent. Forty-one ships of the Accord flew in to find out why. None came back.

- **The keeper** still waits for them.
- **The Skarn** find the first one that came out again.
- **The listening post** has heard what happened to them.
- **The voice between the rocks** is the call for help of one of them.

Each one works alone and in any order. All of this story is new. It uses the Accord, the Skarn, the core and the lithoids, and the nine seconds from "A silent signal".

## What really happened

No event says this. The three endings (`Endings`) do, each a part of it, and new texts must fit to it:

- The core has a gate, older than the Accord. Something there **hears and counts** whatever arrives, and does to others what it has heard. It was never angry. It opens once every nine seconds, because one ship was always missing.
- The admiral saw that they couldn't go home or make it stop. The order was to hold the core, so that nobody else goes in. Forty ships were welded together: **the Capital ship**.
- **The Ring** is that gate. For those who are inside of it, it is still the same morning.
- The forty-first ship is the **Morning Debt**. Somebody who beats both (NG+10) sends her back, with one more name scratched in from the inside. That is why the Skarn find her forty years later, with nobody on board, and why the reader of the names finds their own.

The names of all forty-one are in `LostShips`, two lines for each.

## In short

| | Event | The question | Picture |
|---|---|---|---|
| 1 | [The keeper of the gate](#1-the-keeper-of-the-gate) | Do you tell somebody that they have waited for nothing? | `Jump_gate` |
| 2 | [The reading of the names](#2-the-reading-of-the-names) | What do you do when your own name is on the list of the dead? | `Wreck_large` |
| 3 | [The listening post](#3-the-listening-post) | What do you teach something that only knows one sound? | `Cracked_rock` |
| 4 | [The voice between the rocks](#4-the-voice-between-the-rocks) | Fight now, or risk a harder fight? | `Asteroid_large` |

---

## 1. The keeper of the gate

### Page 1

> A jump gate turns slowly in the dark, and all of its lamps are lit. That shouldn't be possible. The Accord gave up this line forty years ago and took the crews home.
>
> One of them stayed. "Ship at the outer mark, this is Gate Eleven," says a very old voice. "You are not on my list. But nobody on my list has come for a while, so you may have their turn."

| Choice | What it does | Result |
|---|---|---|
| Take the turn (skip a row) | `SkipsRow` | *The gate throws you far ahead. Behind you the lamps go out, one after the other. Only then do you understand that there was one jump left in it, and whom it was for.* |
| Ask about the list | Page 2 | |
| Leave | | *"Safe flight," says the voice. "I will be here."* |

### Page 2

> "Forty-one ships," says the keeper. "They went in when the core fell silent. Their admiral stood right here and said: hold the gate until we are back. So I hold it.
>
> When the Accord cut the power, I took the heating apart and saved enough for one jump. Every evening I read the names aloud, so that I don't forget who it is for."
>
> It is quiet for a moment. "You come from out there. Have you seen any of them?"
>
> You have flown past many wrecks. Some of them had the old colors.

| Choice | What it does | Result |
|---|---|---|
| Tell the truth (get an item) | `GivesItem` | *The keeper reads the names one last time, and puts out a lamp after each. "Then somebody should use what is in the store," says the voice. "They won't need it. Thank you. Nobody else has ever told me."* |
| Say that they are on their way (repairs 20% hull) | `HullPercent` 20 | *"I knew it!" The keeper sends out every repair drone that still flies. Friends of the fleet don't pay here. As you leave, you hear the names again, and this time the voice is singing them.* |
| Charge the gate with your ammo (25% of all ammo, skip a row, and someone may help you) | `AmmoPercent` -25, `SkipsRow`, `Friend` | *Now there are two jumps in it. "One for you," says the keeper, "and one for whoever still comes." You are already far away when the gate lights up a second time.* |

**What comes later:** the `Friend` that is in the game is a damaged patrol ship, which jumps into a later fight and says "We are damaged, but we can still fight!" Here that means one of the forty-one came home after all. Nobody tells the players, and it needs nothing new.

---

## 2. The reading of the names

### Page 1

> Eleven ships of the Skarn float around a wreck, with their engines off. Nobody is cutting. There is enough metal here to feed a clan for a year, and nobody touches it.
>
> "First the names, then the metal," says a voice on the open channel. "That is the law. A ship that is cut without its names keeps flying, and looks for a new crew. Wait with us, or fly on. But keep your cutters cold."

| Choice | What it does | Result |
|---|---|---|
| Wait with them | Page 2 | |
| Cut something off while they are busy (get an item) | `GivesItem`, `Grudge` | *You are quick, and nobody stops you. But the channel goes quiet, and eleven ships turn their lights on you. They don't follow. They only ask for your names, and write them down.* |
| Leave | | *You fly on with your lights low. It seems right.* |

### Page 2

> An old woman reads from a strip of hull. The wreck is the Morning Debt, one of forty-one that flew into the core. It is the only one that ever came out again, forty years late and with nobody on board.
>
> After each of its sixty names, all the ships blink once. It takes a long time. Children of the Skarn learn these words before they learn to weld.
>
> Then she stops, and turns the metal around. "There is one more," she says. "Scratched in from the inside, by another hand." She reads it twice. It is the name of one of your ships.

| Choice | What it does | Result |
|---|---|---|
| Let her read it aloud (20 less maximum hull, item +2) | `MaxHull` -20, `GivesItem`, `ItemLevel` 2 | *Every ship blinks once, for you. By their law you are dead now, so they take a plate from each of your hulls. And by their law nobody may let the dead leave with empty hands.* |
| Pay to have it scratched out (100 credits each, repairs 5% hull at 3 stops) | `Credits` -100, `Mechanic` | *It takes her an hour, and she does it very carefully. Then she sends a young welder along with you. "To make sure that it stays out," she says. She isn't smiling.* |
| Say nothing and fly on | | *Behind you the cutters light up, all at once. Nobody read the last name. You think about the law, and about ships that keep flying.* |

---

## 3. The listening post

### Page 1

> A research post of the Accord sits in a hollow rock. The lights are on and the door is open, but nobody answers. Inside everything is tidy: the cups are washed, the beds are made, and eleven suits hang on eleven hooks, each with a name on it.
>
> On the table lies a crystal as big as a fist. It is warm, and it ticks, once every nine seconds. Next to it somebody has left the logbook open.

| Choice | What it does | Result |
|---|---|---|
| Read the log | Page 2 | |
| Sell the crystal (200 credits each) | `Credits` 200 | *A collector pays 200 credits to each of you. A week later he tries to give it back. By then you are far away.* |
| Leave | | *You close the door behind you. It seems polite.* |

### Page 2

> **Day 4.** It isn't a mineral. It grows around sounds, and keeps them. We played it a hammer, and now it hammers.
>
> **Day 37.** There are older things in it. Engines, forty-one of them. Voices. And then a moment in which all of them stop.
>
> **Day 58.** Nine seconds after that, something else begins. We have played it slower and faster, and backward. Anouk says that it is counting. I think that it is breathing.

| Choice | What it does | Result |
|---|---|---|
| Turn to the last page | Page 3 | |
| Close the book and take supplies (30% of all ammo) | `AmmoPercent` 30 | *You take what is in the store and don't look at the table again. On the way out you notice that you are walking in step with it.* |

### Page 3

> **Day 90.** The ships of stone are not a fleet. They grew around the noise of that day, and now they do to everybody what was done to those forty-one. It is the only thing they have ever heard.
>
> So we are going out there to play them something else. Without suits, because it only listens to what is warm.
>
> The crystal on the table is the first one that we have taught. If you take it, please don't let it hear a gun.

| Choice | What it does | Result |
|---|---|---|
| Build it into your guns (20% faster fire, 20 less maximum hull) | `FireRatePercent` 20, `MaxHull` -20 | *It learns the rhythm within an hour, and then it is faster than you. Once, between two shots, you hear a voice asking you to stop.* |
| Let it grow into your hulls (20 more maximum hull, lose 20% hull) | `MaxHull` 20, `HullPercent` -20 | *The plates creak all night. In the morning the old cracks are gone, and something in the walls is humming. It takes you a while to notice that it is one of your songs.* |
| Listen to what else is out there (you know the boss, and it starts damaged) (40%: it goes wrong) | `BossPlans`, `FailChance` 0.4 | *Behind the engines there is something very big and very slow. It knocks when it turns, always in the same place. Now you know what waits for you, and where it is broken.* |
| Leave it where it is | | *You read the names on the eleven suits aloud and turn off the light. The ticking stops for a moment, as if it was listening.* |

**When it goes wrong:** a normal fight (`FightChance` 1, `FightId` -1), with the text *You listen for too long. When you look up, the ticking comes from outside, and it has engines.*

---

## 4. The voice between the rocks

An ambush, with one page. It also belongs to that day: the bait is a call for help from one of the forty-one.

> A weak voice calls for help from between the rocks. It gives the name of a ship of the Accord, and says that the air is running out.
>
> You are nearly there when you notice that it takes a breath at the same places every time. It is a recording, and it is forty years old. Somebody has found it and learned what it is good for.
>
> All around you engines start.

| Choice | What it does |
|---|---|
| Stop and fight | The fight "Asteroid ambush" |
| Try to escape | 30%: away without a fight. 70%: the same fight with 20% more threat (`FightThreat` 1.2) |

The 20% are threat, so it is sometimes a stronger enemy instead of one more. On paper that was 16 to 31% more enemies.

---

## Still open

1. **Does the leader read faster than the others?** They turn the page for everybody, and nothing makes them wait.
2. **How strong is 20% faster fire?** The Rogue AI core gives 15% for 15 maximum hull. Somebody who finds both has 35%.
