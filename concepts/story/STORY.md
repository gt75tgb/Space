# Daybreak: the new story

**Built in version 0.9.0.** It replaces the story of the silent core ([EVENTS.md](../events/EVENTS.md)). The texts of the game are in the files below, so change them there first. The numbers of the events are first guesses.

| Part | Where |
|---|---|
| The opening, and the line on the map | `Opening.cs` |
| The endings, and the lines after a run | `Endings.cs`, with the pictures in `EndingPicture.cs` |
| Sectors | `Sectors.cs` |
| NG+ | `RunRules.Levels` |
| Events | `data/EventDatabase.tres` |
| Bosses | `BossLine` in `data/EncounterDatabase.tres` |
| The forty-one, the enemies, the factions | `LostShips.cs`, `EnemyBook.cs`, `Factions.cs` |

1. [The story](#the-story)
2. [What really happened](#what-really-happened)
3. [Where it is in the game](#where-it-is-in-the-game)
4. [The opening](#the-opening)
5. [When a run ends](#when-a-run-ends)
6. [The endings](#the-endings)
7. [Events of the story](#events-of-the-story)
8. [Events of everyday life](#events-of-everyday-life)
9. [The logbook](#the-logbook)
10. [Decided](#decided)

---

## The story

For three hundred years the **Meridian Accord** has been a federation of two peoples: humans, who build and forget, and **lithoids**, living stone that keeps every sound forever. The lithoids were its warriors. Its capital was **Meridian**, a city that could fly, with ninety million people on board.

For sixty of those years it has been at war. The **Skarn** are insectoids, billions of them, who all sing one song, and the song is about war. They don't hate anybody. They have no word for peace.

The Accord could have held them. But its council put everything into one secret machine at the black hole **Ananke**: **Daybreak**, which can turn back time, and would undo the war before it began. **The Loom**, eleven million mirrors around the black hole, was built to feed it. The shipyards stood still. At the front the lithoids asked for help, and the answer was always the same: *soon*.

In the end only one part was missing. The **Keystone** can't be built, only found, and so the **Longsight** expedition flew out past the last star of the rim to look for it. That is you. After eleven years, on day 4,018, you come home with the Keystone in your hold. You are nine days late. The front has broken, Meridian has fallen, and the galaxy belongs to the Skarn.

But they don't know what they have won. For them the Loom is a power plant, and the ring in the middle of it a broken heater. So you fly in: through the worlds of the humans, through the worlds of the lithoids, who now fight for the other side, and at last through the nests of the Skarn, until Ananke fills the sky.

And you do it. The Keystone slides in, Daybreak fires, the universe holds its breath, and a gate opens in front of you. It is day 4,018. *Welcome home.*

### Names

| Name | What it is |
|---|---|
| Meridian Accord | The federation of humans and lithoids. The humans built, the lithoids fought |
| Meridian | Its capital, a city that can fly |
| Longsight | The expedition of the players, away for eleven years |
| The Keystone | What it was looking for: the last part of Daybreak. Small, gray, and always a bit warm |
| The Skarn, the Choir | The insectoids, and the song that makes them one mind. It is about war |
| The Queen | The first voice of the Choir |
| The Unsung | Skarn who have lost the song. They still fight, but for pay, and they have names now |
| Tuned | A lithoid that was beaten, and then sung to until nothing else was left in it. It fights for the Skarn |
| The Kept | Worlds and fleets that have given up, and are left alone for as long as they are quiet |
| Ananke, the Loom, Daybreak | The black hole, the mirrors around it, the time machine |
| Slow Rain | The lithoid that has grown into Gate Eleven. Lithoids are named after the first sound that they kept |

---

## What really happened

No text says all of this. New texts must fit to it.

- **Why was the war lost?** Because of Daybreak. The Accord gave up its fleets for a machine that was nearly finished. What was meant to undo the war is the reason why it was lost.
- **What do the Skarn know?** Nothing about the machine, and they never find out. They are at war because that is what they are.
- **Why always day 4,018?** Daybreak was made to reach the first day of the war. But it can only throw a ship back to a moment when the Keystone was awake, and that woke up when it came through Gate Eleven. The engineers couldn't know that, because they never had one. So you are nine days late, and you always will be.
- **Why also after a defeat?** The Keystone never lets go. Whoever dies on the way wakes up at the gate as well.
- **Who remembers?** Humans don't, except in dreams. Lithoids do, because stone keeps every sound. That is why Slow Rain knows you. The logbook lies next to the Keystone, so it is the only thing that comes back whole.
- **Why does it get harder?** Not every morning closes behind you. Some of them leave wrecks, and the Skarn find them: ships that nobody has lost, with guns that nobody has built yet. They don't ask where those come from. They learn from them.
- **What a voice can do:** a ship can't go back further than the Keystone, but a voice weighs nothing. With all the light of the Loom, nine seconds of sound reach the evening before Meridian fell. **The warning that saved every refugee comes from you.** You know the words because the refugees have told you.
- **The name in the Morning Debt:** her light and yours are the same light. On a morning that nobody remembers, you came on board and scratched your name into her wall, to see if anything stays. It did.
- **How it is won:** nine seconds are enough for the warning and the name of one ship. Forty-one ships stayed behind so that the others could get away. Every time, you can call one of them home.

The galaxy is saved, but one ship at a time. So the story has an end, and there is still a reason for the next run.

---

## Where it is in the game

| In the game | In the story |
|---|---|
| Sector 1 | **The human worlds.** Beaten, but not empty: pirates, traders, refugees, and fleets that have given up |
| Sector 2 | **The stone front.** The worlds of the lithoids, who were the warriors of the Accord. Most of them are tuned now |
| Sector 3, stops 1 to 6 | **The nests.** The Skarn themselves, below a crimson sky and dying suns |
| Sector 3, stops 7 to 12 | **The Loom,** with Ananke behind everything |
| The Vanguard | The fortress of the humans that ran out of shells, and opened the gate |
| The Flagship | The Home Fleet's pride, which gave up so that its families may live |
| The Hive | A Skarn machine that eats its way through lithoid worlds |
| The Kraken | An old animal between the stars that comes when something big dies |
| Capital ship | **It is the capital.** The Queen has dragged Meridian to Ananke and made it her throne |
| The Ring | Daybreak. The Skarn think that it is a heater, and have put a gun into it |
| NG+ | The Skarn learn from your own wrecks |
| The Nemesis | The hunter that collects those wrecks |
| The Bad copy | One of you, from a morning that didn't close |
| "A friend" in a fight | Also one of you, but a nicer one. Nobody says it |
| The wreck in every run | One of the forty-one ships that stayed behind |
| XP for the Skarn | XP for **the Unsung**, because the Skarn themselves are the enemy now |

### Lines for the sectors and bosses

| | Line |
|---|---|
| The stone front | *They held it for sixty years. Now they hold it for somebody else.* |
| The nests | *Nobody from the Accord has ever been here and come back.* |
| The Loom | *Eleven million mirrors, and all of them look at you.* |
| The Vanguard | It opened the gate for them |
| The Flagship | Three wings, one voice |
| The Hive | Two heads, one dream |
| The Kraken | It has been fed for sixty years |
| Capital ship | Ninety million people lived here |
| The Ring | It opens every nine seconds |

### Lines for NG+

| | Rule | Line |
|---|---|---|
| 1 | More enemies | *They have found one of your wrecks. They send more.* |
| 2 | Stronger enemies | *Their armor is new. It looks a bit like yours.* |
| 3 | Stronger elites | *The best of them have trained against your guns.* |
| 4 | Less help | *The stations are tired, and can't say why.* |
| 5 | Stronger bosses | *Something very big has practiced.* |
| 6 | More twists | *This day has been used so often that it tears.* |
| 7 | Heavier weapons | *They fire your own shells at you, only bigger.* |
| 8 | The worst come early | *This time they don't wait for you.* |
| 9 | Hard times | *Your ships come home older than they left.* |
| 10 | The end of the line | *Somebody has put all the wrecks into one row, and counted them.* |

---

## The opening

Three pages over the map of the first run, like the pages of an ending. Every player sees them once, and the logbook has them again. Pictures: `HomePicture`, `FallenPicture`, `LoomPicture`.

> **Day 4,018.** Eleven years ago you flew out past the last star of the rim, to find the one thing that the Accord couldn't build. Now it lies in your hold. It is small and gray, and always a bit warm.
>
> You are bringing home the end of the war.

> Gate Eleven lets you through, and every channel is empty. The war ended nine days ago.
>
> The Skarn have broken the front, and Meridian has fallen in one night. It was a city that could fly, and ninety million people lived in it. Every world from here to the core belongs to the Skarn now.

> But they don't know what they have won. Far behind their nests, at the black hole Ananke, hangs the Loom, and in the middle of it waits Daybreak, a machine that can turn back time. Only one part of it is missing. You have it.
>
> "Then we go and put it in," somebody says on the radio. It is strange. You could have sworn that you had heard that before.

Every run starts with one line on the map: *Day 4,018. "Welcome home, Longsight."*

---

## When a run ends

**Lost.** One of these, by chance:

- *The last thing you see is fire. The first thing you see is a gate. Day 4,018.*
- *Somebody is still calling your name when it is morning again.*
- *It is still warm, and it doesn't let go. It never does.*
- *You wake up with your hand on a switch that you haven't reached yet.*
- *Somewhere a Skarn finds a wreck that nobody has lost.*
- *"Welcome home, Longsight," says the gate, very softly.*

**Won:** *Daybreak fires. For nine seconds there is no time at all. Then it is day 4,018.*

---

## The endings

### 1. The city that could fly

After the Capital ship. Pictures: `WreckPicture`, `QueenPicture`, `GatePicture`.

> When the fires are out, you fly along the wreck. Below the black shell of the Skarn there are windows. Behind the windows there are streets, and a tram that still waits at its stop.
>
> It was never a warship. You have found Meridian.

> The Queen lies where the council used to sit. She is dying, and it doesn't seem to bother her.
>
> "We have won," she says, with all of her voices at once. "Every world, and every star. You are nine days late. What is left that you could take from us?"
>
> You look past her, at the mirrors. "Nine days," somebody says.

> The Keystone slides in as if it knew the way. Eleven million mirrors turn, and all the light of Ananke falls on a single point. You give Daybreak one date: the first day of the war.
>
> The universe holds its breath. In front of you a gate opens, and a voice as deep as a quarry says: "Welcome home, Longsight. You are nine days late."

### 2. Soon

After the Ring. Pictures: `EyePicture`, `LetterPicture`, `CountPicture`.

> The Eye goes out, and behind it lies Daybreak. The Skarn have put a gun into it, and hung their eggs around it, because it is warm there. On the door somebody from the Accord has written HEATING, so that nobody would ever ask.
>
> Nobody ever did.

> Between the plans lie letters from the front. "We need ships." "We need shells." "We are still here." There are four thousand of them, all from the lithoids, and all of them have the same stamp: SOON.
>
> So this is what the war was lost for.

> The place for the Keystone should be new. But it is worn smooth, like a step that many people have walked on. In the wall next to it there are scratches, in rows of five. You know the hand. It is yours.
>
> For a while nobody says anything. Then you put the Keystone in, make one more scratch, and turn the key. This time it has to be worth it.

### 3. Nine seconds

After both bosses of NG+10. Pictures: `LoomPicture`, `VoicePicture`, `GatePicture`. The ship is the wreck that was found in this run, and `Progress.CalledShip` remembers it for the logbook.

> This time there is nobody left who could stop you, and so for once you have time to think.
>
> A ship can't go back further than the day on which the Keystone woke up. The engineers didn't know that, because they never had one. That is why you are always late. But a voice weighs nothing. A voice could get there in time.

> The Loom has light for nine seconds. You take the microphone, and notice that you know the words already. Every refugee knows them.
>
> "Leave the city. Take the children first. Don't wait for us, we are going to be late." There is time for one name, and you have read it on a wreck. "***Quiet Harbor***, turn around. You don't have to stay."

> Day 4,018. The city has fallen, and forty-one ships stayed behind to hold the door.
>
> "Welcome home," says Slow Rain, and then nothing for a long time. "Something is different. There is one ship more at the gate than there was in the song."
>
> So that is how it is done, you think. One at a time. And you turn your ship around.

When no wreck was found: *There is time for one name, and you don't have one. So you say: "All of you. Please."* The last page then says: *"Something is different. Somebody out there is humming."*

---

## Events of the story

They work alone and in any order, also in the very first run, because there never was a first time. Every event has one choice that needs gear and one that everybody can take, as in [GEAR.md](../events/GEAR.md). Credits are for each player.

| ID | Event | The question |
|---|---|---|
| 16 | [Welcome home](#16-welcome-home) | What do you want to be told the next time? |
| 17 | [First the names](#17-first-the-names) | What if the enemy mourns better than you do? |
| 18 | [The stone that forgot](#18-the-stone-that-forgot) | Do you shoot at somebody who can't help it? |
| 19 | [The voice between the rocks](#19-the-voice-between-the-rocks) (new words) | Fight now, or risk a harder fight? |
| 20 | [Nine seconds](#20-nine-seconds) | Who saved these people? |
| 21 | [The last evening of Meridian](#21-the-last-evening-of-meridian) | Can you listen to the end? |
| 22 | [The quiet world](#22-the-quiet-world) | Is peace worth it when nobody may sing? |
| 23 | [A morning that didn't close](#23-a-morning-that-didnt-close) | Do you trust your own handwriting? |
| 24 | [The loose mirror](#24-the-loose-mirror) | What do you do with a cup full of light? |

### 16. Welcome home

Picture: `Jump_gate`

> "Welcome home, Longsight," says Gate Eleven, in a voice as deep as a quarry. Slow Rain is a lithoid, and has grown into this gate for two hundred years.
>
> "You are nine days late. You are always nine days late." It is quiet for a moment, and small stones fall. "Forgive me. Stone keeps every sound, and some of mine haven't been made yet."

| Choice | What it does | Result |
|---|---|---|
| Take the next jump (skip a row) | `SkipsRow` | *The gate throws you across eleven light years. The last thing that you hear is the voice, counting. It doesn't start at one.* |
| Ask what that means | Page 2 | |
| Leave | | *"Safe flight," says Slow Rain. "I will say it again."* |

> "I remember how you come home, as you remember a song. Sometimes you are four ships, and sometimes only one. Once you were burning.
>
> Every time you fly to the Loom. Every time a light comes out of it, and then it is this morning again. Flesh forgets that. We can't."
>
> It sounds nearly shy now. "What should I tell you the next time?"

| Choice | What it does | Result |
|---|---|---|
| "What is waiting for us" (you know the boss, and it starts damaged) | `BossPlans` | *"It is very big, and it turns slowly. It is hurt on one side. That was you," says Slow Rain. "It will be you."* |
| "Nothing. Let us rest" (repairs 20% hull) | `HullPercent` 20 | *For a whole night nobody says anything. The drones of the gate close every hole in your ships. They don't have to look for them.* |
| "To leave the door open" (25% of all ammo, someone may help you) | `AmmoPercent` -25, `Friend` | *You feed the gate until it hums. When you are already far away, it lights up a second time, and lets out a ship that looks a lot like one of yours.* |
| Hold this morning with your anchor (get an item) | Needs the Anchor. `GivesItem`, `ItemLevel` 1 | *For nine seconds nothing moves in the whole system, except for one small crate that falls out of tomorrow. Your name is on it.* |

### 17. First the names

Picture: `Wreck_large`

> Eleven ships of the Skarn float around a wreck. Your guns are already turning when somebody speaks to you, slowly, in your own language. "We are the Unsung. We can't hear the Queen any more. Please don't shoot. We are reading.
>
> First the names, then the metal. In the song nobody had one. Now we do, and we think that names are the best thing you have ever made."

| Choice | What it does | Result |
|---|---|---|
| Wait with them | Page 2 | |
| Ask why they left the song | Page 3 | |
| Cut something off while they are busy (get an item) | `GivesItem`, `Grudge` | *You are quick, and nobody stops you. But eleven ships turn their lights on you. They only ask for your names, and write them down very carefully.* |
| Leave | | *You fly on with your lights low. It seems right.* |

Page 2:

> The wreck is the Morning Debt. She left Meridian nine days ago, and she is forty years old. The light of Daybreak has touched her, and her crew has lived a whole life in nine days. The last of them was born on board.
>
> After each name all the ships blink once. Then the reader stops. "There is one more," she says. "Scratched in from the inside, by another hand." She reads it twice.
>
> It is the name of one of your ships.

| Choice | What it does | Result |
|---|---|---|
| Let her read it aloud (20 less maximum hull, item +2) | `MaxHull` -20, `GivesItem`, `ItemLevel` 2 | *Every ship blinks once, for you. By their law you are dead now, so they take a plate from each of your hulls. And by their law nobody may let the dead leave with empty hands.* |
| Have it scratched out (100 credits each, repairs 5% hull at 3 stops) | `Credits` -100, `Mechanic` | *It takes her an hour. Then she sends a young welder along with you. "To make sure that it stays out," she says. Skarn can't smile, but you don't think that she would.* |
| Show her your bulkheads (item +2) | Needs Emergency bulkheads. `GivesItem`, `ItemLevel` 2 | *She puts a claw on the metal. "Made to die once and fly on," she says. "Then the name is right, and it isn't a debt." She gives you what is meant for the dead, and takes nothing.* |
| Say nothing and fly on | | *Behind you the cutters light up, all at once. Nobody has read the last name. You think about ships that keep flying.* |

Page 3:

> "In the song there is no word for peace. We know that, because we have looked for it.
>
> Then the war was over. We had won, and nobody told us what comes after that. The others went on singing. They have begun to look at each other, to see who is the strongest.
>
> Some of us only stopped to listen, and couldn't find the way back in. Now we are eleven ships, and would like to know what one does in the evening."

| Choice | What it does | Result |
|---|---|---|
| Wait with them until the names are read | Page 2 | |
| Trade with them (everything 20% cheaper) | `MarketPrices` 0.8 | *They have never sold anything before. They ask you what a price is, and like the idea a lot.* |
| Tell them, and fly on | | *"One eats something," you say. "And then one sits for a while." They thank you, and write it down.* |

### 18. The stone that forgot

Picture: `Asteroid_large`

> A lithoid as big as a cathedral blocks the way, and it sings. It isn't its own song. The Skarn have sung to it for a year, until there was no room for anything else in the stone. They call that tuning.
>
> It held the front for sixty years, and now it holds it for the other side. On its shoulder there are the hands of children, in four colors, from the city that it used to guard.

| Choice | What it does | Result |
|---|---|---|
| Fire first (a fight, 100 credits each) | `FightChance` 1, `Credits` 100 | *You tell yourselves that it doesn't feel anything. All around you the rocks begin to sing.* (`FightResult`) |
| Remind it (repairs 15% hull, someone may help) (40%: it goes wrong) | `HullPercent` 15, `Friend`, `FailChance` 0.4 | *You play it the signal for the end of the watch. The song stumbles. "Is somebody taking over?" asks a voice that hasn't spoken for a year. "Yes," you say. "We are."* |
| Break the song with a wave (repairs 15% hull, someone may help you) | Needs Shield wave or Power wave. `HullPercent` 15, `Friend`, never goes wrong | *The wave goes through the stone like a hand through water. Then it is quiet, and somebody very old begins to cry. With lithoids that takes a while, so you stay.* |
| Fly around it | | *You go around it, very slowly. In the evening somebody on board hums the tune, and stops when you look.* |

**When it goes wrong:** a normal fight. *You play it the signal for the end of the watch. It listens to the end. Then it sings the signal back to you, in the voice of the Queen.*

### 19. The voice between the rocks

Only the text changes, the choices stay. Picture: `Asteroid_large`

> A weak voice calls for help from between the rocks. It gives the name of a ship of the Home Fleet, and says that the air is running out.
>
> You are nearly there when you notice that it takes a breath at the same places every time. It is a recording, and it is nine days old. Pirates have found it, and learned what it is good for.
>
> All around you engines start.

### 20. Nine seconds

The most important one, because it is the other half of the third ending. Picture: `Transport`

> A transport drifts without lights. It was made for two hundred people, and there are nine hundred on board. They lived in Meridian, and they are alive because they had already left.
>
> "There was a message," says the pilot. "In the evening, on every channel, nine seconds long. Somebody told us to go, and to take the children first. Most people thought it was a joke."

| Choice | What it does | Result |
|---|---|---|
| Ask to hear it | Page 2 | |
| Bring them to the gate (100 credits each, 50%: a fight) | `Credits` 100, `FightChance` 0.5, `FightId` 11 | *Nothing happens on the way. Nine hundred people look out of the windows all the time, to make sure of it.* In a fight: *The hunters have been waiting for somebody to move. Stay close to the transport.* |
| Let your fighters bring them (150 credits each) | Needs a Fighter hangar or Fighter deck. `Credits` 150 | *Your fighters fly so close that the children can wave to the pilots. All of the pilots wave back.* |
| Leave | | *"Is the fleet coming?" asks the pilot. You look at your screens. You are the fleet.* |

Page 2:

> The recording is full of noise. "Leave the city. Take the children first. Don't wait for us, we are going to be late." Then the name of a ship, and then nothing.
>
> The pilot plays it again. It is the voice of somebody who is very tired, and who has said this many times. On your bridge nobody moves.
>
> It is one of you.

| Choice | What it does | Result |
|---|---|---|
| Tell them (get an item) | `GivesItem` | *Nobody laughs. Then nine hundred people who have lost everything start to look for something that they can give you.* |
| Learn it by heart (10 more maximum hull) | `MaxHull` 10 | *You play it every evening. The crew sleeps better when it is on, and nobody wants to say why.* |
| Say nothing | | *"Safe flight," you say, and the pilot looks up. "Say that again," says the pilot. But you are already gone.* |

### 21. The last evening of Meridian

Picture: `Broken_satellite`

> A relay of the Accord still sends the last thing that it got: the evening news from Meridian, nine days ago.
>
> "The mirrors are set to spring until the weekend. And the council asks you to ignore the message of last night. The front is safe, it says, and help for the lithoids is coming soon." Behind her, in the window of the studio, the sky gets dark from the edges.

| Choice | What it does | Result |
|---|---|---|
| Listen to the end | Page 2 | |
| Take the relay apart (150 credits each) | `Credits` 150 | *It stops in the middle of a word. You have 150 credits each, and you have ended the last evening of Meridian.* |
| Tow it to the refugees (100 credits each, someone may help you) | Needs a Tug drive or Titan drive. `Credits` 100, `Friend` | *They put it in the middle of the camp. For one hour every evening it is spring in Meridian, and nobody has to say anything.* |
| Leave | | *You turn down the sound, but you don't turn it off.* |

Page 2:

> Then she hears it, too. It is far away, and it has thousands of voices. "That is beautiful," she says, and looks at the window for a long time.
>
> She puts her papers away and takes the microphone in her hand. "If somebody finds this: the yards are on the second moon. The guns in there were promised to the front, and nobody has ever sent them. Take them. Take all of them."
>
> Behind her somebody closes a door that has no lock.

| Choice | What it does | Result |
|---|---|---|
| Go to the yards (item +1, 40%: a fight) | `GivesItem`, `ItemLevel` 1, `FightChance` 0.4 | *They are where she said, in rows, and still in their paper. You sign for them. You sign with her name.* In a fight: *They are where she said. So are the Skarn.* |
| Send it on all channels (someone may help you) | `Friend` | *In the morning it runs on every radio of the rim. At noon a ship joins you on the channel, and says only: "Where are we going?"* |
| Turn it off | | *You wait until the end of the program. Then you turn it off, as one does.* |

### 22. The quiet world

Picture: `Station_hub`

> A green world with all of its lights on. The Skarn attack whatever sounds like an army, and so this world has given up everything that makes a sound. No engines, no music, no radio. Two billion people walk on tiptoe.
>
> "Please," whispers the governor. "You are so loud. Take what you want and go, before they hear you."

| Choice | What it does | Result |
|---|---|---|
| Take what they offer (200 credits each) | `Credits` 200 | *They put the crates down on blankets, so that nothing makes a sound. Children look at you through the windows, with their hands over their mouths.* |
| Play the hymn of the Accord, very loudly (a fight, someone may help you) | `FightChance` 1, `Friend` | *For one minute two billion people hear the hymn. Then they sing it. Then the Skarn come, and down there nobody is quiet any more.* (`FightResult`) |
| Land without a sound (200 credits each, repairs 10% hull) | Needs a Feather drive or Reflex drive. `Credits` 200, `HullPercent` 10 | *You come down like snow. For one night their best people work on your ships, in socks. In the morning somebody has written "come back" on the hull, very small.* |
| Leave | | *You turn off your engines and drift past. It takes nine hours. Nobody down there sleeps, and neither do you.* |

### 23. A morning that didn't close

Picture: `Wreck_small`

> The wreck has your colors and your guns. It also has your scratches, even the one from this morning. By the dust on it, it has been here for years.
>
> There is nobody on the bridge, but the seat is set to your height. The log lies open. The last page has the date of today.

| Choice | What it does | Result |
|---|---|---|
| Read the log | Page 2 | |
| Take your guns back (get an item) | `GivesItem` | *They fit. Of course they fit. You are done in half of the usual time, because every screw has already been loosened once.* |
| Ask her small guns (you know the boss, and it starts damaged) | Needs Fire at will. `BossPlans` | *They are still loaded, and they still aim by themselves. You turn on the power, and all of them point at the same place in the sky. They are shaking.* |
| Leave | | *You fly past. Nobody says that it looked like you, and everybody is glad that nobody says it.* |

Page 2:

> **Day 4,018.** We went left at the two moons. Don't go left.
>
> **Day 4,018.** They have guns like ours now. Nobody knows where they got them.
>
> **Day 4,018.** I have asked everybody what they remember of the expedition. Nobody remembers leaving. All of us remember coming home. We are very good at coming home.

| Choice | What it does | Result |
|---|---|---|
| Don't go left (skip a row) | `SkipsRow` | *You go right at the two moons. Nobody is there. It is the best day that you have had for years.* |
| Write something below it (repairs 20% hull) | `HullPercent` 20 | *"Day 4,018," you write. "We have found you. Keep going." You close the book, and open it again, because you are like that. Below it somebody has written: "You too."* |
| Close it | | *You put it back exactly as it was. You know where it has to lie.* |

### 24. The loose mirror

Picture: `Beacon`

> One of the eleven million mirrors of the Loom has come loose. It is as wide as a moon and thinner than a hair, and it still holds the light of Ananke, like a cup that is full to the brim.
>
> In the middle of it stands a small house. "Careful," says a voice. "I have been balancing this since the Skarn came, and I haven't spilled any."

| Choice | What it does | Result |
|---|---|---|
| Drink from it (15% faster fire, lose 20% hull) | `FireRatePercent` 15, `HullPercent` -20 | *It burns the paint off your ships, and for the rest of the day nobody has a shadow. But your guns are awake now.* |
| Turn it by one degree (you know the boss, and it starts damaged) | `BossPlans` | *The light needs an hour to get there. Then, far away, something very big begins to burn on one side.* |
| Take her along (repairs 5% hull at 3 stops) | `Mechanic` | *She locks the house and hides the key below a stone. "It has to go back one day," she says. "Somebody should be there who knows how."* |
| Fill your cannon with it (15% faster fire) | Needs a Sun cannon or Nova cannon. `FireRatePercent` 15 | *It takes all of it, without a drop beside. "It has always wanted to do that," she says, and doesn't say who.* |
| Leave | | *"Don't slam the door," says the voice.* |

---

## Events of everyday life

The war is lost, but everybody still has to eat. The old events 0 to 15 stay as they are, with their pirates, freighters, smugglers and lifeboats. These five are new.

### 25. The honest pirates

Picture: `Gunship`

> Pirates have stopped a convoy of refugees. You come in with loaded guns, and find a long table, a big pot of soup, and a captain with an apron.
>
> "We rob the rich," says the captain. "There aren't any left. Nobody is more surprised than we are."

| Choice | What it does | Result |
|---|---|---|
| Put something into the pot (100 credits each, someone may help you) | `Credits` -100, `Friend` | *The captain counts it twice, out of habit, and gives you a receipt. It is the first one the captain has ever written, and it is very nice.* |
| Eat with them (repairs 10% hull) | `HullPercent` 10 | *It is mostly cabbage. While you eat, somebody repairs your ships without asking. And without taking anything, as you notice later, after you have counted everything.* |
| Take back what they have stolen (250 credits each, and a fight) | `Credits` 250, `FightChance` 1 | *The captain takes off the apron and folds it. "And I had thought it was going to be a nice day."* (`FightResult`) |
| Light the stove with plasma (repairs 15% hull, someone may help you) | Needs a Plasma caster or Plasma spitter. `HullPercent` 15, `Friend` | *The soup is ready after two seconds, and so is the table. Everybody says that it has never been so hot. The captain wants to know if you are looking for work.* |
| Leave | | *They wave with their spoons.* |

### 26. Forty thousand snow globes

Picture: `Freighter`

> A freighter calls you, but not for help. It only wants to sell something. "Forty thousand snow globes with the skyline of Meridian. They were ordered before it fell, and nobody has paid.
>
> Now I don't know," says the captain. "Either they are garbage, or they are the last ones."

| Choice | What it does | Result |
|---|---|---|
| Buy one for every bridge (50 credits each, 10 more maximum hull) | `Credits` -50, `MaxHull` 10 | *When the engines are at full power, it snows on the city. Nobody would ever say it, but since then everybody flies a bit more carefully.* |
| Sell a crate (win 150 credits each, or lose 100) | `Credits` 150, `FailChance` 0.4 | *They are gone in an hour. Everybody looks for their own window. You have made 150 credits each, and you don't talk about it much.* When it goes wrong, `Credits` -100: *Nobody wants to look at them yet. You can keep them, in case it gets better.* |
| Put all of them into your magazine (200 credits each) | Needs the Extradimensional magazine. `Credits` 200 | *A museum pays 200 credits to each of you. Days later there is still one in there, and in it, it is snowing.* |
| Leave | | *"Think about it!" calls the captain. "They also play music!"* |

### 27. Customs post twelve

Picture: `Station_hub`

> The Accord is gone, but customs post twelve is open. "Anything to declare?" asks the officer. The uniform is ironed. The form has eleven pages.
>
> Behind you there is already a queue: two traders, and a pirate who is looking at the floor.

| Choice | What it does | Result |
|---|---|---|
| Fill it out (200 credits each, or a fine of 100) | `Credits` 200, `FailChance` 0.3 | *It takes four hours. On page eleven it says that expeditions get their pay when they come home, for all eleven years. The officer counts it twice.* When it goes wrong, `Credits` -100: *You have forgotten the rocks. "Eleven years of rocks," says the officer, and gets another form.* |
| Tell the officer that the Accord is gone (repairs 10% hull) | `HullPercent` 10 | *"I know," says the officer. "But when I close, it is really over." You get your stamp. It is perfectly straight. Your ships are repaired, because that is on page nine.* |
| Drive through (someone will remember it) | `Grudge` | *Nobody shoots. In the mirror you see how the officer writes something down, and how the pirate shakes his head at you.* |
| Let your small guns fill it out (200 credits each) | Needs Fire at will. `Credits` 200 | *They aim by themselves, and it turns out that they can also spell. Nine minutes. The officer has never seen such a clean form, and has it framed.* |
| Say that you will come back later | | *"We are open until 18:00," says the officer.* |

### 28. Lot nineteen

Picture: `Crate`

> An auction in an old fuel tank. Lot nineteen is a crate from Meridian, sealed, and nobody knows what is in it.
>
> A pirate with golden teeth wants it, and so does one of the Unsung, who has never owned anything and is very excited. The third one only wanted to ask for the way, and is now at 90 credits.

| Choice | What it does | Result |
|---|---|---|
| Bid 150 credits each (get an item) | `Credits` -150, `GivesItem` | *Sold! The pirate says a word that your translator doesn't know. The Unsung asks you to tell them later what was in it.* |
| Bid 300 credits each (item +2) | `Credits` -300, `GivesItem`, `ItemLevel` 2 | *The tank goes quiet. The auctioneer remembers that there is a second crate, a better one, which was only forgotten by accident.* |
| Bid for the Unsung (100 credits each, someone may help you) | `Credits` -100, `Friend` | *They hold the crate like something that could wake up. They don't open it. "It is mine," they say, again and again, in all the ways that one can say it.* |
| Take the crate and use the afterburner (get an item, someone will remember it) | Needs the Afterburner. `GivesItem`, `Grudge` | *Going once, going twice, gone.* |
| Leave | | *You hear the hammer behind you. Then you hear somebody ask what one does with a crate, and where the exit is.* |

### 29. The wedding

Picture: `Transport`

> Two freighters fly side by side, with a garland between them. A human and a lithoid are getting married.
>
> "It was planned for Meridian," says one of the mothers. "We thought about calling it off. Then we thought: certainly not." She looks at your guns. "We were going to have fireworks, too."

| Choice | What it does | Result |
|---|---|---|
| Fire a salute (15% of all ammo, repairs 15% hull) | `AmmoPercent` -15, `HullPercent` 15 | *Eleven shots, one for every year. "I will keep that," says the lithoid. The human cries, because for a lithoid that is the whole vow.* |
| Give them something (100 credits each, someone may help you) | `Credits` -100, `Friend` | *You get cake, and a slice of something gray for later. It is very heavy. "Family," says the lithoid, and is proud.* |
| Keep watch outside (200 credits each, 50%: a fight) | `Credits` 200, `FightChance` 0.5 | *Nobody comes, except for an uncle who is late.* In a fight: *Not everybody out here was invited. Inside they turn up the music.* |
| Fireworks (repairs 15% hull, someone may help you) | Needs a Flak gun or Light flak cannon. `HullPercent` 15, `Friend` | *You have never fired at nothing before. Red, gold, and once by accident a heart. For a minute there is no war in this system.* |
| Leave | | *You fly past quietly. Somebody throws rice at you, and it freezes on the way.* |

---

## The logbook

**Text above the forty-one:** *The night that Meridian fell, forty-one ships stayed behind so that the others could get away. A piece of one of them drifts through every run. Whoever knows her name can call her.*

**Factions**

| | Name | Text |
|---|---|---|
| `Faction.Meridian` | Meridian Accord | Humans and lithoids. You are what is left of their fleet |
| `Faction.Skarn` | The Unsung | Skarn who have lost the song. They still fight, but for pay |

### The forty-one

These 19 change. The other 22 fit as they are, some of them even better than before (Second Opinion, Honest Mistake, Distant Drum, Mother of Pearl).

| Ship | New story |
|---|---|
| Morning Debt | The light of Daybreak has touched her. She was lost nine days ago, and she is forty years old. |
| Long Patience | The ship of the admiral. Her last order was to hold until the last transport is away, and the one before it was to save some coffee. |
| First Lantern | She flew ahead of the transports, so that they could see where they were going. Her lamp still turns when something comes close. |
| Quiet Harbor | A hospital ship with four hundred beds. She left the city three times, with nine hundred on board. The fourth time she was empty. |
| Winter Orchard | There were apple trees in her cargo hold. She gave their place to children, and only took the seeds. |
| Loud Neighbor | She carried the biggest radio ever built. She turned it to full power, so that the Skarn would follow her and nobody else. |
| Blue Hour | Her clocks stopped nine seconds before the attack began. Nobody can say how she knew. |
| Good Company | She had a band on board. On the last tape they play until the end. The lithoids in the crew have kept it, so it still comes out of the walls. |
| Empty Pocket | The crew had sold everything to be allowed on board. Then they gave their places away, and stayed. |
| Next of Kin | She carried the letters of those who stayed behind. All of them were delivered. She had gone back for more. |
| Third Winter | She had enough food for three years. When she was found after nine days, all of it was eaten. |
| Open Question | Full of professors who had built Daybreak. The last log has forty answers, and all of them are crossed out. |
| Common Ground | Half of her crew were Unsung. Nobody at home was told. They held the door for longer than anybody else. |
| Fair Warning | She was the first to believe the nine seconds. She repeated them on every channel, until she had no voice left. |
| Plain Speaking | The recorder still works. It says: "They aren't angry. They are happy." |
| Safe Bet | Two of her crew had bet on the day when you would come home. The money is still under a cup. |
| Loose Thread | There is a rope tied to her, very long and cut at the end. It leads toward the Loom. |
| Better Weather | Every day somebody wrote the weather into her log. On the last page it says: singing. |
| Late Arrival | She came an hour after the battle, and found nobody. She could have left. She waited for you. |

### Enemies

These 21 change, and all others stay. The pirates and raiders are still what they were, only the war is new to them.

| Enemy | New line |
|---|---|
| Cutter | The Unsung cut wrecks with these. A few of their pilots don't like to wait for the wreck. |
| Thief | Takes one crate, and has never fired a gun. In the camps of the refugees they name children after the first one. |
| Gunship | Accord police, until nine days ago. The badge below the paint still answers to its number. |
| Cruiser | Built by the Accord to end the war. Then the money was needed for something else, so it was sold. |
| Shard | A splinter of somebody. It repeats one note of the song, as loudly as it can. |
| Flint | They were the scouts of the Accord. It still flies its old patrol, only for the other side. |
| Obelisk | Two shots, then a pause, so that the others could run. There are no others any more. |
| Basalt | Cut one open and you find rings, like in a tree. The last one is black. |
| Monolith | It stood in front of a human city for sixty years, and nobody got past it. It thinks that it still does. |
| Geode | If you hold an ear against it, you hear names. It still calls its pilots home every evening. |
| Sickle | It flies ahead of the Choir and makes room for it. Where it has been, it is very quiet. |
| Spindle | It spins its beam out of the light of Ananke. This close to the Loom it never has to stop. |
| The Vanguard | It was built to keep the Skarn out. When the shells ran out and nobody sent more, it opened the gate. |
| The Flagship | Three captains gave up, so that their families may live. None of them has asked since then if they do. |
| The Hive | It eats its way through the worlds of the lithoids. One of its heads is always a second late. |
| The Kraken | It lives between the stars, and comes when something big dies. It has never had so much to eat as in this war. |
| Capital ship | Below the black shell there are windows. |
| The Ring | The Skarn think that it is a heater. They have put a gun into it, and their eggs next to it. |
| The Colossus | It led the armies of the Accord for sixty years and never lost a battle. It asked for help until the end. |
| The Nemesis | It collects wrecks that nobody has lost. All of them have your colors, and it knows every one by heart. |
| The Bad copy | One of your mornings didn't close behind you. It flies like you, it has your guns, and it wants to go home, too. |

---

## Decided

- **The Skarn are warlike by nature.** They won because the Accord spent everything on Daybreak, and they know nothing about it.
- **The way through the galaxy:** human worlds, lithoid worlds, Skarn.
- **No mark in the logbook** for ships that were called home, at least not now.
- **The sky of sector 3** is crimson, and in the second half of the sector Ananke is behind every fight.
