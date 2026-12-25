# Android plan

For version 0.8.5 and Godot 4.7.1. First written on 24 December 2026, and built on the same day. How the parts work is in [CLAUDE.md](CLAUDE.md) under "Phones".

## Decided

- Phones right away. Nothing is made for tablets.
- An APK for friends. No Google Play for now.
- The server for codes is rented or set up later. Until then, joining takes an address.

## Built

- **Fights:** the left stick flies. A finger anywhere on the arena turns the aim from where it was, and it stays there. A tap fires once at the aim. While one finger aims, another one can tap or hold to fire. Tapping twice and holding, or the button FIRE, fires as long as it is held. Sliding on it moves the aim too. Weapons and items are tapped, and their squares are as big as the screen allows. There are buttons for focus, cloak, mark, wings and menu, and two fingers that come at the same time zoom. The shield always charges. The aim snaps to enemies close to it and leads them.
- **Screens:** arranged for a wide screen, and nothing scrolls. Markets show everything as small tiles, and a tap explains them. The map is one page, and a tap next to a stop is enough. Holding a finger explains things.
- **Options for touch:** aiming with a second stick instead, help with aiming, size of the sticks, sticks swapped, keep flying.
- **Sleep:** a short one changes nothing, after a long one the phone joins again by itself.
- **Defaults on phones:** Classic pictures and fewer effects.

## Tested

In the emulator (Android 16) and with simulated fingers on a PC: all screens, fights with small and big ships, a PC and a phone in the same run, back button, and sleeping for 6 and 20 seconds. The version for mouse and keyboard still works.

**Not tested: a real phone.** The emulator runs on the processor and graphics card of the PC, so it says nothing about speed.

## Next, with a real phone

1. **Speed:** a late fight in sector 3, the Hive, The Ring, and wave 15 of an arena. The goal is 60 pictures per second, never below 30, also after 20 minutes. If it is too slow: fewer lights and particles first, then less garbage from LINQ in what runs every tick.
2. **Is aiming fun?** Try both ways, and other values for "Help with aiming". If it never feels good, support for a gamepad is the way out.
3. **Size:** can everything be read and hit? Are small enemies big enough?
4. **The Wreck field and The Hulk, together with a PC:** the walls have to be in the same places. Phones have another kind of processor, and the emulator can't show that. If they differ, round the numbers in `WreckFieldLayout.MakeField`, and **ask about raising `config/version`**, because the arenas change.
5. **`Capital_ship.png`** is 4800 px wide. Not every phone can show that.
6. **Look:** glow and explosions on the screen of a phone.

## Good to know for players

- Over mobile data a phone can usually not host, because there is no port to open. Playing alone works. With friends, the PC should host, until there is a server for codes.
- When the phone that hosts falls asleep, the game stops for everybody.
- The host now waits about 15 seconds for a silent player in a fight, before 4. When a PC crashes, its ship also floats around for that long.

## Making a new APK

1. Raise `version/code` in the preset "Android".
2. Project → Export → Android → Export Project, without "Export With Debug". The key has to be entered there once: file, name and password are in the folder of the key, outside of this project.
3. Always build the PC version from the same state.

**Keep a copy of the key and its password.** Without them phones refuse the update until the old app is deleted, and its progress with it.

## Later, only if wanted

- Workshop pictures at half the size for phones. They need about 300 MB on the graphics card, Classic ones 80 MB.
- Friends wait longer when the phone that hosts falls asleep.

**On Google Play**

- An AAB instead of an APK, which needs the Gradle build in Godot.
- It has to target Android 16 (API 36) and work with 16 KB memory pages. Check the finished file with `zipalign -v -c -P 16 4`.
- A new personal account needs 12 testers for 14 days in a row before the game can come out.
- Also needed: a privacy page, an age rating, and pictures for the store. Players see each other's names, and the game asks api.ipify.org for the address, so both belong on the privacy page.
- Every upload needs a higher version **code**. That is a number in the export preset and has nothing to do with `config/version`.

## Sources

- [Exporting for Android](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_android.html), [renderers](https://docs.godotengine.org/en/4.7/tutorials/rendering/renderers.html), [VirtualJoystick](https://docs.godotengine.org/en/4.7/classes/class_virtualjoystick.html) and [back button and sleeping](https://docs.godotengine.org/en/4.7/tutorials/inputs/handling_quit_requests.html), Godot 4.7
- [C# in Godot](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/index.html): Android support is still called experimental
- [.NET 9 for Android](https://docs.godotengine.org/en/4.5/tutorials/migrating/upgrading_to_godot_4.5.html)
- [Mono and the crash with encryption](https://godotengine.org/article/platform-state-in-csharp-for-godot-4-2/), from 2024, and the [bug report](https://github.com/godotengine/godot/issues/84559). It is closed, but it doesn't say clearly that it was fixed
- [API level](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en), [16 KB pages](https://developer.android.com/guide/practices/page-sizes), [testers](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en) and [checking of developers](https://developer.android.com/developer-verification/guides/faq)
