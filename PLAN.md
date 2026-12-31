# Plan

## Rules of use

1. This file only has these rules, **IDEAS** and **APPROVED DEVELOPMENT**. No history, test results or lists of what is built.
2. **Never build an idea.** Anybody may add one, but only the user approves. Asking for something to be built is an approval, talking about it or liking it is not. When unsure, ask.
3. When the user approves an idea, move it to APPROVED DEVELOPMENT and add "Done when ...". Work from top to bottom, unless the user says otherwise.
4. When something is built and tested, delete it here. What others have to know about it goes into [CLAUDE.md](CLAUDE.md), and how enemies behave into [ENEMIES.md](ENEMIES.md). What the user turns down is deleted too.
5. An entry has two lines at most. A longer plan gets a file of its own in `concepts/` and a link.
6. Read this file again right before changing it, because other sessions change it too. Only touch the entries that your task is about, and never write the whole file from memory.

[concepts/PLAN_old.md](concepts/PLAN_old.md) is the long plan from before 23 December 2026. It is only for looking things up, and nothing in it is approved.

## APPROVED DEVELOPMENT

**Augments** (branch `augmentations`, described in [AUGMENTS.md](concepts/augments/AUGMENTS.md))

- **Playtest:** play a few runs and read them with `python tools/read_runs.py`. Done when the numbers are changed and the user says that it is fun

**Controller support** (planned in [CONTROLLER.md](concepts/controller/CONTROLLER.md))

- **Test with a real controller:** all but phones is built and tested with made-up buttons. Try menus, a run, rumble, tooltips and the names of the buttons.
  Done when the user says that it feels good

**Split screen** (planned in [SPLITSCREEN.md](concepts/splitscreen/SPLITSCREEN.md))

- **Test with real controllers:** all is built and tested with made-up ones. Try two and more from the sofa: size of letters, sound, rumble,
  pulling a plug. Done when the user says that it feels good

**Invasion** (branch `pvp-mode`, planned in [INVASION.md](concepts/invasion/INVASION.md))

- **Playtest with friends:** all is built and tested with made-up players. Play one against one to three, then read it with `python tools/read_runs.py --mode invasion`.
  Done when flown enemies are worth their price and the user says that it is fun

## IDEAS

**Playing together**

- **Several players on one ship:** one flies and uses utility items, the others have weapon slots. Planned in steps in [SHARED_SHIP.md](concepts/crew/SHARED_SHIP.md), first in split screen, with five questions for the user at the end
- **Rent a server for codes:** try the [relay server](relay%20server/README.md) on this PC with one friend first, then rent one (UpCloud or No Ack) and write its address into `RelayClient.DefaultServer`
- **Epic, and later Steam:** codes with their servers instead of ours, if the game is sold. Planned in the old plan under "joining friends without opening a port"
- **Snapshots, craft and input without `UnreliableOrdered`:** only needed for Epic and Steam
- **Lobby:** always show and copy the internet address, not only after its button has opened the port

**Balance**

- **Weapons against bosses:** in the logs up to 30 December the Laser does 13 to 30 damage per second against The Vanguard, and Gatling gun, Mass driver and Burst emitter 52 to 79. Compare all weapons, then change those
- **Drone swarm as the first fight:** 5 of 12 were lost, all with fewer than two small guns besides the Point defense turrets. Make it easier there, or let it come later
- **Playtest first:** play a few runs and read them with `python tools/read_runs.py`. What to look at is in the old plan under "To try with a real mouse, keyboard and ears"

**Enemies and fights**

- **Arena:** fights made only for it, a round arena with a crowd of The Skarn, rewards that only exist there, and one arena a day with the same seed for everybody
- **More arena layouts**

**Items and upgrades**

- **Combos between players:** for example, slowed enemies take more kinetic damage
- **Ricochet:** a shot that jumps to another enemy for half damage, instead of Stopping power
- **Upgrades for shields and engines, and more upgrades in a run.** The user doesn't want to think about these yet
- **Only if it is still a problem:** more range for short weapons, two different medium weapons in the first shop, and Flak that is better against missiles
- **Reward screen:** the popup about an item there too

**Factions**

- More levels with new weapons and ships to start in, events and elites of both factions, and a new unlock that is always offered once in the next run

**Technical**

- **Try an exported build** on this PC with two copies, and later on two real PCs
