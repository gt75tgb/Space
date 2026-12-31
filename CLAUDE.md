# Space: project notes for AI assistants

Co-op space roguelike for 1–4 players over IP. Godot 4.7.1 (.NET), C#, net8.0. What to build next is in [PLAN.md](PLAN.md): follow the rules at its top, and only build what is under APPROVED DEVELOPMENT or what the user asks for. How each enemy behaves is in [ENEMIES.md](ENEMIES.md). Read this first, then only the files the task needs.

## Rules from the user

- Never commit to git.
- Never raise `config/version` in `project.godot` without asking. The join check compares it, so if a change breaks play between old and new builds, say so and ask.
- Weapon sprites: pivot in the middle of the round base, and each size 30% larger than the one before. The singularity launcher was removed on purpose.
- Large weapons are always about twice as strong as their medium counterpart, and reach a bit further: Railgun (Mass driver), Main battery (Flak gun, Plasma mortar), Beam lance (Laser), Storm array (Arc emitter), Sun cannon (Plasma caster, Nova cannon), Torpedo tube (Rocket launcher), Rift battery (Rift launcher), Echo battery (Echo cannon). When one changes, check the other.
- When asked to build and zip for Windows, only run `powershell -ExecutionPolicy Bypass -File tools/build_windows.ps1` and say how it went. No other checks or steps. It makes `builds/Space.exe` and `builds/Space.zip`, always with these names.

## How a run goes

Main menu → Singleplayer (`SoloMenu`), Split screen (`SplitMenu`) or Multiplayer and its lobby → Loadout (`ShipSetup.tscn`, `Shop.cs`) → Map → a stop (Encounter, Market, Event or Reward) → Map → ... → Boss → the next sector, three times → Complete. `RunManager.Phase` says where the party is. Repair stations, salvage and the reward of a boss use the Reward phase and screen. The host can continue a saved run from the lobby, which skips the loadout.

The other mode is the arena (`RunMode`): Lobby → pick a package → a wave → the fight stays frozen while everybody picks a package → the next wave → ..., without an end. It has no loadout, map, markets or credits on purpose, the user doesn't want them there.

An invasion (`RunMode.Invasion`, only over IP) is a normal run where some players are invaders: they buy enemies with a part of the threat of each fight and fly them against the party, see Invasion below.

A daily run (`RunMode.Daily`) is a normal run whose dice come from the day in UTC, so it is the same for everybody without a server, see Daily run below.

## Structure

| File | What it does |
|---|---|
| `NetworkManager` (autoload) | Connection, join checks (version, full, started), UDP 9999 |
| `MainMenu` (`LanderPage.tscn`), `MultiplayerPage` | The first page, and hosting or joining with everything about addresses and codes |
| `RunChoices`, `SoloMenu`, `GameMenu` (`Lobby.tscn`) | What is chosen before a run (mode, difficulty, NG+, saved run), and the two pages that have it: for one player, and the lobby. Their scenes use the same names for the shared parts |
| `SplitMenu`, `SplitLoadout` | Split screen: where everybody takes a place with their controller, and one `ShipSetup` for each of them |
| `Seat`, `Seats`, `SeatPad` | The people in front of this PC, see Split screen below: who they are, who is meant right now, and what one of them holds on their controller |
| `SplitScreen`, `SeatView`, `SeatCursor`, `ChosenFrame` | How the window is shared, one part of it with its camera and pages, its cursor that nobody sees, and the frame around what is chosen |
| `RelayClient` | Gets the code from the relay server and shows it the secrets that open the way. Made by `NetworkManager`, and the only file that knows about the relay |
| `LobbyManager` (autoload) | Players, leader, ready marks, loadouts |
| `RunManager` (autoload) | Phases, and all RPCs sent during a run |
| `RunState` | Map position, hull, credits, equipment, storage, market, rewards, events. Plain class, no nodes |
| `SavedRun` | Saves `RunState` on the host every time the party is back on the map, and in an arena after every wave. An arena has a file of its own |
| `RunStateArena` (part of `RunState`) | Arena: the next wave, the packages that are offered and what picking one does |
| `Package`, `PackageScreen`, `PackageCard` | Arena: a package and its parts, and the choice that lies over the frozen fight |
| `EnemyPilot` | Host, one for each enemy that an invader flies: input, aim, how long its guns can still fire, and giving it back after 15 quiet seconds |
| `InvasionOffer` | What invaders can buy: the list with a line for each kind, the budget, and the wave that comes out of it |
| `RunStateInvasion`, `RunManagerInvasion`, `RunInvasion`, `FightViewInvasion` | The parts of these four classes about invaders: who they are and what they have done, all messages, who flies what in a fight, and what an invader sees and presses |
| `InvasionScreen`, `InvaderPage`, `InvaderRoom`, `PartyGear` | Their pages: choosing before a fight, waiting between two fights and during the loadout, and the ships of the party on them |
| `InvaderBar`, `InvaderMarks` | Hull, guns and main attack of what they fly, in the place of the `ItemBar`, and the marks around it and what could be taken over |
| `DailyRun`, `SeedUse` | The seed of a day, and the dice for everything that is random in a run |
| `ShipCopy`, `BadShip` | The ship of a player as it was when the last market opened, and the elite "Bad (name)" that is built from it |
| `RunLog`, `Attacker` | Host: writes one file for every run into `user://runs` (length of fights, damage of every weapon, lost hull, picked upgrades and augments), and who did some damage with which item. `python tools/read_runs.py` adds them all up |
| `Run` + `Run.tscn` | Stays open the whole run. Spawns ships and enemies, sends and shows snapshots |
| `FightView` + `FightView.tscn` | What one player sees and does: the camera, the bars, the active weapon, and the screens of the stops. `Run.Views` has one for everybody at this PC, so normally one |
| `RunMap` | Generates the route map, and the rounds of an arena (`GenerateArena`) |
| `GameData` | Looks up ships, items, encounters, layouts and events by ID |
| `ItemData` | Base of `WeaponData`, `ShieldData`, `EngineData` and `UtilityData` |
| `RunRules` | Everything that the difficulty and the NG+ level change. All others only ask it |
| `Twists`, `Surprise` + subclasses, `FightCondition` + subclasses | What happens in the middle of a fight, and rules for a whole fight. `Wormhole` draws the hole |
| `FightGoal`, `Radio`, `RadioLine` | The bonus goal of a fight, and the short lines at the top |
| `HoverInfo` | The name and the `Tip` of what is below the mouse in a fight. Only things that lie around or stand still. A new one needs a `Tip` in its scene |
| `Cruise` | Pressing forward or backward twice keeps the own ship going. Only local, the host just gets thrust |
| `CameraShake`, `DyingShip` | The camera moves with blasts and the own big guns (off with `Settings.HasCameraShake`), and big ships that burn, break in half and drift apart. Only pictures: the enemy is already gone. Which ones is `Enemy.BreaksApart` |
| `Starfield`, `FarStars`, `Sky` | The dust close to the ships, the stars, and the sky of each sector: a planet, clouds, or red clouds with a dying sun. In the second half of the last sector (`Sectors.IsAtBlackHole`) the sun is a black hole, which hides the stars behind it like the planet does. It is a picture (`ui/black_hole.png` from `tools/make_black_hole.py`, which follows an image that the user picked), and nothing there moves, also not the clouds, because the user wants that. `Sky.GetKinds` says what comes where. Everything but the dust is so far away that it hardly moves when the camera flies or zooms, because the user wants that (`Sky.PutFarAway`), so its sizes are in pixels of the screen. The dust is there so that you can see that you are moving. From the seed of the fight. Keep it dark, or enemies can't be seen in front of it |
| `Dots` | Many small dots in one draw call, such as stars. Use it instead of many `DrawCircle` |
| `HullLeaks`, `AimLines` | Pixels that leak from damaged ships, and the line that shows where a big weapon points, with a circle for how far lightning goes |
| `BossEntrance`, `SlowMotion`, `SectorJump` | The short scenes: the camera shows the boss during the pause, time is slow after it was beaten, and the party flies through a gate over the new map. Every machine shows them by itself |
| `Opening`, `Endings`, `EndingPages`, `EndingPicture` + subclasses | The story: three pages over the map of the first run (once for every player, `Progress.HasSeenOpening`), three after a won run against the Capital ship, The Ring or in NG+10, and the line on the last screen. The last ending calls the wreck that was found in this run by its name. [STORY.md](concepts/story/STORY.md) says what really happened and where every text is |
| `Clues`, `ClueSite` | The 22 clues about the first ones, always found in the same order, and the thing in a fight where a ship reads one. They end with the first ones being the players themselves, from later, and nothing before the last clue may say so openly |
| `EnemyBook` | Every enemy in the logbook, with its line of lore |
| `FirstFightGuide` | Lines for somebody new, and how to cloak for whoever flies the Wraith and never has |
| `Progress`, `Logbook`, `NgList`, `Popup` | What this player has reached (`user://progress.cfg`), and the pages that show it |
| `Faction`, `Factions`, `FactionLevels` | The Meridian Accord and The Unsung: names, XP and levels, and what the levels change in a run. `FactionLevels` is only asked, like `RunRules` |
| `FactionPanel`, `FactionList`, `FactionPath`, `FactionResult`, `FactionBar`, `FactionEmblem` | The pick in the lobby, the page with all levels, the line with the unlocks of one faction (right click on it in the lobby, or hold a finger on it), the XP after a run, and their parts |
| `Unlock`, `UnlockPopup`, `UnlockBurst` | After a run: what a new faction level has opened bursts onto the screen, once for each. `FactionResult` stops the bar at every level for it. Everything is worked out from the time since it opened, and the sound (`unlock` in `tools/make_sounds.py`) has the same moments as `Slam` and `Burst` |
| `News`, `NewsPages`, `NewsPicture` + subclasses | Pages that explain something new when the game starts, each only once |
| `MusicPlayer` (autoload) | Which music plays, see Sounds |
| `Rarity`, `Rarities` | How often an item comes up, and its color |
| `DamageRules` | What each kind of damage is good against |
| `Ship`, `ShieldCharge` | Flying, equipment, shield, utility item |
| `CombatEncounter` + subclasses | Arena, waves, win rule. Scenes in `encounters/` |
| `MoreEnemies` | How enemies keep coming in a fight that isn't about destroying them |
| `FightPlanner` | Host: builds a fight from its own waves and from squads (`SquadData`), with the threat budget |
| `ArrivalPlanner` | Host: where the enemies of a wave appear (`ArrivalKind`) |
| `StartFormation` | Where the ships start, the same on every machine |
| `FightIntro` | The list of enemies during the pause before a fight |
| `PathFinder` | Host: ways around obstacles, on a grid that is made again every 1.5 seconds |
| `FiringSpot` | Host, one for every enemy that attacks: finds a place with a free line to the target, in range and away from the others |
| `EncounterDirector` | Host: who attacks whom, and how many at once |
| `ArenaLayout` | Scatters obstacles with a seed, so every machine gets the same ones |
| `BuiltLayout`, `HulkLayout`, `WreckFieldLayout` | Arenas of walls and corridors on a grid of 160 px squares, built from the seed and as big as the party needs. They decide the size of the arena, where the party starts and the rooms where enemies wait. The Wreck field only uses the grid for the start: its paths are lines at any angle with a width, and its walls are cut out of a noisy field on a 40 px grid (marching squares), so no path is ever narrower than its `MinWidth` |
| `LiveCable`, `WallVent`, `CableCurtain` | What is inside The Hulk, by `Run.Time` on every machine. It is always one straight corridor, with pieces of broken ships on its floor (`HulkLayout.WreckTextures`), and vents only in the walls that always leak, because the user wants that. `BlastDoor` isn't used there any more, because there is only one way |
| `Lifepod`, `RescueEncounter` | The Wreck field: pods that only show up close by and that nothing can hit or bump into, because the user wants that, and the fight that counts the ones that were saved |
| `StationEncounter`, `Station` | The fight Rescue: squads guard the Trebuchets (`PickSquadPlace`), circle around them and wake up when a ship is close. Not `RescueEncounter`, which is the Wreck field |
| `Trebuchet`, `TrebuchetBomb`, `Bandit` | The siege ship, its bomb (an enemy that is only a circle until `IsHere`), and the ship with a small laser (`GrowingBeamGun`) |
| `Enemy` + subclasses | Enemies, and also missiles, mines, breakable rocks and gas. Scenes in `enemies/` |
| `Gun`, `BurstGun`, `BeamGun`, `Bullet` + subclasses, `MortarShell`, `Beam`, `ArcBolt`, `Explosion` | Weapons. Scenes in `weapons/`, effects in `weapons/effects/` |
| `GrowingBeamGun`, `GrowingBeam`, `Fireflies`, `BeamEmbers` | Laser, Cryo projector and Beam lance. On for as long as the button is held and there is power. Damage, width and power grow, and the weapon turns slower and slower. The host sends a pulse 10 times a second. Numbers are in `weapons/laser_beam.tscn`, `cryo_beam.tscn` and `lance_beam.tscn`, and `PowerCost` is the power per second after `GrowTime`. With `PowerGrowth` (all three have 0.35) damage and power keep growing after that, both up to twice as much (`GrowingBeam.MostGrowth`, only for players), and then stay there, because the user wants that. Cards show the numbers at the end. One that ends leaves particles (`Fireflies`, and single pixels, `BeamEmbers`) only when it took more than its full `PowerCost` at that moment (`GrowingBeam.ParticlePower`), and more of them the more it took, because the user wants that. So those of enemies never leave any. Against bosses (`Run.IsBoss`) the Laser does 80% of its damage (`BossDamage`), but takes as much power as always, because the user doesn't want it to be cheaper there. `BeamGun` and `Beam` are only for the Target painter |
| `ChargeGun`, `ChargedBall`, `Crackle` | The Nova cannon: a ball that grows while the button is held, and is fired when it is let go. Its energy (0 to 1) is what is sent as the distance of the shot, and decides damage, blast and size. From `ChargedBall.LightningEnergy` on it throws `StormBurst`s of energy damage, on its way and where it bursts. `PowerCost` is the power of a full ball. Without power it stops growing, and never fires by itself |
| `AutoGunner` | Host: what a small weapon aims at, because those fire by themselves |
| `FightInput`, `TouchControls` | What the player does in a fight: from mouse and keys, or on a phone from a stick, touching the arena and round buttons |
| `Gamepad` (autoload), `PadCursor`, `PadTargets` | The controller, see Controller below: the only file that listens to one, the mouse cursor that it moves in menus, and what can be clicked right now |
| `PadBindings`, `PadSigns`, `PadPage`, `PadKeyboard` | Which button does what in a fight, what the buttons are called on this controller, the page of the options for both, and letters to pick for text fields |
| `StickAim`, `PadAim` | From the direction of a stick to a point in the arena, with help and leading, for phones and controllers. And the aim of a controller, with its red dot |
| `SheetView`, `SheetScene` | On a phone: arranges the parts of a screen in another way (`Layouts`), as big as they fit, with tabs on the left for what doesn't |
| `PopupRoom`, `SafeRoom`, `TouchTips`, `HoldButton` | On a phone: popups as big as they fit, the room without the camera hole, tooltips after holding a finger, and buttons that do something else after 1.5 seconds |
| `Layers` | Collision layers as constants |
| `Effects` | Loads the scenes that fights need all the time, and keeps them in memory. Use it instead of `GD.Load` for those |
| `Sounds` (autoload), `Sound` | Sounds of menus and screens. Finds every button by itself |
| `FightSounds`, `FightSound` | Sounds of fights, warnings about the own ship and the engine |
| `VisualStyle` | Other looks for all pictures, chosen in the options. On a PC the look of the UI goes with it (`UiLook`). `sprites/workshop` is pencil on paper, and the default (`Settings.Style`) |
| `OptionsMenu`, `KeyBindings` | The options page, and the keys that this player has chosen |
| `PauseMenu` (autoload), `Settings` | Esc menu, and what this player has chosen (`user://settings.cfg`) |
| `Words` | The languages, see Languages below. `translations/fi.po`, `fr.po` and `es.po` are the texts, and `python tools/translations.py` finds what is missing |
| `UiStyle`, `ui/theme.tres` | Colors with a fixed meaning, player colors, pictures. The theme is the look of all buttons and panels on phones, and what the looks for a PC are put on top of |
| `UiLook`, `ILooks` | PC only: the look of the UI, see Looks below. Logbook (pen on paper) goes with the Workshop pictures, Gunmetal (dark plates) with the Classic ones |
| `Pointer` | PC only: the mouse cursor, a normal arrow and the bar over text fields. `UiLook` picks its colors: blue like a pen for the Logbook, copper for Gunmetal. Each has an edge of the opposite brightness, so that it can be seen on paper and over space. While the own ship can be controlled in a fight (`Run.CanControl`) it is a red dot in every look (`Pointer.IsAiming`), larger for large weapons, and with a see-through ring for missiles and whatever fires several shells at once (`Run.ShowPointer`, `Gun.FansOut`), because the user wants that, and the arrow comes back for the Esc menu and the results |
| `DraftBox`, `PlateBox`, `Hatch`, `PictureBox`, `MenuArt`, `Backdrop` | What the two looks are drawn with: the boxes of buttons and panels, hatching, the square around a picture, the art of the main menu, and what is behind the screens |
| `ItemCard`, `ItemSlot`, `StatBar` | The shared parts of all screens: an item with its numbers, a square with a picture, a bar |
| `GearPanel` | What a player has: ship, storage and a picture. In markets, on the reward screen, between waves and on the `ShipPage`. Everything on it can be moved everywhere but in a fight, because the user wants that (`OpenGear`), but only markets sell |
| `GearSlot`, `GearStorage` | A square that can be dragged to another mount or the storage, and the free room of the storage. In split screen, where nothing can be dragged, the popup has buttons for the same (`GearPanel.CreateMove`) |
| `TeammateRow` | The other players, and a button to give them credits. In markets and on the reward screen |
| `ShipLayout` | The own ship with its weapons on it, shown in a market |
| `ComingUp` | Gray squares of the weapons that shops only sell later |
| `Wing`, `WingSet`, `WingCraft`, `WingMarks`, `CraftShot` | Formations of fighters and bombers for both sides: who thinks, all of them, a single craft, the dots above them, and what they fire |
| `CounterMissile` | The utility item Countermeasures: 12 micro missiles that swim like fish and share their targets (`School`). Missiles first, then craft (both destroyed by one hit), then small enemies below `DamageRules.MediumSize`, 5 damage each, because the user wants 3 of them for a drone. They fly over everything else, and the key does nothing without a target (`Run.HasCounterTarget`) |
| `ShieldCharger`, `ChargeLine` | The small weapon that never fires, not offered to somebody alone (`ItemData.NeedsTeammate`), because the user wants that: shields of its ship and the closest teammate charge faster. Every machine finds the teammate by itself, and the host adds them up in `Ship.ChargeShield`. The line is the hair between them |
| `SmallGuns` | Tiny guns of enemy ships, only against craft of the players. `Enemy.CraftPerSecond` in the scene says how many, 0 for none. Those without any can use their main weapon (`HuntsCraft`, `GunsFightCraft`) |
| `EnemyBeam` | The beam between two enemies: The Binary (`BinaryShip`) and the Tether pair (`TetherShip`) |
| `Flagship`, `FlagshipHangar`, `FlagshipDecks`, `FlagshipOrders` | The other boss of sector 1: three hangars as parts, and three wings that show their next order (`Run.SendWingPlan`, `Wing.Plan`) before they follow it. `WingOrder.Hunt` goes for the craft of a player |
| `Kraken`, `KrakenClaw`, `KrakenArms` | The other boss of sector 2. Only the claws are enemies, the arms are drawn by every machine. A claw that holds a ship has a `Chain` of 100 and more |
| `RingEncounter`, `RingHull`, `RingPart`, `RingEye`, `RingWreck` | The other boss of sector 3: a round arena inside of a station, its sections (`Chain`), the Eye with its beams, and the wrecks that stop them |
| `ShipParts` | Turrets and engines with a hull of their own, for the `Cruiser` and the `BattleCarrier` (its `GuardTurret`s only fire at missiles and craft) |
| `RiftMissile`, `RiftHole` | The Rift weapons: the missile disappears, and the hole grows for a second, pulls a little and explodes |
| `Hangar`, `HangarBay`, `HangarShip` | The weapon with a wing, what keeps a wing complete, and enemies with hangars (`Vanguard` is one) |
| `FlightDeck` | Host: which hangars of a ship have their wing out (`ShipData.WingsOut`, 2), and which one lands when another is called. Matters only for the Mothership |
| `FriendlyCraft`, `OwnMine`, `CraftLauncher` | Sentry turrets and mines of the players, and the weapon that drops mines |
| `LaserCycle`, `RailCycle` | Nodes in the scene of an enemy, called `Lasers` and `Rail`: when its lasers warn, burn and rest, and a gun that fires slugs along the line that it has shown. `Enemy` finds the first one by itself |
| `Shard` (scene), `Flint`, `Basalt`, `Obelisk`, `Monolith`, `Cairn`, `Geode`, `Colossus`, `Spike` | The lithoids, only in sector 2: kinetic guns, and missiles without an explosion. The `Cairn` has no weapon, flies at the closest ship and breaks into six Shards |
| `Barb` (scene), `Sickle`, `Pincer`, `Spindle`, `Husk`, `Harrow`, `Maw` | The insectoids, only in sector 3: lasers |
| `Tick`, `Pendulum`, `Sundial`, `Hourglass`, `Escapement`, `Midnight`, `MidnightEcho` | The Caretakers, machines of the first ones, from the second half of sector 2 on. Everything that they do comes a second time from the same place |
| `EchoGun`, `Echo`, `EchoBolt`, `IFromShip` | Guns whose shots come again after a while, for the Echo weapons and for the Caretakers. Every machine repeats what it has seen, so nothing is sent |
| `SweepBeam`, `ShadowMark` | What the Pendulum and the Sundial fire: a beam that swings, and a circle that bursts. Both are normal shots, so that an echo can repeat them |
| `TimeTrail`, `TrailOutline` | The Relic: the last four seconds of its ship, and the outline of where it was, which only its own player sees |
| `ArmedCarrier` | A `HangarShip` with turrets and point defences as parts (`TurretPlaces`, `GuardPlaces`): the Geode, the Harrow, and the two elites |
| `ShotDebris` | The pieces of a shot that has hit something, cut out of its own picture (`Sprite2D`). Bolts that are only a glow burst into smaller ones. Also for enemy missiles |
| `ShotLight` | The light of energy and plasma bolts, of both sides, on ships, rocks and walls. Stays for a moment where the shot hits. Off with fewer effects |
| `ShieldWaves` | The waves that run over a `ShieldBubble` from where it was hit. The `ShieldProjector` draws its own along its arc |
| `Upgrade`, `WeaponUpgrades`, `FiringType`, `Volley`, `BlastCloud` | How a weapon works inside, and what those augments change that are an `Upgrade` (32 of 51). They are bits in the item ID, so every machine knows them |
| `WeaponStyle` | What a weapon fires: Beam, Missile, Bullet, Artillery or Craft, one for each. Decides together with its type (size and kind of damage) which augments fit. Players read both, but never the `FiringType` |
| `Augment`, `Augments`, `AugmentRules`, `RunStateAugments` | The augments: each one sits in a slot of one weapon, works alone and only changes that weapon, because the user wants no combinations. The list with styles and rarity, the numbers, and what a player has. Everything between fights goes through the section AUGMENTS in `RunManager`. See [AUGMENTS.md](concepts/augments/AUGMENTS.md) |
| `AugmentPicker`, `AugmentCard`, `AugmentDots` | Which weapon gets one, or what goes into a slot; the cards of the free choice after an elite, a Danger stop or a boss, which comes first on the `RewardScreen`; and the marks on the square of a weapon. The slots themselves are on the `AugmentScreen`, and in the `ItemPopup` of a weapon on the ship (`OpenMounted`) |
| `ShipPage`, `CornerButton`, `ShipButton`, `MapButton` | The page "Your ship" with its two halves, the `AugmentScreen` and a `GearPanel`, and the buttons at the top right of every page. The other one shows the map at every stop, only to look at (`MapScreen.OpenToLook`), because the user wants that. An arena has no map |
| `AugmentScreen`, `AugmentSlot`, `AugmentWaste` | The first half of the `ShipPage`, because the user wants it like that: the ship in the middle, all weapons around it with their slots below, and the storage in two rows under it. Augments are dragged (the drag and drop of Godot) or clicked, which is easier on phones. The button is a part of the run scene and there whenever `Run.CanOpenShip` says so: always but in fights and short scenes |
| `AugmentTexts`, `AugmentPicture` | All texts about augments, and their signs. Those are drawn in code, so there are no pictures of them. The color is the rarity |
| `ShipAugments`, `AugmentEffects`, `Streak`, `PullRing`, `RampageOutline` | Host, one for each ship in a fight: what the augments that are no `Upgrade` do to those that their weapon hits. `Prepare` makes shots faster on every machine. The others are what every machine shows then |
| `PrimeTricks`, `Trick` + subclasses | The tricks of prime enemies: names, texts, from when on and for whom, and what each one does and draws |
| `TestPrimes` | Debug builds only: `-- --prime=Avenger` gives every prime enemy that trick where it fits |
| `TestAugments` | Debug builds only: `-- --augments=PlasmaFire,Focus` starts a new run with those |
| `UtilityUpgrades`, `ItemUpgrades` | The two options of every utility item and the numbers they change, and their names and texts |
| `MountPicker` | Where an item from a reward, a package or the storage in an arena goes: a mount on the picture of the ship, a slot, or the storage. It doesn't open when there is only one place and that is free. Augments have the `AugmentPicker` for that, with the same `choice`. The answer is the `choice` of `PickReward` (`RunState.ToMount`, `ToStorage`), and 0 leaves it to the host. In an arena the same message is sent for every item right before the request (`RunManager.SendPlaces`), so that older builds still understand everything. Markets only have it for moving a weapon to another mount (`OpenMove`), because the user finds them fine as they are |
| `UpgradePicker`, `UpgradePicture` | The choice between the two options of a utility item, and the moving pictures of those and of augments |
| `Sectors` | The three parts of a run: names, their lines, colors, and how much harder they are. The second half of the last one is called The Loom (`GetPlace`) |
| `MapLayout` | Where the stops are drawn, with the noise from the seed of the map |
| `StartingOffers` | What an empty ship can buy: in the loadout and after losing the last one |
| `ShipOffer` | A starting ship for somebody who has lost theirs, empty or with their old items, on the reward screen and in markets |
| `ItemPopup` | Explains an item when it is clicked in the loadout or a market, with the buttons to buy, sell or move it. The lines come from `ItemData.GetDetails` |
| `EnemyArrows` | Arrows at the edge of the screen. Enemies only have one while they are found (`Sight`, `Memory`), because the user wants that players know how many there are and of which kind, but not always where. After `QuietTime` without any action all of them are shown. Every machine works it out by itself |
| `OwnStatus`, `PartyHulls`, `BossBars`, `HurtOverlay`, `ItemBar` | The fight screen. `OwnStatus` is the red ball for the hull in the middle of the `ItemBar`, with half moons for the shield (left) and the armor (right). All other screens show them as bars or text. `LifeBars` draws the small bars above enemies (`EnemyStatus`) and teammates (`TeammateStatus`) |

`relay server/` is a program of its own (.NET 10, no Godot) that passes packets on, so that friends can join with a code and nobody opens a port. `RelayClient` talks to it. `Space.csproj` leaves the folder out, and its [README](relay%20server/README.md) says what the game has to say to it.

Scripts are in `scripts/`, databases in `data/*.tres`, pictures in `sprites/`. Older scenes are in the project root.

## Networking

- The host decides everything. Clients send a request with `RpcId(1, ...)`; the host checks it using `GetRemoteSenderId()`.
- After changing `RunState`, the host calls `BroadcastState()` (sends all of it), and only then `ChangePhase()`, because the next screen reads the state.
- A new field in `RunState` must be added to both `ToDictionary` and `FromDictionary` (or `ReadPlayer`). Old saves can't have it, so raise `SavedRun.Format` too.
- In fights the host sends snapshots 20 times a second, and clients show them 0.1 s late. Clients send input 30 times a second.
- Each shot is one message and every machine draws its own bullet. Only shots with `DealsDamage` (host) do damage.
- Players have positive IDs, enemies negative ones.
- Ready marks also mean "done here" at every stop.
- Whoever leaves a run can come back under the same name. `RunState.SetAway` keeps their `PlayerState` untouched (also in the save), and `Return` puts it back under the new ID. At the stop where they left, everything they did still counts (`_room`). At another one they get what everybody gets there, so what a stop gives to each player has to go through `RunState.OfferToAll`.
- Nobody can join in the middle of a fight, because Godot sends the ships and enemies before the run scene is open. The host answers with `NetworkManager.NotYet`, and the Multiplayer page tries again by itself. While somebody is loading (`RunManager._arriving`), the party can't leave the stop.
- In a fight the host gives up on a silent connection after about 15 seconds, because phones fall asleep (`NetworkManager.SetPatience`), everywhere else after up to 30.
- On the map everyone votes (`RunManager.Suggestions`), and the party travels when all have. The host's vote breaks a tie, not the leader's. Events are decided by the same kind of vote (`RunManager.ChooseWhenAllVoted`), because the user wants that. The vote there is the choice and the player it is about in one number (`RunManager.GetSuggestion`), and it is forgotten on the next page.
- From the map a player can go back to the current stop for what they have left there: a market, an upgrade from an event, a new ship (`RunState.FindOpenStop`). That is a vote for the stop where the party is (`RunManager.IsBack`), so the phase stays Map and the party waits for them. Requests of a stop have to ask `RunManager.IsAt` and not for the phase, and its screens use `FinishHere` and `HasFinishedHere` instead of the ready mark.
- Moving an item is sent as `RequestMoveAugment` with `ItemMove` in the place of the augment (`RunManager.MoveItem`), because a new RPC would break playing together with older builds. `RunState.CanMoveItem` has the rules, and augments go with their weapon to another mount.
- A teleporter goes where the player who uses it sees their mouse, or the way a controller steers (up is forward). That is sent as a direction (`ShipInput.JumpWay`, in the number of the utility items) and not worked out from the aim, because the ship is already further on the host, and a mouse resting close to it would be on its other side there.
- With a server for codes (`Settings.RelayServer`, or `RelayClient.DefaultServer`, which is empty until one is rented) the host gets a code, and joining takes a code or an address (`RelayClient.ReadCode`). Both work in the same party. Only the way of the packets is different, so nothing else may care how somebody joined. The host gets the same code back when the line to the server breaks.
- Playing alone (`NetworkManager.PlayAlone`, `IsAlone`) and split screen (`PlaySplit`) have no connection and open no port. Alone is a party of one with the normal phases and RPCs, because the offline peer of Godot is always the host. Ready marks are still set, but never shown before the run: the pages have a start button instead.
- `NetworkManager.LeaveGame` goes to the main menu, or with a message to the Multiplayer page, which shows it.
- The Multiplayer page explains hosting and shows the addresses. The one from the internet comes from api.ipify.org (`NetworkManager.FindPublicAddress`), once per start of the game and only when that page is opened.

## How to add things

- **Weapon:** gun, preview and projectile scene in `weapons/`, plus an entry in `data/WeaponDatabase.tres`. The market and rewards pick it up from `FirstRow` on if it fits the ship. Small ones need an `AutoRange` and a `TurnSpeed`, and no ammo. Every item has a `Rarity`. IDs are unique across all items and below 1000. Scene offset: small (0, -11.5), medium (0, -15.5), large (0, -20).
- **Shield or utility item:** entry in `data/ItemDatabase.tres`. A new kind of utility also needs a case in `Run.UseUtility` and its two options in `UtilityUpgrades`.
- **Engine:** entry in `data/ItemDatabase.tres`. All of its numbers multiply those of the ship, and 1 changes nothing.
- **Reactor:** entry in `data/ItemDatabase.tres`. `Capacity` and `Recharge` multiply the power of the ship (`ReactorData`).
- **Ship:** entry in `data/ShipDatabase.tres`, which also says how it flies, which engine it comes with (`EngineId`), its `Mass` and what is special about it (the last values of `ShipData`). Eleven guns and four hangars (the Mothership) are the most that fit on the screens: with more than eleven mounts `GearPanel` puts the small ones into a row of their own. A body can't be longer than about 430 px from corner to corner, or it can't turn around in the corridors of The Hulk and the Wreck field (480 px). `FirstRow` says from where on it is sold, and `ComesWith` which items are on a new one. Most ships have a `HangarMount` (`MountId` 20) as the first of their mounts, so that guns turn above it. The Interceptor and the Wraith have none.
- **Enemy:** set its `Cost`, `Role`, `FirstRow`, `Mass`, `Tip` (for the list before a fight) and `CraftPerSecond` (0, 0.5 or 1), and put it in a squad. Scene in `enemies/` with `Enemy` or a subclass as root, and a `CollisionShape2D`. Draw it pointing up. One with hangars is a `HangarShip` with `Fighters` and `Bombers`. `FighterScene` is for fighters of its own. One that only belongs to some sectors also has a `LastRow` (the fight and the enemy both have one), and its squads set `NeverEarly`, or NG+8 brings them earlier.
- **Name of an enemy:** comes from the name of its scene file. When that sounds strange, the real one is in `Enemy.OddNames`.
- **Enemy with a laser:** a mount with a `GrowingBeamGun`, and a node called `Lasers` (`LaserCycle`). Once they burn, they go on until their time is over, also when they don't point at anybody any more. `Gun.Kind` in the scene says what kind of damage the gun of an enemy does.
- **Line in the logbook:** every new enemy and elite needs one in `EnemyBook.Groups`, or it is never counted. Leaders are counted by won fights, so for them the last of the `Targets` has to be the leader.
- **Fight:** entry in `data/EncounterDatabase.tres` with a `Threat` and the `Squads` it can be built from, using `CombatEncounter.tscn` or a scene that inherits it. The first squad in the list always comes. `Waves` are only for what belongs to the fight itself. `UsesLayouts` lets it happen among obstacles, and `OwnLayout` in its scene always uses the same kind. `Targets` are the enemies that it is about. `HuntEncounter.tscn` is won when those are destroyed.
- **Wave:** `WaveData` in the same file. `MinPlayers` and `MaxPlayers` say for how many it is, `Toughness` multiplies its hull, and `Chain` is the worm it belongs to (only the Hive).
- **Squad:** `SquadData` in the same file. An enemy that brings a partner along (`TetherShip.Other`) is one enemy there, and the `Cost` of the partner is 0. `Count` is what it always has, `Max` what left over threat can buy.
- **Layout:** scene in `encounters/layouts/` with `ArenaLayout` as root, plus an entry under `Layouts` in the same database.
- **Built arena:** a subclass of `BuiltLayout` that picks its size in squares for the number of players, digs the floor (`Carve`) and then places what is in it (`Furnish`, with `AddSpawned` for enemies and `AddBlocks` for blocks that break). It has to set `StartArea` and fill `Rooms`. Use it as `OwnLayout` of a fight scene, and set `IsBuilt` in the data.
- **Event:** entry in `data/EventDatabase.tres`. Choices are only data. `Pages` are further pages, counted from 1 (`NextPage`). What `Fails` says comes instead of the choice. With `FightChance` a fight comes instead of everything else, but when it is 1 the credits are paid before it. `Remembers` is for what comes back later (`EventMemory`). Every page needs one choice that everybody can take. `FightThreat` is how much of the normal threat comes in its fight (1.2 is 20% more), and only the host knows it (`RunState.EventThreat`). About nine lines of text fit on a page (`EventScreen.MakeRoomForText`). The story behind them is in [STORY.md](concepts/story/STORY.md), and new texts must fit to it. Every event has a choice that needs gear (`NeedsItems`, one player with it on the ship is enough, and it isn't used up), and the rules for those are in [GEAR.md](concepts/events/GEAR.md). Never ask for the Point defense turret, everybody starts with it. Seven buttons are the most that fit, and a choice with `ForOnePlayer` has one for every player.
- **Something random in a run:** `State.CreateRandom(SeedUse...)` on the host, never `new Random()`. A new use goes to the end of `SeedUse`. In a fight it is `Run.Luck` for what comes and where, before and during the fight, and `GD.Rand...` only for looks and aiming.
- **Surprise or condition:** a value in `TwistKind`, a line in `Twists` and a class. Both only run on the host. What everybody has to see goes through `Run.ShowTwist` or `Run.Say`.
- **Thing in the arena:** an enemy scene that is placed with `CombatEncounter.PlaceThing`.
- **NG+ rule:** only in `RunRules`, with a line of the story in `Levels`.
- **Faction level:** a weapon, a utility item or a ship only needs `UnlockedBy` and `UnlockLevel` in its data. Anything else is a property in `FactionLevels`, a line in `Factions.DescribeBonus`, and its number in `Factions.GetBonus` for the `UnlockPopup`. A level can have both, like 2 and 4.
- **Unlock by clues:** a weapon, an item or a ship only needs `NeedsClues` in its data. The popup and the logbook find it by themselves. Like the levels of the factions, the clues of the **host** count for the whole party (`FactionLevels.Clues`).
- **Enemy that invaders can buy:** a line in `InvasionOffer.Texts` (under 36 characters). Every new enemy can be taken over by itself (`CanBeFlown`). When it has an attack of its own instead of `FireGuns` or `Launches`, that has to ask `MayStrike`, `StrikeIn` says when it is ready, what it launches goes through `HandOver`, and what hurts without a shot passes `AsAttacker`.
- **Trick of a prime enemy:** a value at the end of `PrimeTrick`, a line in `PrimeTricks.All` (about 40 characters), who can have it in `Fits`, a case in `Create`, and a subclass of `Trick`. Its line in ENEMIES.md.
- **Augment:** a number in `Augment` that was never used, a line in `Augments.All` with its rarity and styles (and what else the weapon has to be), its name and text in `AugmentTexts` (two lines on a card, about 62 characters in every language), a sign in `AugmentPicture`, and its line in AUGMENTS.md. What it does is in `ShipAugments`: it writes down what it needs in `OnHit` or `OnKill`, or changes the damage in `GetFactor`, and does the rest in `Tick`. Those from 100 on are an `Upgrade` with one bit, four for each `FiringType` (`WeaponUpgrades.Apply`, `ApplyToShot`, `UpgradePicture`), and there is no room for more of them. A new weapon only needs its `FiringType` and its `Style`, and at least as many augments that fit as it has slots.
- **Hangar:** like a weapon, with `Hangar` as script, `IsHangar` in its data, a `WingCraft` scene as `BulletScene` and `SlotType` 6 (Hangar). Its picture is a hatch of 34 × 46 without the round base, and has no offset, because it never turns (`hangar` in `tools/make_pictures.py`, also for the Workshop style).
- **Boss:** like a fight with type Boss, and a `BossLine` for its entrance. The sector that its `FirstRow` is in decides where it comes. There are two for each sector, and `RunState.PickBosses` picks one of them by chance when a run starts. Any number works. A new one goes to the end of the list, because old saves take the first one of a sector. It needs a part with `Stage` 1, or the event "Plans" does nothing, and what the logbook shows is the last of its `Targets`.
- **Page about something new:** a line in `News.Pages` with an ID that was never used, and a `NewsPicture` that draws with the code of the game itself instead of a screenshot. Only add one when the user asks for it.

## Good to know

- Equipment is mount ID → item ID. Gun mounts come from the ship scene; 99 is the engine, 100 the shield, 106 the reactor and 101–105 the utility slots (`GameData.UtilitySlots` is the most there can be, `ShipData.UtilitySlots` what a ship has). The level of shields and engines is in their ID: 1101 is item 101 at level 1 (`GameData.GetLevel`, `AtLevel`). For utility items that place says which option they have: 1 is the first one, 2 the second (`GameData.GetUtilityOption`). Always use `GameData` to read IDs.
- Small weapons (`WeaponData.IsAutomatic`) always aim and fire by themselves: missiles first, then the smallest enemy. The player fires one of the others, and the focus key tells the small ones where to go. The host adds their `Inaccuracy` to the direction that is sent with the shot. `ShipInput.Weapon` is the mount index of the active one and `Utilities` has one bit per slot. `ItemBar` shows both.
- The ships of the players are meant to feel like capital ships: they have many small mounts (Mothership 10, Hauler 6, the others 4 to 7), and normal enemies are small and come in numbers (`FightPlanner.MoreShips`). Only rare, expensive enemies and elites come close to their size. Enemies were made smaller in their scenes: the collision shape, and the `scale` of `Sprite2D` and the mounts, never of the root.
- A new mount has to be in both scenes of a ship, the real one and the preview, with the same `MountId`. Small squares in the loadout are 40 px, so keep them that far apart.
- Enemies only fire at what they can see: `CombatEncounter.CanSee` also casts a ray against `Layers.Obstacles`, and keeps the answer for 0.25 seconds. Use `HasClearView` for the same question without the cache.
- In a built arena those that are there from the start wait (`Enemy.IsAwake`, `FallAsleep`) until they see or hear a ship or are hit, and wake up the others close by. Every 12 seconds the closest group wakes up by itself (`CombatEncounter.SendSleepers`), because the user wants enemies to come all the time. Only the host knows it, so nothing about it may change what clients show.
- Floor that can't be reached from the start of a built arena is filled again. Blocks that break only go where the wall behind and beside them is thick, so they never open a way out of a corridor.
- An enemy that attacks from where it flies to uses `Enemy.FlyToFight` with the place that it would like, and `FiringSpot` changes it when it couldn't fire from there. `AttackReach` is how far it can hit (its `FireRange` normally, 0 turns this off), and `SpreadsOut` whether it keeps away from others. With `FlyToward` it doesn't care whether it sees anybody: for hiding, backing off and helping others.
- Enemies fly with `Enemy.FlyToward`, which finds the way around obstacles (`PathFinder`) and past ships. `Fly` only avoids what is right in front, and `Dash` nothing. Obstacles have to be on `Layers.Obstacles` with a shape called `CollisionShape2D`, or the grid doesn't know them.
- The small weapons of a ship share their targets (`AutoGunner.IsTakenCareOf`). The loadout starts with two of them (`RunState.StartingWeapons`), and small ones can be bought more than once.
- What only some ships can do is data in `ShipData`: `FiresTogether` (Broadside and Dreadnought, with the `ArcMiddle` and `ArcHalf` of its mounts), `Fighters` (Nest), `WingsOut` (Mothership), `ComesWith` (Dreadnought, because no medium gun fits on it), `ProjectorShare` (Guardian, half of its main shield), `CanHide` (Wraith) and `TurnsBack` (Relic), both with the action `ship_special`, `AmmoUse`, `CooldownFactor`, `StartingArmor`.
- A sector has 12 stops (`RunMap.Rows`), but `FirstRow` of everything (weapons, engines, enemies, fights, twists) is on a scale of 10 steps for each sector (`Sectors.Steps`), from 0 to 29 over a run, that the arena uses too. Every stop is 0.85 steps further (`RunMap.DepthPerStop`), so two stops in a row can have the same depth. Compare `FirstRow` with `RunState.Depth` or `Run.Depth`. What gets harder with every stop uses `Hardness`, which is the same without rounding, and what players read uses `RunState.Stop`. `MapNode.Row` is only for the map of one sector, 0 to 11.
- Right after a boss `RunState.CurrentNode` is null, until the party has picked the first stop of the next sector.
- Wings: only the host thinks, in `Wing.Think` and `Steer`. Orders are sent (`Run.SendWingOrder`), and craft have a snapshot of their own with 9 bytes each (`Run.SendCraft`), which also says which wing they are in. Their shots are never sent: the host decides what they hit, and every machine draws a `CraftShot` when a craft fires.
- `WingCraft` don't count (`Enemy.Counts`), except for those of the Strike wing, which come without a carrier. They fly over everything. The enemies have at most 12 at once, and 6 more for every further player. A ship has room for one hangar, and only the Nest has a second wing. The Mothership has four hangars, but the user wants only two wings out at once: the others have the order `WingOrder.Land`, which is also how clients know it. An order for all never reaches those. The ammo of a hangar is its spare craft.
- `Ship.Mounts` has the hangar at the end, so that no fight starts with it as the active weapon. In old saves hangars sit on gun mounts, and `RunState.MoveWhatDoesNotFit` moves them.
- The right mouse button is `wing_order`. A hangar is never the active weapon: `Run.PickedHangar` is the one that the next order is for, -1 for all, and it is -1 again after every order (`Run.OrderWings`). On a PC the key `next_wing` picks one, on a phone a tap on its square, and dragging from there to the target works too.
- Linked guns: `Run._linked` has one bit for every big gun that fires with the button, 0 for only the active one (the key `link_weapons`, holding a finger on a gun, or holding the button for the next weapon on a controller for 1.5 seconds). The host lets each of them fire only when it nearly points at the aim (`Ship.IsFired`). What fires when it is let go can't be linked (`Gun.CanBeLinked`), and ships with `FiresTogether` have nothing to link. The bits are sent in the number of the utility items, so that older builds still understand the message.
- Own mines and sentries are enemies with `IsFriendly`, spawned by the host and synced like all others. Their scenes are in `enemies/` too.
- Prime enemies are `EnemyVariant.Prime`: the planner makes one out of a squad member (`FightPlanner.AddPrime`), it costs `Enemy.PrimeCostFactor` times as much, and every machine boosts and paints it from the variant (`ui/prime.gdshader`). Damage that isn't from its guns or launched things isn't raised.
- Every prime enemy has one trick (`PrimeTrick`, one roll of the dice in `AddPrime`) and never any pay, because the user wants that: it only costs more threat. The host decides everything, and only the `State` of a trick is sent when it changes (`Run.SendTrick`, over `TwistView.Trick`, which older builds ignore). Signs are red, or in the color of a kind of damage.
- `Enemy.IsImage` is an image from Decoys: `Counts` is off, its guns do nothing, and any hit removes it (`Run.RemoveImage`). Whatever looks for enemies in a new way has to leave it out, or must not care.
- A weapon has no level number. In the place of the level its item ID has the bits of its augments that are an `Upgrade` (`GameData.GetUpgradeBits`), so every machine knows them from the ID. Only `RunState.FitWeapons` writes them, from `PlayerState.Augments`, and weapons in a storage or a shop have none. `GameData.GetPower` is always 1 for weapons and utility items.
- Augments are kept by mount (`PlayerState.Augments`), and those without a weapon in `StoredAugments`. `RunState.FitWeapons` has to run after every change of what is on a ship: it puts what doesn't fit any more into the storage and fits the magazines. None may ever get lost, so what gets into the storage by itself can go over `AugmentRules.StorageSize` (12), but players can't put more in (`RunState.HasStorageRoom`). All moves by hand are one request (`RunManager.MoveAugment`, `RunState.CanMoveAugment`), which the screen asks for the same rules. A weapon never has the same one twice, and those only for small weapons come in pairs (`Augments.CountCopies`, `RunState.GiveAugment`), because the user wants that. Item IDs of guns in a fight also carry their mount (`Attacker.WithMount`, `GetMount`), so that an augment knows which weapon has hit. `GameData.GetItem` can read those, everything that compares IDs needs `Attacker.WithoutMount`. What an augment does has `Attacker.Augment` as item, and no augment works on that again. What stays after a fight (ammo) needs a limit for each fight.
- In `RunState` the class has to be written `global::Augments`, because `PlayerState` has a field with that name.
- A `Popup` that opens from another one is always above it (`Popup.Open` looks for it among the parents), so pass a node inside of the first one.
- `Gun.Weakness` is what is left of the damage of an enemy gun while it is suppressed (`Enemy.Weaken`). Whatever reads `DamageFactor` for a new kind of shot has to multiply it by that.
- `Gun.Pace` and `Bullet.Pace` let time run faster for a shot (High velocity), so it ends at the same place. Whatever aims ahead has to multiply the speed of a shot by it.
- The size of a gun is `GunMountScript.SlotType`. `Gun.SlotType` is missing in some scenes, such as the Rocket launcher.
- Utility items are upgraded once, with one of two options. What an option does is asked with `UtilitySlot.Has` or `Option`, and its numbers are `UtilitySlot.Numbers`, never those of `UtilityData`. Which ones can still be upgraded says `RunState.FindUpgradable`.
- Emergency bulkheads are gone once they have saved a ship (`RunState.TakeRescue`, `Run.SaveShip`).
- `Gun.SpawnBullet` runs on every machine for the same shots, so counting shots is the same everywhere (`WeaponUpgrades.CountShells`).
- Weapons with `PrefersBig` aim at the biggest enemy instead of the smallest. `SalvoGun` fires when the button is let go.
- Squads with `IsRare` come once in a fight, twice from three players on. Rare enemies have a `Cost` of 7 or more.
- Enemies that hold on to a ship (`ClingingEnemy`) sit on `Layers.EnemyShields`, so that shots hit them and ships don't. The Cruiser and its `CruiserPart`s are enemies of their own. The bubble of the Aegis (`Enemy.HasDome`) only stops what is fired from outside of it.
- Pictures of ships, enemies, weapons and items made since then come from `tools/make_pictures.py`. With a folder as argument it only draws one sheet of all of them there. Change them in that file.
- Every picture in `sprites/` has a second version in `sprites/workshop`, with the same file name, box and outline. After adding or changing one, run `python tools/make_workshop.py` (with names it only draws those). Without a second version the normal one is shown. Items are drawn from the commands in `tools/workshop_items.py`, and the rest from its normal picture. What fills most of the screen needs a line in `DARK_PAPER` there, or it becomes white (the walls of the Wreck field).
- The insectoids come from `tools/make_insectoids.py` and the lithoids from `tools/make_lithoids.py`. `tools/make_workshop.py` reads both, so run it after them.
- The Relic, the Echo weapons, the Caretakers and the picture of a clue come from `tools/make_precursors.py`, and `tools/make_workshop.py` reads that too.
- `VisualStyle` only exchanges what is on the graphics card, so scenes, sizes and hitboxes never know about a style, and it is never sent to others. Code that looks at pixels for something that matters in a fight has to use `VisualStyle.GetImage`, which is always the normal picture (see `Cutter`). Real lights are multiplied with `VisualStyle.LightFactor`, because white paper shines too much.
- Another style needs a folder with those file names, a name in `VisualStyle` and a line in `OptionsMenu.Styles`.
- `WingCraft.HasLaser` makes a craft burn instead of shoot. That is only the picture and the kind of damage, `Wing` still decides the hits.
- The two fleets are meant to be stronger than the other enemies of their sector, because the user wants that. They pay for it with their `Cost`.
- `ReaverShip` (Corsair, Reaver) has empty mounts in its scene. Every machine puts weapons of players in there by itself, picked with `Run.FightSeed` and the enemy ID. The list in it only has what works without a player, and `GetPower` turns the damage down. `Enemy.MayFire` decides for each gun when it fires.
- A disabled large mount in a ship scene can be won in elite fights, or opened in a market for 400 (`RunState.TryOpenLargeMount`). The Hauler, the Arsenal and the Reactor have one, with `MountId` 0. Once open it belongs to the player (`PlayerState.HasLargeMount`) and counts for every ship with one until the run ends, also after losing a ship.
- Damage goes through shield, armor and hull in that order. `DamageRules` has the factors of each `DamageKind`, and a weapon's kind is set in its `WeaponData`.
- Armor starts at 0. The most is half of the ship's starting hull, or a bit more than all of it with armor plating (`RunState.GetMaxArmor`). Every market sells armor and repairs. New plating comes with its armor, equipping it again doesn't.
- Targets of a fight (`CombatEncounter.IsTarget`) have yellow arrows with the distance. One that another target protects has none until that one is gone. Nothing else on the fight screen may be yellow, and no player has that color.
- The counts in an `ArenaLayout` are what is really there in an arena of normal size.
- The Capital ship: parts have a `Stage` for each phase, and `CapitalShipEncounter` has the phases, the hangar and the Warden. `CapitalHull` draws cables and fires on every machine from the enemies that are left. With `EncounterData.FromHangar` squads come out of the boss. Its pictures come from `tools/make_boss.py`, and those of the Flagship, the Kraken and the Ring from `tools/make_new_bosses.py`, so change them there. The station, the Bandit and the Trebuchet are in `tools/make_rescue.py`. `StartZoomOut` and `ViewShift` make sure that it can be seen. The shape of the hull is also in its scene, and the places of the parts in the database.
- Gas only explodes from `DamageKind.Energy`. `Gun.ShotMask` lets all other shots fly through it.
- `Enemy.IsShut` is for enemies that can't be hurt for a while without anybody protecting them.
- Blue bubbles are shields, gold rings mean an enemy can't be hurt right now.
- `ShieldBubble` is solid on its own layer while the shield is up, so shots stop at its edge. Whatever finds bodies by their layer has to use `ShieldBubble.GetBody` (`Nearby` already does), or one hit counts twice. Shots with `Pierces` fly on.
- Whatever hits shields in a new way has to call `ShieldBubble.ShowHit` on every machine, before the damage, or there is only a flash and no wave. When only the host knows who was hit, `ExpectHit` makes the wave come as soon as the shield gets weaker.
- `IgnoresShields` (torpedoes of both sides) takes the shield layers out of the mask and skips the shield in `TakeDamage`.
- The shield of a ship charges all the time from its power. C turns that off, which is sent as `ShipInput.ChargesShield`. At 0 it breaks and stops nothing until it is 25% full (`ShieldCharge.IsBroken`). Use `IsUp`, not `Current > 0`. Enemy shields still wait 6 seconds. A shield with `PowerPerPoint` 0 (Subspace shield) takes no power and also charges without any, and C can't turn it off, because the user wants that (`ShieldData.NeedsPower`).
- A gun needs either ammo or power (`WeaponData.MaxAmmo`, `PowerCost`), small ones need neither, except for the Target painter, which takes power. The shots that are missing are part of the item ID, 100,000 for each one, so ammo stays with the weapon. Use `GameData.GetAmmo` and `WithAmmo`. During a fight it is in `Gun.Ammo`, and `Run.SaveAmmo` writes it back.
- How a ship flies is in `ShipData`, and its engine (`EngineData`) multiplies that. Forward and backward are the same, only an engine can make a difference (`EngineData.Reverse`). Every engine fits every ship. Every ship always has one: the built-in one (`ShipData.EngineId`) can't be sold or stored, and comes back when another one is taken off (`RunState.AddBuiltIns`). The same goes for the Basic reactor.
- A ship brakes faster than it speeds up (`ShipData.Braking`), and braking also helps when it thrusts against the way it flies.
- Weapons that the player aims turn at `GunMountScript.MediumTurnSpeed` or `LargeTurnSpeed`, small ones at their own `TurnSpeed`, and those of enemies at what their scene says.
- `Gun.State` is the ammo and goes into the snapshots. Nothing overheats any more.
- `Ship.Power` is shared by energy weapons, shield recharging and utility items (`UtilityData.PowerCost`).
- The Extradimensional magazine doubles all ammo, also the spare craft of hangars. How much more a weapon can hold is part of its item ID, above the bits of its upgrades (`GameData.WithMagazine`), so ask `GameData.GetMaxAmmo(itemId)` and not `WeaponData.MaxAmmo`. `RunState.FitWeapons` has to run after every change of what is on a ship. Weapons stay as full as they were, so taking it off and on never makes ammo.
- An empty gun gets 10% of its ammo back after 12 seconds, so that no fight is impossible to win.
- A fight starts paused (`Run.IsPaused`). The host plans it, sends a `FightPreview`, waits until everyone has answered, and then 3 seconds more. Waves that are fixed and have no delay are already there.
- In most fights all enemies are there from the start (`PlannedWave.IsThere`), and more come once at the most (`IsReinforcement`): when 40% of the first ones are left, mostly from an edge, rarely as an ambush (`FightPlanner.AmbushChance`). None come when the twist already has `BringsEnemies`. The delays of waves and squads only count with `EncounterData.KeepsComing`, which is for fights where the party holds out or protects something, and for bosses.
- Enemies that appear inside of the arena during a fight come with a warning flash (`Arrival.Jumps`).
- Difficulty grows with every stop. `Sectors.GetAggression` goes from 0 to 1 over a run, and decides how many enemies attack at once (`EncounterDirector`), how close they come and how short they rest (`Enemy.Boldness`, `CloserFactor`), and how often strong ones, primes and variants come (`FightPlanner`). A new enemy with a pause between attacks has to multiply it by `Enemy.PauseFactor`.
- Normal fights get stronger with every stop (`Sectors.GetNormalStrength`, `GetNormalDamage`), those of elites and bosses by sector (`Run.IsSpecialFight`), because they are balanced on their own.
- Drones are at most a third of the threat (`EncounterData.DroneShare`). The last three small enemies flee (`Enemy.IsSmall`).
- `CombatEncounter.TimeLeft` is a countdown for the whole fight, below 0 without one. Only the Convoy raid has it.
- The threat budget grows with every stop, and every sector starts a bit easier than the last one ended (`FightPlanner`). The first stop of a run has 20% less, which fades out until the first boss (`FirstStopThreat`, not in an arena), because the user wants that. Enemies also get tougher and more dangerous by sector (`Sectors`). From `FightPlanner.HardRow` on, fights with that `FirstRow` or a later one are picked more often.
- Holding `look_ahead` (Ctrl) moves the camera toward the mouse (`Run.GetLook`). It never changes `ViewCenter`, and phones don't have it.
- The wheel zooms, Q and E change the weapon. The zoom in `Run.tscn` is the closest one.
- Shots that don't fly straight override `Bullet.Steer`. Every machine flies its own, so anything random needs the same seed everywhere, see `SwarmMissile`. Those circle around a point that only exists as numbers, and they don't look for targets. `MortarShell` lands at the distance that is sent with the shot, and bullets with `BurstsAtTarget` explode there.
- `Bullet.Acceleration` makes a shot faster without an end (Proton torpedo). It then looks at its whole way in every tick (`HitsOnTheWay`), so that it can't jump over something thin.
- The end of a run shows who was the best in what (`RunCompleteScreen.Awards`). `CreditBlocked` and `CreditShield` in `Run` only count what was done for others or with a directed shield, so a new item that does that has to call them.
- Glow needs colors above 1. It comes from `hdr_2d` and the environment in `Run.tscn`.
- Missiles (`weapons/effects/missile_glow.tscn`) and explosions have a real light that shines on ships and rocks. A new missile needs one called `Glow`. Explosions smaller than `Explosion.SmallestLight` have none, because small weapons make too many.
- A new bolt of energy needs a `weapons/effects/shot_light.tscn` called `Light`, with its color, `Radius` and `Brightness`. It never shines on what has a `ZIndex` below -4, so backgrounds and floors belong there (stars -10, floor of a built arena -5). On white paper it colors instead of adding light (`VisualStyle.IsPaper`).
- More players get more and other enemies, and every enemy that counts gets 25% more hull, armor and shield per further player (`Enemy.Setup`). Leaders, boss parts and `GrowsWithParty` get 60% instead, enemy missiles and craft (`WingCraft`) 20%. Rocks, mines and the party's things don't change. Waves with `IsFixed` don't use the budget.
- Small weapons of players do double damage to missiles, and less to medium and large enemies (`DamageRules.VersusTarget`). Every shot carries `IShot.IsSmall`, and blasts get it from their shot.
- The host sets `Difficulty` in the lobby. It is saved in `RunState` and only changes the threat budget.
- The Escort: its waves come by how far the transport has flown (`EscortEncounter.IsTimeFor`), so `SquadDelay` is in seconds of its way. Enemies never come from an edge behind it (`MayArriveAt`), because many are slower. It is also faster than six of the ships of the players, which the user wants. Nothing may ever stop it for good, or the fight never ends (`Transport.PushThrough`), and props stay out of its lane (`MayPlaceThing`).
- No fight with a goal other than destroying everything may become quiet before that is reached, because the user wants that the party has to hurry. Such a fight sets `CombatEncounter.More` (`MoreEnemies`, sent by `TickMore` with `FightPlanner.PlanMore`), and the pauses get shorter every time. The Blockade run and the Black box get squads all the time, which also take the place of the reinforcements. Hold the beacon, Hold out, Stranded, Dead zone, The Hulk and the Wreck field use `MoreEnemies.WhenQuiet`: only after all planned waves, and when a quarter of the threat is left. The Salvage race gets more thieves. A new fight of this kind needs it too.
- Rescue: the hull of the station for each number of players is the `Toughness` of its four waves, because with `GrowsWithParty` it was never in danger. Trebuchets that come later are waves with a delay, and one comes earlier for every one that is lost. Guards never attack the station (`CombatEncounter.MayTarget`), only the Bandits from fixed waves do.
- `Enemy.IsInTheWay` says if others fly around it, and `LeavesWake` if it leaks while it can't be seen.
- `EncounterData.Heavies` (only the Escort): when more enemies are planned than fit into the arena before the last wave, the planner trades small ones for these, for the same threat (`FightPlanner.UseHeavies`). For fights that are too short to wait for room.
- `Enemy.IsFriendly` is for things on the party's side, such as the transport and crates. They are still enemies in the code, so they are synced the same way.
- A new ship after losing one is always a starter with a shop, and either empty with 1,000 credits, or with everything that was on the lost one (`RunState.TryReplaceShip`, `PlayerState.IsFittingOut`). The second one costs the ship and all of those items at their full price, minus the 1,000 credits (`GetRestoredPrice`, below 0 the player gets the rest), because the user wants that. What was on it is in `PlayerState.Wreck` and `WreckAugments` from `LoseEverything` until there is a new ship, without the storage and what every ship has for free. What doesn't fit goes into the storage. The request is the same message with `-1 - shipId`, so that older builds ignore it. That works on the reward screen too, so trading asks `RunManager.CanTrade` and not for the phase. Upgrades stay, and all augments are in the storage.
- A destroyed ship stays destroyed (`PlayerState.HasShip`). Its owner watches until the fight is over, and can buy a starting ship on the reward screen or in a market (`TryBuyShip`). That screen also opens after a fight without a reward when somebody needs a ship. Nothing else may raise the hull of somebody without a ship. `RunMap` makes sure that every route has a market by the seventh stop.
- Runs start with a ship that has `ShipData.IsStarter`, which is only the Interceptor for now. With more than one of those, the buttons to change the ship come back by themselves. All others are sold in markets. Buying one replaces the own ship and moves everything over. They are meant to be a bit better than the Interceptor, each in its own way. A ship costs its `Price` minus that of the own ship, never below what selling the weapons on it gives (0 for most), and also the same in the cheap markets of events (`RunState.GetShipPrice`).
- `Run.PlayerCount` is who started the fight, not who is in the party.
- When only players without a ship are left, the run stops (`StopRun`), but the save stays for when the others come back.
- The shield of a ship stops only a part of every hit (`ShieldData.FlatBlock`, `BlockShare`), those of enemies stop everything. The rest is fractions of points, see `HullWear`.
- Every enemy type has its own class and behaviour; `OrbitingEnemy` is the shared base of `Gunship` and `Warden`. A new one overrides `Move`, and if needed `WantsToFire`, `WantsToLaunch` and `OnHit`. `Warn` shows an attack lane on every machine. Numbers are in the scenes in `enemies/`.
- Collisions (`Run.OnBumped`): nothing below a speed of 25, above it 0.5 × the speed × the mass behind it. Both sides get the same, right to the hull (`TakeImpact`). The Hauler has a mass of 1. What can't move counts as a wall. The arena edge is harmless, and so are ships of players to each other. What is `Enemy.IsCrushed` (only the Drone) is destroyed by any bump. A drone that circles only does a tenth of the damage to the ship and doesn't slow it down (`GivesWay`, `Ship.FlyOn`), so that a swarm can't make flying impossible, and one that dives is a normal hit, because the user wants that.
- Mass: always ask `GameData.GetMass`. It is `Mass` in the scene of an enemy and in `ShipData`, and without one (0) a guess from the size of the body. The `Mass` of Godot stays at 1 for ships, because their thrust relies on it. What pushes or pulls an enemy uses `Enemy.Shove` or `Enemy.Drag`, which leave alone what can't be moved (`CanBeMoved`).
- Grip: `ShipData.Grip` takes away the sideways speed of a ship and turns part of it into forward speed (`Ship.HandleGrip`). Whatever pushes or pulls a ship has to call `Ship.LoseGrip(seconds)`, or the grip fights against it.
- The Hive: every head and segment has a `Chain`, and a segment only protects the head of its own (`HiveSegment.Protects`). When a segment changes to the second head, the host sends it (`Run.SendChain`), because every machine works out by itself who is protected.
- `ReaverShip.PutWeapon` puts a weapon of the players on an enemy and turns it down to a damage per second. The Battle carrier uses it too.
- The hole of the Rift weapons is only 11 px, has no light and hardly moves anything, because the user wants it to be only for the feeling. It never pulls ships, craft and shots of the players. The host moves enemies, and every machine the enemy shots it draws.
- Fast loading makes half of the shots free for weapons that take power for every shot (`Gun.IsLuckyShot`).
- Snapshots of big fights are already bigger than one packet, so keep what each enemy sends small (`Run.AddSnapshot`).
- The directed shield is a `ShieldProjector`, a mount without a gun, so its direction is sent like a turret's.
- Don't add or free physics bodies inside a collision callback; use `Run.SpawnNextTick` and `QueueFree`.
- A screen can still get one lobby or run update after it is closed; check `IsInsideTree()` before using `Multiplayer`.
- Normal fights are picked when the map is made (`RunMap.PickFights`), because the map shows their names. Danger stops have a `Condition` and pay double. `EncounterData.HasSurprises` is off for races.
- The first fight of somebody new is always Patrol without anything special (`RunState.SimpleFight`, `Settings.KnowsControls`). Test profiles have to set that, or no surprise ever comes in the first fight.
- Every sector has two bosses, and one of them comes (`RunState.BossId`): The Vanguard or The Flagship, The Hive or The Kraken, the Capital ship or The Ring. With NG+10 the one of sector 2 that the party didn't meet comes after the last one.
- `Ship.BeDragged(velocity)` pulls a ship, also faster than its engine. The host has to call it every tick.
- The Kraken and its claws: `Kraken.IsOpen` and `RingEncounter.IsExposed` are worked out by every machine from the parts that are left. How many there are for each number of players is in the database and in `ArmCounts` and `ArmedSections`, so change both.
- The Ring is 1860 px from the middle to its inner edge, so that ships of 430 px can turn beside the Eye and the wrecks. Its size is in `RingEncounter`, `RingWreck`, `ArenaSize` in its scene, the places of its parts in the database, `FireRange` of the Eye and the turrets, and `RING_IN` in `tools/make_new_bosses.py`. When it changes, `RingEye.BeamTurn` has to change too, or the Mothership (48 px/s) can't stay ahead of the beam.
- The Flagship has a disabled `CollisionShape2D` that is only for its size. What is hit are its other shapes, and a hull with a hangar on it is off while that is there.
- A market always has two ships (`PlayerState.ShipsForSale`), a small and a bigger weapon, two utility items, two augments, and two random slots, one of which can be an upgrade of a utility item (`RunState.OpenMarket`). Ten cards of 316 × 80 are all that fits (`ItemCard` with `isCompact`).
- Market prices are always the `Price` in the data, in every sector and on every NG+ level, because the user wants that. Only events make a market cheaper (`MarketPrices`).
- No market offers anything for less than selling it gives (`RunState.PickPrice`), also not the event with half prices.
- The levels of the **host** in both factions count for the whole party. In a run they are in `RunState.Unlocks`, fixed at the start, and before it in `LobbyManager.Unlocks`. Whatever offers items or ships has to ask `FactionLevels.Has`. Which faction a player has picked only decides who gets the XP.
- Arena: a map is one round of five waves, which nobody sees, and `Sector` is the number of the round from 0, so it can be 3 and more. Whatever is made for three sectors has to work with that. Wave 1 has the `Depth` 0 and every other wave `2 × wave − 1`, so everything with a `FirstRow` fits by itself. Ask `RunState.IsArena`, `Wave`, `BeatenWaves` and `HasWonArena`.
- All waves of an arena are hard: `RunRules.ArenaThreat` and `AlwaysHasPrime`. From round 4 on the number of enemies stops growing (`FightPlanner.GetRowFactor`), and they get tougher (`Sectors`) and follow the rules of one more NG+ level each round.
- Packages (`RunState.OfferPackages`) are all worth about `PackageWorth`, in the prices of the market, and `BossPackageWorth` after a boss, because a large weapon costs that much. What is missing is filled up with maximum hull. A new kind is a value in `PackageKind` and a case in `CreatePackages`.
- Between two waves the fight stays open and frozen (`Run.Freeze`), in the Reward phase. The next wave starts where the ships are (`RunState.Places`), except after a boss. `FinishWave` fills all ammo and brings lost ships back with everything they had and half of their hull. Whatever would pay credits in a fight goes through `Run.GiveCredits`, which gives hull in an arena.
- Fights with `UsesLayouts` and a plain scene (`EncounterData.IsPlain`) also come in the arena, new ones by themselves. A round stays in one place, so `ArenaLayout.Setup` with `isShared` always puts everything in the same spots and only leaves out what is in the way.
- A won arena never opens an NG+ level, and losing it after wave 15 is still a victory.
- XP is 10 for every finished stop and written down by every machine for itself, each time the party is back on the map, or after a wave of an arena (`RunManager.EnterPhase`, `Progress.AddStops`). `Progress` remembers how many stops of which `RunState.RunId` were paid, so that a continued run never pays twice.
- `FactionLevels.ExtraHull` is only added when a player gets a new ship from nothing (`CreatePlayer`, `TryReplaceShip`). Changing ships keeps it, because `MoveToShip` only adds the difference.
- The Skarn are the enemy in the story, so the faction `Faction.Skarn` is called The Unsung everywhere that players can read.
- `PlayerState.ExtraArmor` is the armor from the Unsung. It is part of `GetMaxArmor`, and every new ship starts with it.
- The colors of the factions are only for menus, because orange, blue and red mean other things in a fight.
- Offers are always drawn with `Rarities.Shuffle`, never `random.Shuffle`: common 4, uncommon 2, rare 1. Good items are meant to be better and rarer, so don't balance them back to the middle.
- The Target painter, the Mine launcher, the Harpoon and the Supply drone are switched off for now with `CanBeFound = false`. Nothing offers them, but whoever has one in an old save keeps it. Delete that line to bring one back.
- Items that were removed from the game are dropped when an old save is read (`RunState.IsKnown`).
- `ShipInput.Focuses` is the focus key, `Ship.FocusTarget` what it means.
- `Enemy.IsUnseen` hides an enemy from the whole party, small weapons too: cloaked (`IsCloaked`) or lost in a cloud (`IsLostInCloud`, worked out by every machine). Anything new that an enemy fires has to call `Enemy.RevealByShot` on every machine. `Enemy.SendsBack` makes them wait, see `Mirror`.
- Only wormholes are violet, and the Rift weapons.
- In a duel (`RunState.DuelistId`) only that player has a ship in the fight, and losing it doesn't end the run for the others.
- Which pages of `News` were shown is in the `[news]` part of `Progress`. That file is in `%APPDATA%\Godot\app_userdata\Space`, so it stays when the game is deleted. Renaming the project (`config/name`) would lose it. To see the pages again, delete that part.
- `Progress` is written by every machine for itself. The host only offers levels that are open on its own PC.
- The Bad copy: `RunState.BadShip` is picked in `PickEncounter`, so everybody has it before the ship appears, and `BadShip.Build` puts it together before `Setup`. A new weapon that needs a player (aiming, letting go of the button, looking for enemies) or would be unfair needs a line in `BadShip.FiresLike`.
- A fight with a boss waits `BossEntrance.Duration` longer (`RunManager`). `Engine.TimeScale` is below 1 for about two seconds after a boss, so what has to follow the real clock can't use delta there.
- A clue is in every sector in the normal fights from a stop on (`RunState.IsClueHere`), until the party has read it, and in the last sector only at the Loom. It is never in built arenas, duels or the arena mode. Nobody sees it until a ship is within 500 px, its rings only show roughly where it is before that, and nothing can hit it, because the user wants that. The message only says that it was read: every machine finds the next clue of its own player, and whoever has nothing new to find gets 10% hull (`Clues.PatchPart`). The text opens on the next page after the fight, in split screen on the next one that is there for all.
- Never move a clue in `Clues.All`, because its place in the list is what `Progress` saves.
- Going back with the Relic never makes hull, armor or shield less than they are now (`RunState.TurnBack`), and it can't bring back a ship that is lost.
- What can throw off somebody who holds on to a ship is `Enemy.LoseShip`. Small weapons don't aim at what is `Enemy.LeftAlone`, like the images of Midnight.
- A text that goes into a sentence of `Words.T` must not be a `const`: the compiler puts it into the sentence, and then the translation is never found.
- Kills for the logbook are counted by the host in `RunState.Destroyed`, and every machine adds what is new to its own `Progress` when the party goes on (`RunManager.LogDestroyed`).
- Not tested yet: how effects look in real fights, two real PCs, codes over the internet, the "Open router port" button, an exported build.

## Invasion

- Why it is like this is in [INVASION.md](concepts/invasion/INVASION.md). Invaders are never in `RunState.Players`, only in `RunState.Invaders`, or they would vote, get rewards and make enemies tougher. So `Run.PlayerCount` is the party. "Everybody here" is `RunManager.AllPlayers`, whose ready marks count is `LobbyManager.Asked`, and "me" can be missing in `Players`.
- The threat of a fight stays the same, because the user wants that: each invader gets 40% of what squads are bought with, together 60% at most and never less than 3 each (`InvasionOffer.GetBudget`). What they spend is taken from the planner (`CombatEncounter.GetPartLeft`).
- A flown enemy has the same speed, turning, warnings and reloads as always, because the user wants that. With a `Pilot`, `Target` is the point where the invader aims and no ship: whatever needs a ship asks `Pilot.FindPrey()`. `FlyToward` goes where they steer.
- After a loss an invader can take over any enemy that nobody flies after 5 seconds. The game flies on what they leave or lose the connection to.
- The choice takes 25 seconds at most, and the party waits for it. The first simple fight and duels are without invaders (`RunState.AreInvadersOut`).
- In an invasion the item ID of an enemy's shot says who flew it, or which kind it was (`Attacker.Invader`, `EnemyKind`), so damage can be counted for both.
- Not in split screen for now, and invaders get XP like the party.

## Daily run

- The seed is made of the day, the sector, the number of the stop on the map (`RunState.Position`), what it is for (`SeedUse`) and sometimes a further number. So every stop has its own dice, the same ones on every way through the map, and nothing that the party does before changes them.
- Rolls whose number depends on the party (upgrades, free slots) come last, or everything after them would be different. `Rarities.Shuffle` gives every item its place from its ID, so an item more or less doesn't move the others.
- Fights have to be different in one run, so `RunMap.GenerateDaily` picks all of them when the map is made, also elites and events, which the map doesn't show (`MapNode.Hidden`). Never use what the party has seen for that.
- What still makes a difference: the size of the party, its ship, the difficulty, NG+ and the faction levels of the host.
- The simple first fight never comes in one, and there is no daily arena.
- It has a save of its own, and `Progress` remembers how far this player came on which day.

## Screens

- Made for 1152 × 648 and centered in bigger windows. Nothing scrolls, so something new has to fit.
- Always show pictures with `UiStyle.GetIcon` or in an `ItemSlot`, `ItemCard` or `UiStyle.CreatePicture`. They cut off empty edges, so that the picture is in the middle.
- Small cards are narrow: keep descriptions under about 36 characters.
- The numbers on cards come from the weapon scenes (`GameData.GetWeaponStats`).
- Shots carry `OwnerId`, so that damage and kills are counted for the end of the run, and `ItemId` for the `RunLog`. Whatever hurts enemies in a new way has to pass an `Attacker` with both. Item 0 is the Laser, so what doesn't come from an item uses `Attacker.Other` and never 0.
- `RunLog` only watches and nothing of it is sent. When what it writes changes so that old files can't be read, raise its `Format` and the one in `tools/read_runs.py`.
- Pictures of the game taken with `GetImage` are too dark, because `hdr_2d` is linear. Convert them to sRGB first.

## Looks

- `UiLook.Apply` fills the theme in code when the game starts and when the style changes. On phones (`FightInput.IsTouch`) it does nothing, and `UiLook.IsPlain` is true: they keep the look of `ui/theme.tres`.
- Never write a color into a scene or set `Modulate` for a text, because it can be on paper or on a dark plate. Use a type variation: `TitleLabel`, `BigTitle`, `QuietLabel`, `CreditsLabel`, `StoryLabel`, `MainButton` (the one button that goes on, one for each screen), `CardButton`, `SlotButton`, `PopupBox`. For a color with a meaning use `UiStyle.SetTextColor`, and in `_Draw` `UiStyle.Ink`: they make it dark enough for paper.
- Text that is right over space (in a fight, on the pages of the story) is a `SpaceLabel` or uses `UiLook.SpaceText`, never `Ink`.
- The style can change while everything is open. The theme, texts with `SetTextColor` and all of `_Draw` follow by themselves. Whatever else depends on the look implements `ILooks`.
- The fonts are in `ui/fonts`, with their licenses and `CREDITS.md`. Patrick Hand was made bigger with `tools/fit_fonts.py`, so that one text size fits both looks. A new font needs a free license and a line there.
- A change on a screen has to be looked at in both looks and with `--touch`.

## Phones

- There is one game for PC and Android, and both can play together. Ask `FightInput.IsTouch` for everything that is different. What is left to do is in [MOBILE_PLAN.md](MOBILE_PLAN.md).
- Try it on a PC with `-- --touch` after the other arguments, `--rendering-method mobile` and `--resolution 1800x810`.
- Fights never ask for the mouse or a key directly, only `FightInput` (`IsPressed`, `Thrust`, `Turn`, `GetAim`). A new action needs a place in `TouchControls` too.
- Nothing scrolls on phones either. The user wants every option of a screen on one page, small, with the rest in the popup.
- A new screen, or something that moves on one, needs its place in `SheetView.Layouts`, or phones never show it. `Moved` gives a part another place there, and `GearPlace` is where the ship and the storage are. The top right belongs to the credits and the button for the menu. A new popup uses `PopupRoom` instead of a `CenterContainer`.
- An `ItemCard` of `ItemCard.TileSize` is a small tile without its description, for markets and the loadout.
- The map has small stops, and a finger gets the closest one (`MapScreen.Tap`): the first tap explains it, the second one votes.
- Aiming: a finger on the arena moves the aim from where it was, because the user wants that: around the ship by the same angle, and closer or further away (`TouchControls.TurnAim`). It never jumps to the finger, also not for a tap. It stays with the ship on the screen (`FollowShip`). A tap fires once at the aim, as soon as the weapon points there and is loaded (`TouchControls.WaitForShot`, which needs a correct `Gun.CooldownLeft`), and FIRE as long as it is held. The second of two quick taps holds the trigger too, as long as it stays (`IsHolding`), without a gap, or weapons that charge would let go. While one finger aims, a second one on the arena is a trigger in the same way, and only two that come at the same time zoom (`IsAiming`). The second stick is an option (`Settings.AimsByTouch`), so a change has to work with both.
- Two fingers on the arena zoom (`TouchControls.StartPinch`), and there is no button for it. The shield can't be turned off on phones, because the user doesn't want it there. `NewsPage.IsOnlyForKeys` hides pages about such things.
- The weapons and items in a fight are as big as they fit between the stick and FIRE (`ItemBar.Fit`, `Run.FitItemBar`). Many of them go into two rows. Small weapons are not shown there. Sticks and buttons never move, because the user wants them always in the same places.
- Sentences about clicking or the mouse go through `FightInput.Adapt`.
- No https with .NET on Android, it crashes there. `NetworkManager` uses `HttpRequest` instead.
- Physics bodies in menus have to be frozen (`Shop.CreateShipPreview`), or they stay behind when a phone moves the screen.
- Whoever comes back after a long sleep joins again by themselves (`NetworkManager.TakeRejoin`).
- The preset "Android" makes `builds/Space.apk`. Raise its `version/code` for every new one. The key that signs it is outside of the project and must never get into git.
- After an Android export, build with a normal `dotnet build` once, because `--no-restore` fails.

## Controller

- Not on phones. Why it is made like this is in [CONTROLLER.md](concepts/controller/CONTROLLER.md). `FightInput.Device` says what was used last: Keys, Pad or Touch.
- In a fight (`FightInput.IsFighting`) a button sends the action of a key, so nothing there has to know about controllers. A new action needs a place in `PadBindings.Normal`, or a controller can't do it. What needs more than on or off (thrust, turn, aim, looking ahead) goes through `FightInput`.
- The button for the next weapon (RB) does that when it is let go, because held for 1.5 seconds it links the big guns (`SeatPad.WatchWeaponButton`). The shield charging can't be turned off with a controller, and is on again as soon as one is used, because the user doesn't want it there.
- LB is the second set (`PadBindings.Second`): the other buttons do something else with it, and held for a moment it looks ahead.
- `KeyBindings.GetName` gives the names of the buttons while a controller is used, and `KeyBindings.Changed` also comes when that changes. Only the page for the keys uses `GetKeyName`.
- `Gamepad.Rumble` does nothing without a controller. `CameraShake` calls it for big guns and blasts, and `HurtOverlay` for hits on the own hull. Weak ones never end a strong one.
- In menus a controller moves the real mouse cursor and clicks with it (in split screen nobody sees it, see there), so a new screen needs nothing for it. The D-pad jumps to the next button that a mouse could click (`PadTargets`), never to what is behind a popup. Don't use the focus of Godot for it.
- A page starts on its `MainButton`, or else on its first button. Put another one into the group `PadCursor.FirstGroup` when that is wrong. B is Esc, or presses a button called `BackButton`, and never opens the menu.
- No button or stick of a controller goes into `project.godot`, because a stick counts as pressed again with every small move. `Gamepad` also takes the normal ones of Godot away.
- Everything that `Gamepad` makes up has `Gamepad.EventDevice` as its device. Whatever waits for any key or click has to leave those out, like `OptionsMenu` does.
- `-- --pad-check` writes a line for every page that opens, with the buttons that the D-pad can never reach ("lost"). It also takes made-up controller events and works with `--headless`, but Godot only knows hover and clicks with a real mouse in a real window.

## Split screen

- Two to four players on one PC, each with a controller. No mouse and keys for one of them and no friends over IP for now, because the user decided that. Not on phones. Why it is made like this is in [SPLITSCREEN.md](concepts/splitscreen/SPLITSCREEN.md).
- One copy of the game, one fight, and the offline peer, as when playing alone. For the host every seat is a normal player, with the IDs 1 to 4. `Seats.IsSplit` says if it is on, also when all but one have left.
- "Me" is `Seats.IdOf(this)` or `Seats.Of(this)`, never `Multiplayer.GetUniqueId()`. It is the seat whose part a node is in.
- The host finds out who has asked with `Seats.GetAsker(Multiplayer)`, never with `GetRemoteSenderId()`. It knows it during a click or a button. What asks at another time (after a timer, in `_Process`) needs `using (Seats.As(seat))` around it, or there is an error in the output. What everybody at this PC has to answer goes through `Seats.ForAll`.
- `RpcId` to a seat goes nowhere, so whatever the host sends to one player also has to be done here for a seat.
- What only one player may see in the arena (aim lines, sky, dust) belongs into their `FightView`, which puts it on the layer of the part (`SeatView.OwnLayer`). Things in the arena can't ask for "the" camera or "the" screen.
- Change the scene only with `SplitScreen.ChangeScene`, because the click that does it is still going on in a part.
- Two players are always side by side, so their pages are high and narrow: `SheetView.TallLayouts` arranges them with tabs, like on phones. A new page of a stop needs a line there. Three and four have the normal arrangement, only smaller, so every new page has to be looked at with 2 and with 3.
- The map, events, the story and the end are there once for all (`PageKind.Shared`). The frame there belongs to whoever used it last and has their name, and the page is refreshed for that person before their press counts.
- Its menus work like on a console, because the user wants no cursor there, also in the `SplitMenu`: one button is chosen (`PadCursor.IsChoosing`) and has a frame in the color of its player. The left stick and the D-pad go to the next one, A presses it, X is a right click, B goes back, and LB and RB go through the buttons in `PadCursor.TabGroup`. The mouse is still there without being seen, always on the chosen button, so hover, tooltips and clicks need nothing new. Without split screen a controller still moves the cursor.
- So everything on a page there has to be a button, a text field or a slider, or nobody can get to it. What only has a tooltip needs another way, like X on a `PackageCard`. Dragging doesn't work either, so whatever can be dragged also has to work with two clicks.
- A page starts on its first card there (`ItemCard`, `PackageCard`, `AugmentCard`), so that pressing A twice never leaves a shop, and otherwise like everywhere (`PadTargets.FindFirst`). A card whose popup says everything sets `ExplainsItself`, or its tooltip lies over the next ones.
- Texts say "Select" instead of "Click" there. `FightInput.Adapt` does that (`ChooseWords`).
- Sounds of a fight never come from the left or the right there, because the user wants that. They only get quieter with the distance to the closest player. A new `AudioStreamPlayer2D` needs `PanningStrength = FightSounds.Panning`.
- XP, the logbook and the faction belong to the PC and are written down once, for `Seats.First`. Names are kept by place (`Settings.GetSeatName`).
- When a controller is gone, its part asks for a button, and any free controller takes over. Whoever stops playing (`RunManager.LeaveSeat`) is away like somebody whose connection broke, and a free controller brings them back on the map (`BringBack`).
- Everything on the fight screen is drawn once for each part, so call `QueueRedraw` or set a text only when something has changed, and draw many lines or dots in one go (`Hatch`, `Dots`). Before that a boss fight with four players took 28 ms for each picture, and now it takes 7.
- To test it without controllers: with `-- --pad-check` made-up events with other `Device` numbers are other controllers.

## Sounds

- `Sounds.Play(Sound.Buy)` works from anywhere. A new one needs an entry in `Sound` and a file with the same name in `audio/ui`.
- `FightSounds.Play(FightSound.Jump, position)` does the same for fights, with files in `audio/fight`. It does nothing outside of a run. The sound of a gun is `Gun.FireSound` in its scene, and for beams that file loops.
- Every machine plays what it shows, so nothing is sent. Only explosions say what they are (`BlastKind`).
- `Warn...` sounds have their own bus and make the Effects bus quieter for a moment.
- Music is in `audio/music`, and who made it in `CREDITS.md` there. `MusicPlayer.Pieces` says which piece belongs where and how much louder it has to be. In fights a filter makes it dull until `Run.IsTense`. Only use pieces that are CC0 or clearly free, and write down where they are from.
- The files are made by `tools/make_sounds.py`. Change the numbers there and run it again instead of editing a file.
- Every player has a bus: UI, Music, or Effects and Warnings, which are parts of Combat. All go through Master, which has a limiter (`default_bus_layout.tres`).
- An assistant can't hear them. Check when they play and how loud they are, and ask the user how they sound.

## Keys

- Never write the name of a key into a text. Use `KeyBindings.GetName(action)`, because players can change them.
- A new action needs an entry in `project.godot` and in `KeyBindings.Actions`. Those that are held down can't be on the wheel.

## Languages

- English is the default, and it is what stands in the code, the data and the scenes. That text is also the key to the other languages. Finnish, French and Spanish are in `translations/`. What is missing there is shown in English.
- After adding or changing any text that players read, run `python tools/translations.py --add`, fill in what is empty in all three files, and run it again until it has no problems. A changed English text is a new key, so its old translations are gone.
- A label, button, tooltip or placeholder translates its text by itself, but only when it is exactly the key. With anything added (a value, a space, a second sentence) and for all that is drawn in `_Draw` it has to go through `Words.T`: `Words.T($"Wave {wave}")` looks for "Wave {0}". Texts and enums in the braces are translated too. Names of players must not be: `{name:raw}` there, and `AutoTranslateMode` off for a label that only shows a name.
- Never build a sentence out of pieces of words, because other languages have another order and other endings. One whole sentence with places for the values is best.
- Everybody can have another language. So what the host sends and what is saved stays English (never `Words.T` before an RPC, in `RunState` or in `RunLog`), and whoever shows it uses `Words.Read`, which finds the sentence again by itself.
- Never compare a text that was translated. Compare the ID or the English one.
- `FightInput.Adapt` translates too, and then exchanges the words about the mouse. Those are different in every language (`TouchWords`), so a translation has to use the words from there.
- The other languages are longer: on a card of 316 px there is room for about 213 px of text (`ItemCard`), and 100 px for the name of a fight on the map. Shorten the translation and not the font.
- The language can change while everything is open. Labels follow by themselves, and everything is drawn again. What a screen puts together by itself comes again with `LobbyManager.RefreshTexts` and `RunManager.RefreshTexts`, which send the same signals as a change does, or with `NotificationTranslationChanged`, see `MainMenu`.
- Another language needs a file, a line in `Words.Languages` and its words in `TouchWords`.

## Code style

Tabs, LF, short comments in plain language that explain why. Subscribe to autoload events with named handlers and remove them in `_ExitTree`.

Check that it compiles: `dotnet build Space.csproj`
