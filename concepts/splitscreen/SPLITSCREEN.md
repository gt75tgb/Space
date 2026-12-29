# Split screen

Plan from 28 December 2026, for version 0.9.4 and Godot 4.7.1. **Built on 28 December 2026.** How it works now is in the section Split screen of [CLAUDE.md](../../CLAUDE.md). The rest of this file is the plan from before, and says why.

**Goal:** two to four players on one PC, each with a ship, a part of the screen and a controller, or one of them with mouse and keys. A whole run, from the lobby to the last screen. Friends can still join over IP.

## What the user decided

1. Up to four players.
2. More likely from a sofa, so pages have to be readable.
3. Everybody has a controller. Mouse and keys are only for playing without split screen, for now.
4. No network in split screen, for now. So step 6 and friends over IP in the steps before weren't built.

## What became different from the plan

- **Two players are always side by side, also on the pages.** They aren't one above the other, but high and narrow, with tabs (`SheetView.TallLayouts`). So nobody has to look for their part when the page changes.
- **Three and four** have the normal pages in half the size. That is the weak point on a sofa, and only a bigger screen helps.
- **A menu of its own** ("Split screen") instead of places in the normal lobby, because there is no network.
- **No cursors in the menus.** The user wanted it like on a console: a frame around what is chosen, and the stick goes from one to the next.
- **`SeatPad` instead of `SeatInput`,** and `Seats` is a static class, not an autoload.
- **Faster than expected:** a boss fight at 1920 × 1080 takes about 7 ms for each picture with four players and 4 ms with two (debug build, on the PC of the user). For that the bars, hatching and stars are drawn in fewer steps, which also helps with one player (7 to 2.3 ms).

**Not tested:** real controllers, several sounds at once by ear, rumble, reading it from a sofa, and an exported build.

## The idea

Today one copy of the game is one player. This plan puts a **seat** in between: a person in front of this PC, with a player ID, a device and a part of the screen.

1. **There is still only one fight.** The same ships and enemies are drawn once for every seat, each time with another camera. So everybody sees the same moment, nothing is late, and nothing is worked out twice.
2. **For the host, a seat is a normal player.** Difficulty, rewards, votes, markets and saves already work for up to four of them. The seats have the IDs 1 to 4, and those who join over IP have big random ones as today.
3. **Every seat has a cursor of its own,** so menus work as they are, only smaller.

With only one seat everything stays as it is now: no extra pictures, no new cursor. That also goes for phones.

**Why not the easier ways:**

| Other way | Why not |
|---|---|
| Every further player is a guest inside of the same game, with a connection to it | Hardly any code would change. But guests see everything at least 0.1 s late (`Run.InterpolationDelay`) and their input is late too, right next to somebody without that. And every ship and bullet exists once more for each player |
| Several copies of the game next to each other | The same, and they fight over the mouse cursor, the sound and the saved files |
| One camera for all | The arenas are too big for it, and everybody would have to stay together |

## What it looks like

**In a fight,** sizes for a screen with 1920 × 1080:

```
 2 players            3 players            4 players
┌───────┬───────┐    ┌───────┬───────┐    ┌───────┬───────┐
│       │       │    │   1   │   2   │    │   1   │   2   │
│   1   │   2   │    ├───────┴───────┤    ├───────┼───────┤
│       │       │    │       3       │    │   3   │   4   │
└───────┴───────┘    └───────────────┘    └───────┴───────┘
 960 × 1080 each      960 × 540, 1920 × 540    960 × 540 each
```

For two, side by side is better than one above the other: ships turn in all directions, and a part that is nearly square shows about the same way ahead in each of them. Letters and the bar with the weapons have about two thirds of their normal size there.

**On the other pages:**

| Page | How |
|---|---|
| Loadout, market, reward, package, "Your ship" | Everybody has their own, at the same time |
| Map, event, story, end of the run | Later once and big, for all (step 5). Until then everybody has their own |
| Main menu, options | Only one, as today |

**The biggest weakness:** pages are made for 1152 × 648 and nothing scrolls, so in a part of 960 × 540 all letters are **half as big** as today. That is fine at a desk and hard to read from a sofa. For two players there is a way out: put the pages one above the other (1920 × 540 each) and arrange them like on phones (`SheetView`). By my numbers they are then about 30% bigger than without that. For three and four there is none, only a bigger screen.

## How somebody joins

- The main menu gets a third button, **"On this PC"**. It opens the lobby without an address and without a port, with four places: "Press A to join".
- The first one is whoever opened it. Every other controller that presses A gets the next place, a color and a name ("Player 2"), which can be changed. The names are kept for the next time.
- The normal multiplayer lobby has the same places for the host, as long as there is room. Seats and friends together are four at the most.
- B in the lobby gives the place back.
- **When a controller is gone** in a run, its ship stays where it is, and its part says "Press a button on a controller". Any controller that has no seat takes over then.
- **Whoever wants to stop** picks "Leave" in the menu. That is the same as a lost connection: the ship is kept, and they can come back between two fights.
- A saved run gives the ships back by name, as it does now (`RunState.Rejoin`).

**XP, unlocks and the logbook** belong to the PC, so they are written down once, for the first seat. The others don't pick a faction.

## What was tried

In an empty Godot project, with made-up input and two views. Not in the game, and not with real controllers.

| Question | Result |
|---|---|
| Two cameras on one world | Works |
| Something that only one of them shows | Works (`VisibilityLayer`), for aim lines and the sky |
| Glow in both, and the right colors | Works, when each view has an environment of its own |
| Hover, clicks, tooltips and open lists in both at the same time, without a real mouse | Works |
| Dragging in both at the same time | Works, but **not with `SubViewportContainer`**: there both lose what they drag, and hover and clicks don't work either. The views have to be plain pictures (`TextureRect`) |
| Both press a button at the same moment | The first click is lost, because the second one takes the focus away. Without focus on the buttons both count |

**Not known yet:** how fast it is with real fights (step 2 measures it), how the sounds of several places mix, and how it feels.

## New parts

| File | What it does |
|---|---|
| `Seat` | One person: player ID, name, color, device, and their loadout before a run (now in `LobbyManager`) |
| `Seats` (autoload) | All of them: who joins and leaves, how the screen is shared, and which seat something belongs to |
| `SeatView` | A part of the screen: the picture, its camera, its pages and its cursor |
| `SeatInput` | What this person does: what `FightInput` and `Gamepad` know for one person today |
| `FightView` | Taken out of `Run`: everything that belongs to one player and not to the fight |

**What has to change:**

| Today | Then |
|---|---|
| `Run` is the fight and also what one player sees of it: camera, zoom, active weapon, links, cruise, bars, help | `Run` keeps the fight, and every seat has a `FightView`. This is the biggest part of the work |
| `Multiplayer.GetUniqueId()` means "me", in about 40 lines of 16 files | `Seats.IdOf(this)`: the seat whose view this page is in |
| The host asks who has sent a request (`GetRemoteSenderId`, about 40 places) | One place answers that. For a seat on this PC it is that seat, and nothing is sent |
| `Gamepad` has one device and presses keys for the whole game | It gives every button to the seat of that controller |
| `PadCursor` moves the real mouse | With several seats it has a drawn cursor in the color of its player and gives the clicks to its view. Alone it stays as it is |
| `CameraShake`, `Pointer`, `HurtOverlay`, rumble and the warnings about the own ship exist once | Once for each seat |
| The sky, names of ships and dots of wings follow the one camera | A sky for each view. The own name and bars are hidden in the own view and seen by the others |

## Steps

Each one can be played by itself. After step 2 we know if it is worth going on.

### 1. Take apart (nothing new to see)

- `FightView` out of `Run`, and `Seat` with one seat. "Me" and "who asks" go through `Seats`.

**Done when** everything is as before: mouse and keys, a controller, `--touch`, and a fight with a guest who has the build from before.

### 2. Two in a fight

- `SeatView` with its camera and bars, `SeatInput`, two controllers, or one and the mouse. Started with `-- --seats=2`, with a ready loadout and without menus for the second one.
- Measure it with 1, 2 and 4 views in a big fight and against the Capital ship. If it is too slow, the first things to go are the glow and lights of small shots.

**Done when** two people can win a fight, it runs with 60 pictures per second with four views on your PC, and you say that it is fun. **If not, stop here.** Step 1 is still useful for several players on one ship.

### 3. Every page in its own part

- The cursor of each seat, and the loadout, market, rewards, packages, map, events and "Your ship" in every part. Popups and the menu open only in the part of whoever opened them, and the fight goes on behind them as today.
- With several seats, no button may take the focus.
- `--pad-check` for every part.

**Done when** two players can play a whole sector and an arena up to wave 5 without touching the mouse.

### 4. Joining and leaving

- The button in the main menu, the places in the lobby, names, a controller that is gone, "Leave" and coming back, and saved runs.

**Done when** all of that works for two, three and four, and also together with a friend over IP who has the build from before.

### 5. Big pages

- Map, events, story and the end of a run once for all, on the whole screen. There is one cursor, and it has the color of whoever moved it last. A click counts for that player, so everybody votes with their own controller.
- For two players, the other pages one above the other in the arrangement of phones, if the letters are too small otherwise.
- Texts name the buttons of the seat they are for. A page for all names both the key and the button when somebody plays with a mouse.

**Done when** you can read everything from where you sit.

### 6. Several seats join somebody else, only if wanted

- Until here the PC with several seats has to be the host, or play without a connection. To join another host, every request has to say which player it is from. That changes what is sent, so **old and new builds couldn't play together, and `config/version` would have to go up.**

## Traps

- **`Run` has to stay where it is in the tree.** Godot matches messages by path, so the views are next to the world and never around it.
- **The views need a layer of their own (`CanvasLayer`).** Otherwise they are a part of the world that they show, and Godot reports errors in every frame.
- **The window itself must not draw the world too,** or every fight is drawn once more than needed.
- **Whatever asks for "the" camera or "the" screen** (`GetViewport`, `GetCamera2D`, about 40 places) is right for pages, but not for things in the arena. Those have to be made for each view, or not ask.
- **A request that is sent later** (after a timer or an animation) doesn't know any more who clicked. In debug builds it has to report an error when it isn't clear.
- **`RpcId` to a seat goes nowhere,** because it has no connection. The host calls it directly.
- **The host waits for everybody** at three places (loaded, ready to fight, votes). All seats have to answer there, or the run never goes on.
- **`GetTree().ChangeSceneToFile` and `ReloadCurrentScene`** change the page for everybody. The loadout uses the second one when the ship is changed.
- **How full the party is** only counts connections today (`NetworkManager._admitted`), so seats have to be added.
- **The same warning twice:** two seats close to each other would both hear it.

## How to test

- An assistant can test with made-up controllers and pictures of each part, in both looks. For more than one seat that needs made-up device numbers.
- You need two real controllers for how it feels, sound, rumble and how big the letters are.
- Always once more with one seat, and with `--touch`.

## Left out

- Phones.
- Two people with a mouse. Windows only has one cursor.
- Own settings for every seat (help with aiming, swapped sticks, other buttons). At first those of the PC count for all. Swapped sticks would be the first to add.
- Parts that melt into one when the ships are close to each other.
- XP and unlocks for guests.
- **Several players on one ship** ([SHARED_SHIP.md](../crew/SHARED_SHIP.md)) is a plan of its own, but goes well with this: two on one ship could share one big view, so nothing would be small. It needs the seats from here.

## Questions for the user (answered, see above)

1. **Two or up to four?** I would build it for four, because it is hardly more work, but only make sure that two is comfortable to read.
2. **From where do you play?** From a sofa the pages one above the other are needed (step 5), and then I would do that before joining and leaving (step 4). At a desk they may not be.
3. **Mouse and keys for one of them?** I would allow it, because then one controller is enough for two.
4. **Is it enough that the PC with several seats is the host?** I would say yes, and leave step 6 out until somebody misses it.
