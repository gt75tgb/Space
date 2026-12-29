# Controller support

Plan from 27 December 2026, for version 0.9.4 and Godot 4.7.1. Approved on the same day. Steps 1 to 5 are built, and only tested with made-up buttons. Step 6 waits until the user says so.

**Goal:** a whole run on a PC with only a controller, from the main menu to the last screen, with any common one (Xbox, PlayStation, Switch Pro and others that Godot knows). Mouse, keys and touch work as before, and you can change between them at any time.

## The idea

Only two things are new, and nearly no screen has to know about them:

1. **In a fight** the controller presses the same actions as the keys ("fire", "utility_1"), and the right stick makes the aim point. The rest of the fight only sees a normal `ShipInput`.
2. **Everywhere else** it moves the mouse cursor. The D-pad jumps from button to button, the left stick moves it freely, and A clicks.

**Why a cursor, and not the focus of Godot:** most cards, slots and tabs have their focus turned off, `CardButton` and `SlotButton` have no picture for it, and screens build their lists again after every purchase, which loses the focus. Hover, tooltips, "Your ship" with its lines, and the right click in the lobby all need a mouse too. With focus, every screen would need its own work, and every new screen again. With a cursor, new screens work by themselves.

Nothing about the network or saves changes: `ShipInput` stays the same, so old and new builds can play together and `config/version` stays.

## Buttons

Names are those of an Xbox controller. All but the sticks and Start can be changed.

| In a fight | | With LB held | |
|---|---|---|---|
| Left stick | Fly: up is forward, sideways turns | | |
| Right stick | Aim, further out is further away | Right stick | Look toward the aim |
| RT | Fire | | |
| LT | Hold: small weapons at the aim | | |
| RB | Next weapon. Held for 1.5 seconds: link the big guns, or only one again | RB | Previous weapon |
| A, X, B, Y | Utility items 1 to 4 | A | Utility item 5 |
| D-pad up | Mark something | D-pad up | Zoom in |
| | | D-pad down | Zoom out |
| D-pad right | Orders for your wings | | |
| D-pad left | Pick a wing | | |
| Left stick pressed | Keep flying, again to stop | | |
| Right stick pressed | What only this ship can do | | |
| Back / Start | Show the buttons / menu | | |

| In menus | |
|---|---|
| D-pad | To the next button in that direction |
| Left stick | Moves the cursor freely |
| A | Click. Held with the stick: drag |
| X | Right click |
| B | Back: closes what is open, or presses "Back" |
| Start | Menu |

## New parts

| File | What it does |
|---|---|
| `Gamepad` (autoload) | The only file that reads the controller: which one, dead zones, rumble. Turns buttons into actions |
| `PadBindings` | Which button does what, also with LB held. Saved apart from the keys |
| `PadCursor`, `PadTargets` | Menus: jumping, moving, clicking, and what can be clicked right now |
| `StickAim` | From a direction to a point: help with aiming, and leading the target. Taken out of `TouchControls`, which already has it for its second stick, so that both share it |
| `PadSigns` | Names and signs of the buttons, for each kind of controller |
| `PadKeyboard` | Letters to pick, for text fields |

`FightInput` gets `Device` (Keys, Pad or Touch: what was used last) and an event for when it changes. `IsTouch` stays what it is, because it decides how screens are arranged.

## Steps

Each one could be played by itself. What became different from the plan:

- The buttons have names ("Cross", "D-pad up") and no drawn signs.
- What is pressed is decided when it goes down. So letting go of LB first doesn't change it.
- A mouse has to move about 10 pixels before it is used again, because a table shakes.
- A ship without a big gun aims 620 px away, for its small weapons and for orders.
- X deletes the last letter while typing, and closing the letters without "Done" gives the old text back.

### 1. Menus (built)

Tested with made-up events. Not tested yet: a real controller, and tooltips. How it works is in [CLAUDE.md](../../CLAUDE.md) under "Controller", and what the plan was:

- `Gamepad` with the device that was used last, and `PadCursor`.
- **Try this first, because the plan depends on it:** in a real window, `Input.WarpMouse` and a made-up click have to do everything that a mouse does: hover, tooltip, click, drag. Without a real mouse in the window Godot ignores hover and left clicks (tested on 27 December), so the cursor really has to be moved there.
- Jumping looks at all visible buttons, sliders and text fields, and takes the closest one in that direction. Disabled ones only count when they have a tooltip. It doesn't look behind a popup: a layer with something that fills the screen and stops the mouse hides all layers below.
- A new screen puts the cursor on its `MainButton`, and a popup on its first button. When a popup closes, the cursor goes back to where it was. A does nothing for the first 0.25 seconds, so that nobody skips a screen by accident.
- Two special cases: an open list (`OptionButton`) gets up, down and accept as actions, because its lines aren't buttons. On a slider, left and right change the value.

**Done when** every button of every screen can be reached with the D-pad. A debug argument, `-- --pad-check`, jumps around on the open screen and writes down what it never reached.

### 2. Fights (built)

- `FightInput.Thrust`, `Turn`, `IsPressed` and `GetAim` also ask the controller, the same way they ask `TouchControls` now.
- `StickAim`: letting go of the stick keeps the direction. It has its own "Help with aiming", with 7° to start with, like on phones.
- The red dot of `Pointer` is drawn in the arena at the aim, and the real cursor is hidden.
- `Run.GetLook` and `HoverInfo` still ask for the mouse directly. They have to ask `FightInput`.
- While the boss is shown (`ShowsBoss`), A skips and isn't a utility item.

**Done when** a run in the arena up to wave 5 and a normal sector work without touching mouse or keys.

### 3. Texts (built)

- `KeyBindings.GetName` and `GetShortName` give the names of the buttons while a controller is used, so the help, the `ItemBar`, the news and the cards follow by themselves. Changing the device refreshes texts like changing the language does (`RefreshTexts`).
- `FightInput.Adapt` gets words for "the mouse" in all four languages. "Click" can stay, because there is a cursor.
- `FirstFightGuide` gets its own lines for flying and aiming.

**Done when** no text names a key while a controller is used, in both looks and all languages.

### 4. Options (built)

- A tab "Controller": buttons with "Press a button...", swapping and going back to normal like for keys, and also help with aiming, dead zone, rumble and swapped sticks.
- Rumble for the own big guns, big blasts and hits on the own hull, from the places that already call `CameraShake`. It has its own switch.

### 5. Typing (built)

- `PadKeyboard` opens when A is pressed on a text field. There are four: the name on two pages, the address or code, and the address of the server.

### 6. Phones, only if wanted

- The controls on the screen disappear while a controller is used. Android can't move a mouse, so `PadCursor` needs another way there. MOBILE_PLAN.md names a controller as the way out if aiming by touch isn't fun.

## Traps

- **A stick is pressed again with every small move** (tested). With sticks in the input map, "press twice to keep flying" would start by itself. So no stick or button of a controller goes into `project.godot`: `Gamepad` sends an action once when something is pressed and once when it is let go.
- **Godot already uses the D-pad and left stick** for its focus (`ui_left` and so on). Those have to be removed at the start, or two things move at once.
- **Every open copy of the game hears the controller,** also in the background. Set `Input.IgnoreJoypadOnUnfocusedApplication`, or testing with two copies doesn't work. The cursor must never be moved while the window isn't in front.
- **Moving the cursor looks like a real mouse.** Only a movement that `PadCursor` didn't make may change the device back.
- **B must not open the menu** when there is nothing to close. `PauseMenu` opens with `ui_cancel` now, so it needs to know that it was B.
- **"Keep flying" has to end when the stick is pushed.** For keys, the next press does that.
- **An open list gets all events of the controller** instead of the game, because it is a window of its own. `Gamepad` listens to those too.
- **Other devices** (wheels, flight sticks, sticks that drift): only what Godot knows as a controller counts, and only after a button or a clear push.

## How to test

- An assistant has no controller, but can send made-up button and stick events, and take pictures of every screen in both looks. How it feels, rumble and the names on a real controller need the user.
- By hand: pull the plug in a fight, change between mouse and controller in the middle of a fight, and two copies on one PC.

## Left out

- Two players on one PC. Built later, see [SPLITSCREEN.md](../splitscreen/SPLITSCREEN.md).
- Aiming by tilting the controller, and lights on it.
- A ship that turns by itself to where the left stick points. It would make flying easier, but flying backward is a big part of the game and would need a button of its own.

## Questions for the user

There was no answer yet, so the first choice of each is built.

1. **Flying:** like on phones (up is forward, sideways turns), or should the ship turn to where the stick points?
2. **Help with aiming:** on at the start, or off?
3. **Phones:** leave step 6 out for now, or build it too?
4. **Which controller do you have?** Its names and signs are made and tested first. Without an answer it is Xbox.
