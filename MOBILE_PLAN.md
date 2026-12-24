# Android plan

Written on 24 December 2026 for version 0.8.5 and Godot 4.7.1. Nothing here is built or approved yet: the rules at the top of [PLAN.md](PLAN.md) count here too.

## In short

- **It can work, without a second version of the game.** The code already compiles for Android's .NET 9 (tried on a copy, no errors). Rules, fights, saves and network messages can stay as they are, so PC and phone can play together.
- **Four things have to change at the core:** one call that probably crashes the game on its first page, how a fight is controlled, what happens when the phone puts the game to sleep, and which pictures are loaded.
- **The most work is the size of everything on a phone.** On a 10.9" tablet the menus are big enough today. On a phone, buttons and text are about half as big as they should be.
- **The biggest unknown is speed.** Nobody has run the game on a phone yet. So the first goal is a rough build on a real phone, before any work on controls and screens.

**Best order:** rough build → speed → controls → sleep and back button → tablets are done → screens for phones → store.

## Decisions for you

| Question | Recommendation |
|---|---|
| Phones or only tablets? | Tablets first, because they need no new screens. Then decide about phones |
| Can a phone host? | Yes, it has to for playing alone. With friends, show a warning that the PC should host |
| Where does it come out? | An APK for friends first. Google Play only when the game is ready for strangers |
| Which style is normal there? | Classic, until the Workshop pictures have a smaller version |
| Rent the relay server? | Needed before phones play over mobile data, see below |
| Name of the package, such as `com.yourname.space` | Yours to pick. It can never change after the first release on Google Play |

## What has to change at the core

### 1. The start page probably crashes the game

`UI.cs` calls `NetworkManager.FindPublicAddress` as soon as the page opens. That uses the `HttpClient` of .NET with https, and Godot warns that .NET's encryption crashes games on Android.

- On Android, use Godot's `HttpRequest` there. Keep `HttpClient` on PCs, because of the antivirus problem in the comment.
- It is the only https call in the game. `RelayClient` uses plain TCP, which should work.
- `GetLocalAddresses` looks for a gateway, and Android may not tell apps about it. Then the lobby shows no address. If so, use Godot's `IP.GetLocalAddresses` there.

### 2. Every touch would fire

Godot turns the first finger into a left mouse button, and that is `fire`. So touching anything in a fight would shoot, and move the aim to that place. A second finger isn't turned into anything, so normal buttons don't work while a thumb is on a stick.

- In a fight, read the fingers directly (`InputEventScreenTouch`, `InputEventScreenDrag`), each with its own number.
- Take the mouse buttons out of `fire`, `wing_order` and `ping` on touch screens.
- Leave the menus as they are: there the first finger as a mouse is just right.
- Put "where does the player aim" and "what is pressed" into one new class (`FightInput`), with one version for the mouse and one for touch. Today `Run`, `AimLines`, `EnemyArrows` and `HoverInfo` ask for the mouse by themselves, and `Run`, `Cruise`, `EnemyArrows` and `FirstFightGuide` for keys.

`ShipInput` stays the same: thrust, turn, a point to aim at, and buttons. So nothing about the network changes, and `config/version` doesn't have to go up because of it.

### 3. The phone puts the game to sleep

A call, a message or the power button stops the game completely. The host gives up on a silent player after about 4 seconds in a fight, and nobody can join in the middle of one.

| Who is away | What happens today | What to do |
|---|---|---|
| Friend, in a fight | Out after 4 seconds, and misses the rest of it | Let the host wait about 15 seconds, and join again automatically on return |
| Friend, elsewhere | Out after up to 30 seconds, can come back | Join again automatically |
| Host | The game stops for everybody, and then the connection breaks | Warning in the lobby. Later maybe: friends wait longer |
| Playing alone | The fight stops, which is fine | Open the pause menu on return |

Android can also close a sleeping game at any time. The run is saved whenever the party is back on the map, so only the current stop is lost. That is the same as on a PC, and good enough.

The 15 seconds have a price: when a PC crashes, its ship also floats around for that long. It could be only for players on phones, but then the host has to know who that is, which is a new message.

### 4. Pictures and rendering

- **Renderer:** the PC uses Forward+. Android uses Mobile by default, which can also do `hdr_2d` and glow. The older one (Compatibility) has no `hdr_2d`, so the glow would be lost. This means only phones with Vulkan, and 64-bit ones.
- **Memory:** the Workshop pictures need about 300 MB on the graphics card, the Classic ones about 80 MB. Workshop is the default and is exchanged at every start, which will be slow on a phone. Making them half as big brings them to about 75 MB.
- **Pictures wider than 4096 px:** `Capital_ship.png` has 4800. Most phones can show that, but not all have to. Check it on the real phone.
- **ETC2/ASTC** has to be turned on in the project settings for the export. The pictures aren't compressed for the graphics card, so they should look the same.

### 5. Speed

Android runs C# with another runtime (Mono), which is likely slower than on a PC. The host also calculates the whole fight, and somebody who plays alone is always the host.

- Measure first: a late fight in sector 3, the Hive, The Ring, and wave 15 of an arena.
- Goal: 60 pictures per second on a phone from the last three years, never below 30, also after 20 minutes when it is warm.
- Turn on "Fewer effects" by default on phones. If that isn't enough: fewer lights and particles, then less garbage from LINQ in what runs every tick.
- Don't make fights smaller for phones. Both have to see the same fight.

### 6. Fights that are built from a seed

Every machine builds the arena itself. Phones have another kind of processor, and the last digits of numbers can be different there. The Wreck field is the only one that uses noise, so it is the most likely to end up with a wall in another place.

Test: let PC and phone build the same 200 seeds and compare a checksum. If they differ, round the numbers in `WreckFieldLayout.MakeField`. That changes the arenas, so then **ask about raising `config/version`**.

## Controls

Held sideways, with two thumbs. Small weapons already fire by themselves, which helps a lot.

```
 menu, hulls              boss, messages               mark  wings  menu


                              the fight
                 (tap: name of a thing, two fingers: zoom)

                                                    1  2  3  4  5
   ( fly )       weapons     hull + power           shield  special
                                                    focus      ( aim )
```

| Now | On touch |
|---|---|
| W / S, A / D | **Left stick:** up and down is thrust, left and right turns. Godot 4.7 has a `VirtualJoystick` that can press these actions by itself |
| W or S twice (keep flying) | A lock at the top and bottom edge of the stick |
| Mouse to aim | **Right stick:** its direction is where the weapon points |
| Left mouse to fire | **Push the right stick to its outer ring.** The inner part only aims. Letting go stops, which also fires the Nova cannon and salvos |
| Q / E | Tap the weapon in the `ItemBar` |
| 1 to 5 | Tap the item. Keep holding works too |
| C (shield charging) | Button next to the shield |
| F (only some ships) | Button that is only there on ships that have it |
| Shift (small weapons at the mouse) | Button that stays on: they all go for what the right stick points at |
| Middle mouse (mark) | Press the button, then tap the enemy or place |
| Right mouse (wings) | Press the button, then tap an enemy or friend. Only there with a hangar |
| Wheel | Two fingers, or a small + and – |
| F1 | A help page with pictures of the sticks |
| Esc | Back button of the phone |

**Why the stick doesn't mean "fly over there":** ships fly backward as well as forward, so the game can't know which one is meant. Try it later as an option.

**Aiming needs help on touch.** A thumb is less exact than a mouse:

- **Snap:** when an enemy is close to the line, the aim goes onto it. Only on the own machine, so the host doesn't have to know.
- **Distance:** some weapons need one, such as mortars and shots with `BurstsAtTarget`. With an enemy in the line it is the distance to that enemy, otherwise how far the stick is pushed.
- **Lead:** aim ahead of enemies that move. `AutoGunner.AimAhead` already calculates this for small weapons.
- The thin aim line is always on.

The strength of the snap is something to try out, not to calculate. Start weak.

**Who also needs a look:** the Broadside and Dreadnought (`FiresTogether`, all guns at one point), the Mothership (four hangars, orders for one wing) and the Wraith (cloak, then fire at once).

## Screens

### How small it really is

The game is 648 units high on every screen. Google recommends at least 48 dp for anything that is touched.

| | Now | On a 6.5" phone | On a 10.9" tablet |
|---|---|---|---|
| Normal button | 40 | 26 dp | 51 dp |
| Stop on the map | 44 | 29 dp | 56 dp |
| Utility item in a fight | 56 | 37 dp | 72 dp |
| Weapon in a market (`GearPanel`) | 44 | 29 dp | 56 dp |
| Most text | 13 to 16 | 9 to 11 dp | 17 to 20 dp |
| **Needed on a phone** | **73, text 18 or more** | 48 dp, text 12 dp | |

So tablets are fine, and phones need new layouts for the full screens. Making everything bigger isn't enough, because nothing scrolls and the screens are already full.

One thing helps: a long phone (20:9) shows 1440 units instead of 1152, so there are 144 more on each side.

### What each one needs

| Screen | On a phone | Work |
|---|---|---|
| Fight | `ItemBar` is 860 wide in the middle. On a long phone 290 stay free on each side, enough for the sticks. On a 16:9 one only 146, so the bar has to be split there | Large |
| Market | 10 cards, the gear and the teammates at once. Tabs: Buy / My ship / Friends | Large |
| Loadout | Mounts are 40 units apart. Tap the ship to make it big, or pick from a list | Large |
| Reward | Tabs like the market | Medium |
| Options | Replace the page for keys with one for touch: size and place of the sticks, left-handed, strength of the snap | Medium |
| Map | Bigger area around each stop that reacts, and the name after the first tap, travel vote with the second | Medium |
| Lobby and start page | Bigger buttons. The keyboard covers the lower half, so the fields for name and code have to be at the top | Medium |
| Events | Up to 7 buttons and 9 lines. Let the text scroll | Small |
| Packages, logbook, factions, news, end of the run | Bigger text and buttons | Small |

### What has to change everywhere

- **Hovering doesn't exist.** About 20 places explain something only with a `TooltipText`, and `HoverInfo` shows names in fights. Holding a finger on it shows the same text. In menus, one small helper can do that for all of them.
- **Names of keys in texts:** `KeyBindings.GetName` is the only source, which makes it easy. On touch it returns the name of the button. The sentences in `FirstFightGuide`, `News`, `WeaponData`, `UtilityData` and the help in `Run` need a second version.
- **Holes for the camera and round corners:** the fight screen has to stay inside of `DisplayServer.GetDisplaySafeArea`. Menus are in the middle and mostly fine.
- **Hide on phones:** Fullscreen, the keys, "Close Space", "Silent while another window is in front" and "Open router port".
- **Small enemies:** a ship of 30 px is about 2 mm wide on a phone. A closer zoom may be needed there. Look at it on the real phone first.

## Playing together

- The same version on PC and phone can play together. Always build both from the same state.
- **On the same Wi-Fi** joining by address works as now.
- **Over mobile data** a phone can usually not host, because there is no port to open. With the relay server it works, so rent it and fill `RelayClient.DefaultServer` before friends try it.
- Changing from Wi-Fi to mobile data breaks the connection. Joining again automatically covers that.

## Steps

### 1. Try it on this PC, without a phone

- Start the game with `--rendering-method mobile`, and compare the glow, lights and explosions.
- Turn on `emulate_touch_from_mouse` later on, to test the sticks. Two fingers at once only work on a real device.

**Done when** the look with the Mobile renderer is good enough, or we know what has to change.

### 2. A rough build on a real phone

What is on this PC:

| Needed | Here |
|---|---|
| Android export templates for 4.7.1 .NET | **Missing.** Only Windows and Linux are installed |
| JDK 17 | **Missing.** Android Studio has version 25, but Godot recommends 17 |
| Android SDK | There, in `%LOCALAPPDATA%\Android\Sdk`. It has platform 36 and build-tools 36.0.0 |
| Packages Godot lists that are missing | Platform 35, build-tools 35.0.1, command-line tools, NDK 28.1.13356709. CMake 3.10.2 is there |
| .NET 9 for Android | Works with the installed .NET 10 SDK, and `Space.csproj` already has the line for it |

1. Install what is missing, and set both paths in the editor settings of Godot.
2. Turn on ETC2/ASTC, and add an Android preset: only arm64, sideways, the permissions `INTERNET` and `ACCESS_NETWORK_STATE`. Without `INTERNET` not even playing alone works, because that hosts too.
3. Fix `FindPublicAddress`, or it probably never gets past the start page.
4. Use Classic pictures and fewer effects.
5. Install it with USB debugging, and play with a Bluetooth mouse and keyboard. So the speed can be tested before there are any touch controls.
6. Compare the 200 seeds.

**Done when** a whole sector runs on a phone, and there are numbers for speed, memory and time to start. **If it is far too slow, stop here and decide again.**

### 3. Touch in fights

`FightInput` first, with the mouse as before. Then the sticks, buttons, snap, and orders and marks by tapping.

**Done when** somebody new wins the first three fights by touch without help, and nothing has changed for mouse and keyboard.

### 4. Behave like an app

- Turn off `quit_on_go_back`, or the back button closes the game. It should close what is open, and otherwise open the pause menu.
- Sleeping and waking up, joining again, longer patience of the host.
- Long press for tooltips, texts without keys, hidden options, safe area.

**Done when** a phone can take a call in the middle of a fight with a PC and be back in it within 15 seconds. **This is the version for tablets.**

### 5. Screens for phones

In this order: fight, loadout, map, market, reward, then the rest. Show a sketch of the market and the loadout before building them.

**Done when** a whole run on a 6.5" phone works without tapping the wrong thing, and all text can be read at arm's length.

### 6. Smaller and faster

- `boss.wav` is 21.8 MB of the 49 MB of sound. As ogg, like the other music, it is about 2 MB.
- Workshop pictures at half the size for phones.
- What the measurements from step 2 show.

**Done when** the goal for speed is reached with Workshop pictures too.

### 7. Give it to others

**To friends, as an APK**

- Needs a key of your own to sign it. **Keep a copy of the key and its password:** without it no update can be installed over the old version. Add `*.keystore` to `.gitignore`.
- Google is starting to check who makes apps. Installing by hand isn't affected yet, and Google recommends being verified before it goes worldwide in 2027. There is a free way without an ID for up to 50 devices.

**On Google Play**

- An AAB instead of an APK, which needs the Gradle build in Godot.
- It has to target Android 16 (API 36) and work with 16 KB memory pages. Check the finished file with `zipalign -v -c -P 16 4`.
- A new personal account needs 12 testers for 14 days in a row before the game can come out.
- Also needed: a privacy page, an age rating, and pictures for the store. Players see each other's names, and the game asks api.ipify.org for the address, so both belong on the privacy page.
- Every upload needs a higher version **code**. That is a number in the export preset and has nothing to do with `config/version`.

## What stays the same

Rules, enemies, balance, items, events, saves, progress, sounds, all network messages, and the PC version. Every difference depends on whether there is a touch screen, not on a copy of the project.

## Not known yet

- Speed, heat and battery. Only a phone can answer this.
- Whether other parts of .NET that the game uses have trouble on Android.
- How the glow looks with the Mobile renderer.
- Whether aiming with a thumb is fun. If not even step 3 feels good, support for a gamepad on phones is the way out.

## Sources

- [Exporting for Android](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_android.html), [renderers](https://docs.godotengine.org/en/4.7/tutorials/rendering/renderers.html), [VirtualJoystick](https://docs.godotengine.org/en/4.7/classes/class_virtualjoystick.html) and [back button and sleeping](https://docs.godotengine.org/en/4.7/tutorials/inputs/handling_quit_requests.html), Godot 4.7
- [C# in Godot](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/index.html): Android support is still called experimental
- [.NET 9 for Android](https://docs.godotengine.org/en/4.5/tutorials/migrating/upgrading_to_godot_4.5.html)
- [Mono and the crash with encryption](https://godotengine.org/article/platform-state-in-csharp-for-godot-4-2/), from 2024, and the [bug report](https://github.com/godotengine/godot/issues/84559). It is closed, but it doesn't say clearly that it was fixed
- [API level](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en), [16 KB pages](https://developer.android.com/guide/practices/page-sizes), [testers](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en) and [checking of developers](https://developer.android.com/developer-verification/guides/faq)
