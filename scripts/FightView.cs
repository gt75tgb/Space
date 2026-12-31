using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// What one player sees and does in a run: the camera, the bars, the weapon that fires, and the
// pages of the stops. The fight itself is in Run, which has one of these for everybody at this PC.
//
// In split screen it is inside of a SeatView. Everything that it puts into the arena, such as the
// AimLines, is only shown there.
public partial class FightView : Node, ILooks
{
	private const string Scene = "res://FightView.tscn";

	// From here on the countdown of a fight is red
	private const float LastSeconds = 5f;

	// How much further away than normal players can look from, and how much one
	// step of the wheel changes it
	private const float MaxZoomOut = 2f;

	// For the moment that shows a whole boss before the fight
	private const float EntranceZoomOut = 3.4f;
	private const float ZoomStep = 1.15f;

	// How fast the camera follows the wheel
	private const float ZoomSpeed = 10f;

	// How far the camera looks past the edge of the arena
	private const int CameraMargin = 250;
	private const int NoCameraLimit = 10_000_000;

	// A part of the screen shows as much of the arena as a whole one, so everything is small
	// there. That is made up for with this.
	private const float SplitScale = 1.33f;

	private static readonly Color FrozenColor = new(0.01f, 0.02f, 0.05f, 0.82f);

	private SeatView _part;
	private RunManager _runManager;
	private PauseMenu _menu;

	private Camera2D _camera;
	private CanvasLayer _hud;
	private CanvasLayer _screens;
	private CanvasLayer _backdrop;
	private Label _statusLabel;
	private Label _countdownLabel;
	private Label _helpLabel;
	private Label _creditsLabel;
	private Control _menuButton;
	private Control _shipButton;
	private Control _mapButton;
	private Control _helpPanel;
	private Control _topGroup;
	private Control _bottomGroup;
	private FightIntro _intro;
	private ItemBar _itemBar;
	private OwnStatus _ownStatus;
	private BossBars _bossBars;
	private HurtOverlay _hurtOverlay;
	private HoverInfo _hoverInfo;
	private EnemyArrows _arrows;
	private PartyHulls _partyHulls;
	private FirstFightGuide _guide;
	private RadioLine _radio;
	private AimLines _aimLines;
	private TrailOutline _trail;

	// The pages of the story are dark in every look
	private bool _isTellingStory;

	// The list of keys, until somebody has finished a fight
	private bool _isHelpShown = !Settings.KnowsControls;

	// The zoom in the scene is the closest one. Zoom out is 1 there, and stays
	// what it is for the next fights.
	private float _closestZoom;
	private float _zoomOut = 1f;

	// How far the camera may look from the middle of the arena
	private Vector2 _viewDistance;

	// Index of the mount of the own ship that fires
	private int _activeMount;

	// One bit for every gun that fires together with others, 0 when it is only the active one
	private int _linked;

	// Whether the own shield takes power to charge
	private bool _chargesShield = true;

	// What only some ships have, see ShipData.SpecialName
	private bool _special;

	private readonly Cruise _cruise = new();

	// Only on a touch screen, see TouchControls
	private TouchControls _touch;

	// Only on a PC, for a controller
	private PadAim _padAim;

	// The boss while it is shown before the fight, null at all other times
	private BossEntrance _entrance;

	public Run Run { get; private set; }

	// Whose it is. The big one of split screen belongs to whoever has moved its cursor last.
	public Seat Seat => _part?.Seat ?? Seats.First;
	public long PlayerId => Seat.Id;
	public FightInput Controls => Seat.Controls;

	// The one of split screen that shows pages for everybody, and never a fight
	public bool IsShared => _part?.IsShared == true;

	// Of this player, null without one
	public Ship OwnShip => Run.FindShip(PlayerId);

	// The point in the arena that this player aims at
	public Vector2 Aim => Controls.GetAim(_camera);

	// How much bigger everything is that is drawn over the fight
	public float PartScale => _part == null ? 1f : SplitScale;

	// Where the own ship is, or was the last time
	public Vector2 ViewCenter { get; private set; }

	public float Zoom => _camera.Zoom.X;

	// Index of the mount that fires, on the own ship
	public int ActiveMount => _activeMount;

	// The mount of the hangar that the next order is for, -1 for all that are out
	public int PickedHangar { get; private set; } = -1;

	public Cruise Cruise => _cruise;
	public ItemBar ItemBar => _itemBar;
	public CanvasLayer Screens => _screens;
	public bool UsesSpecial => _special;
	public bool ShowsBoss => _entrance != null;

	// Nothing else is in front of the fight
	public bool CanControl => Run.Encounter != null && !IsShared && !Run.IsFrozen && !Run.HasResult && !_menu.IsOpen && !IsChoosing;

	private Vector2 ScreenSize => GetViewport().GetVisibleRect().Size;

	// Part is null when it fills the whole window
	public static FightView Create(Run run, SeatView part)
	{
		var view = GD.Load<PackedScene>(Scene).Instantiate<FightView>();

		view.Run = run;
		view._part = part;
		return view;
	}

	public override void _Ready()
	{
		_runManager = GetNode<RunManager>("/root/RunManager");
		_menu = _part?.Menu ?? GetNode<PauseMenu>("/root/PauseMenu");
		_camera = GetNode<Camera2D>("Camera");
		_closestZoom = _camera.Zoom.X;
		_backdrop = GetNode<CanvasLayer>("Backdrop");
		_screens = GetNode<CanvasLayer>("Screens");
		_hud = GetNode<CanvasLayer>("HUD");
		_topGroup = GetNode<Control>("HUD/Top");
		_bottomGroup = GetNode<Control>("HUD/Bottom");
		_statusLabel = GetNode<Label>("HUD/Top/StatusLabel");
		_countdownLabel = GetNode<Label>("HUD/Top/CountdownLabel");
		_intro = GetNode<FightIntro>("HUD/FightIntro");
		_helpLabel = GetNode<Label>("HUD/HelpPanel/HelpLabel");
		_helpPanel = GetNode<Control>("HUD/HelpPanel");
		_itemBar = GetNode<ItemBar>("HUD/Bottom/ItemBar");
		_ownStatus = GetNode<OwnStatus>("HUD/Bottom/ItemBar/OwnStatus");
		_bossBars = GetNode<BossBars>("HUD/Top/BossBars");
		_hurtOverlay = GetNode<HurtOverlay>("HUD/HurtOverlay");
		_arrows = GetNode<EnemyArrows>("HUD/EnemyArrows");
		_partyHulls = GetNode<PartyHulls>("HUD/PartyHulls");
		_creditsLabel = GetNode<Label>("HUD/CreditsLabel");
		_menuButton = GetNode<Control>("HUD/MenuButton");
		_itemBar.View = this;

		_hoverInfo = new HoverInfo(this);
		_hud.AddChild(_hoverInfo);
		_hud.AddChild(_shipButton = new ShipButton(this, _runManager));
		_hud.AddChild(_mapButton = new MapButton(this, _runManager));

		if (FightInput.IsTouch)
			PrepareTouch();
		else if (!IsShared)
			_hud.AddChild(_padAim = new PadAim(this));

		_aimLines = new AimLines(this);
		AddChild(_aimLines);
		_trail = new TrailOutline(this);
		AddChild(_trail);

		if (_part != null)
			_aimLines.VisibilityLayer = _trail.VisibilityLayer = _part.OwnLayer;

		if (!IsShared)
			_hurtOverlay.Seat = Seat;

		PrepareInvader();

		_guide = new FirstFightGuide();
		_hud.AddChild(_guide);

		_radio = new RadioLine();
		_topGroup.AddChild(_radio);
		_topGroup.MoveChild(_radio, 1);

		_statusLabel.Text = "Waiting for the other players...";
		SetFightHud(false);
		_runManager.RunChanged += OnRunChanged;
		KeyBindings.Changed += ShowHelp;
	}

	private void PrepareTouch()
	{
		_touch = new TouchControls(this);
		_hud.AddChild(_touch);
		_ownStatus.TakePowerBar();

		// Below the list of enemies and everything else that is only there for a moment
		_hud.MoveChild(_touch, _arrows.GetIndex() + 1);

		// Keys are nothing to read about here
		_isHelpShown = false;

		// The one of the fight is a round button. This one is for all other screens.
		var menu = (Button)_menuButton;

		menu.AddThemeFontSizeOverride("font_size", 20);
		menu.OffsetLeft = -140f;
		menu.OffsetBottom = 74f;
		_creditsLabel.OffsetLeft = -330f;
		_creditsLabel.OffsetRight = -156f;
		_creditsLabel.OffsetBottom = 74f;
		_creditsLabel.AddThemeFontSizeOverride("font_size", 20);
	}

	public override void _ExitTree()
	{
		_runManager.RunChanged -= OnRunChanged;
		KeyBindings.Changed -= ShowHelp;

		if (!IsShared)
			Controls.IsFighting = false;

		if (_part == null)
			Pointer.IsAiming = false;
	}

	// =========================
	// SCREENS
	// =========================

	public void OpenScreen(string path) => OpenScreen(GD.Load<PackedScene>(path).Instantiate<Control>());

	public void OpenScreen(Control screen) => _screens.AddChild(SheetView.Wrap(screen));

	// Only once for every player. The party waits for them, because it can't leave the map
	// without their vote.
	public void ShowOpening()
	{
		Progress.HasSeenOpening = true;
		SetStory(true);
		_screens.AddChild(Opening.Create(() => SetStory(false)));
	}

	// Not in a fight, but while one is frozen in an arena, and not in the short scenes
	public bool CanOpenShip =>
		_runManager.CurrentPhase is RunManager.Phase.Map or RunManager.Phase.Market or RunManager.Phase.Event or RunManager.Phase.Reward &&
		_runManager.State?.Players.ContainsKey(PlayerId) == true &&
		(Run.Encounter == null || Run.IsFrozen) &&
		!_isTellingStory &&
		!_screens.GetChildren().Any(child => child is SectorJump);

	private void SetStory(bool isTold)
	{
		_isTellingStory = isTold;
		RefreshLook();
	}

	// The story comes before the numbers, so that nobody misses what is counted there
	public void ShowEnding()
	{
		const string Result = "res://RunCompleteScreen.tscn";

		// The story is about the party
		if (IsInvader || Endings.Find(_runManager.State) is not { } ending)
		{
			OpenScreen(Result);
			return;
		}

		Progress.SetSeen(ending);
		SetStory(true);
		_screens.AddChild(new EndingPages(
			Endings.GetTitle(ending),
			Endings.GetPages(ending),
			() =>
			{
				SetStory(false);
				OpenScreen(Result);
			}
		));
	}

	// Between two waves of an arena the last one is still there, behind the packages
	public void Freeze()
	{
		SetFightHud(false);
		_backdrop.Visible = false;
		RefreshLook();
		_statusLabel.Text = "";
		_radio.Clear();

		var dim = new ColorRect { Color = FrozenColor };

		dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_screens.AddChild(dim);
	}

	// Only what shows the fight. The pages above it still work.
	public void SetFrozen(bool isFrozen)
	{
		_camera.ProcessMode = _aimLines.ProcessMode = isFrozen ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
	}

	// For whatever comes next
	public void Clear()
	{
		// Removed right away, because the next one may use the same name. Not
		// freed yet, because a button on it may still be handling its click.
		foreach (Node child in _screens.GetChildren())
		{
			_screens.RemoveChild(child);
			child.QueueFree();
		}

		ForgetInvader();
		_isTellingStory = false;
		_chargesShield = true;
		_special = false;
		PickedHangar = -1;
		_cruise.Stop();
		_touch?.Reset();
		_padAim?.Reset();
		EndPause();
		_radio.Clear();
		ViewCenter = Vector2.Zero;
		_camera.Position = Vector2.Zero;
		_camera.Offset = Vector2.Zero;

		if (!IsShared)
			Seat.Shake.Stop();

		SetCameraLimits(Vector2.One * NoCameraLimit);
		_statusLabel.Text = "";
		SetFightHud(false);
	}

	public void SetFightHud(bool visible)
	{
		_backdrop.Visible = !visible;
		_helpPanel.Visible = visible && _isHelpShown;
		_bottomGroup.Visible = visible && !IsInvader;
		_invaderBar.Visible = visible && IsInvader;
		_bossBars.Visible = visible;
		_arrows.Visible = visible;

		// In split screen everybody can see the others anyway
		_partyHulls.Visible = visible && _part == null;
		_guide.Visible = visible;
		_hoverInfo.Visible = visible;

		// A round button or the one of the controller opens it in a fight
		if (_touch != null || _part != null)
			_menuButton.Visible = !visible;

		_creditsLabel.Visible = _runManager.State?.IsArena != true && !IsInvader;
		_countdownLabel.Visible = false;

		RefreshLook();

		// Don't start the next fight with red edges
		_hurtOverlay.Show(-1f, 0f, 1f);
	}

	// These two are over space in a fight, and over a menu everywhere else
	public void RefreshLook()
	{
		bool isOverMenu = _backdrop.Visible && !_isTellingStory;

		_statusLabel.AddThemeColorOverride("font_color", isOverMenu ? UiStyle.Ink(UiLook.SpaceText) : UiLook.SpaceText);
		_statusLabel.AddThemeColorOverride(
			"font_outline_color",
			isOverMenu && !UiLook.IsPlain ? Colors.Transparent : new Color(0f, 0f, 0f, 0.8f)
		);
		_creditsLabel.AddThemeColorOverride("font_color", isOverMenu ? UiStyle.Ink(UiStyle.Credits) : UiStyle.Credits);
	}

	// Every part grows from the edge of the screen that it belongs to
	private void ScaleHud()
	{
		if (_touch != null)
			KeepInSafeRoom();

		foreach (var (part, corner) in new[]
		{
			(_partyHulls, new Vector2(0f, 0f)),
			(_topGroup, new Vector2(0.5f, 0f)),
			(_helpPanel, new Vector2(0f, 1f)),
			(_bottomGroup, new Vector2(0.5f, 1f)),
			(_invaderBar, new Vector2(0.5f, 1f)),
			(_intro, new Vector2(0.5f, 0.5f)),
			(_guide, new Vector2(0.5f, 0f))
		})
		{
			part.PivotOffset = part.Size * corner;
			part.Scale = Vector2.One * (_touch != null ? FitOnPhone(part) : _part != null ? FitInPart(part) : Settings.HudScale);
		}
	}

	// In a high part there is room above the page for bigger ones
	private void ScaleCorner()
	{
		float scale = SplitScreen.Open?.HasTallPages == true ? SplitScale : 1f;

		// All of them grow from the corner, so that they never lie on each other
		foreach (Control control in new[] { _creditsLabel, _menuButton, _shipButton, _mapButton })
		{
			control.PivotOffset = new Vector2(ScreenSize.X - control.Position.X, -control.Position.Y);
			control.Scale = Vector2.One * scale;
		}
	}

	public override void _Process(double delta)
	{
		if (_part != null && !IsShared)
			ScaleCorner();
	}

	// The lines of the guide have to fit beside the buttons
	private float FitOnPhone(Control part)
	{
		return part == _guide ? Mathf.Min(Settings.HudScale, 1.2f) : Settings.HudScale;
	}

	// As big as it can be there
	private float FitInPart(Control part)
	{
		Vector2 room = ScreenSize - Vector2.One * 16f;
		Vector2 size = part.Size.Max(Vector2.One);

		return Mathf.Min(Settings.HudScale * SplitScale, Mathf.Min(room.X / size.X, room.Y / size.Y));
	}

	// The weapons and items are as big as they fit between what the thumbs use, which always
	// stays in the same place
	private void FitItemBar()
	{
		Vector2 between = _touch.GetRoomBetween();

		_itemBar.Fit((between.Y - between.X) / Settings.HudScale);

		float middle = (between.X + between.Y - ScreenSize.X) / 2f;
		float half = (between.Y - between.X) / Settings.HudScale / 2f;

		_bottomGroup.OffsetLeft = middle - half;
		_bottomGroup.OffsetRight = middle + half;
	}

	// Not below the camera of the phone or in its round corners
	private void KeepInSafeRoom()
	{
		Rect2 room = SafeRoom.Get(_partyHulls);

		_partyHulls.Position = room.Position + new Vector2(20f, 14f);
		_bottomGroup.OffsetBottom = room.End.Y - ScreenSize.Y - 8f;
		_topGroup.OffsetTop = room.Position.Y + 10f;
		FitItemBar();
	}

	private void SetCameraLimits(Vector2 distance)
	{
		_camera.LimitLeft = -(int)distance.X;
		_camera.LimitRight = (int)distance.X;
		_camera.LimitTop = -(int)distance.Y;
		_camera.LimitBottom = (int)distance.Y;
	}

	private void OnRunChanged()
	{
		// Not in there yet when this player is just coming back
		if (_runManager.State.Players.TryGetValue(PlayerId, out var player))
			_creditsLabel.Text = Words.T($"{player.Credits} credits");
	}

	private void OnMenuButtonPressed() => _menu.Open();

	// =========================
	// A FIGHT BEGINS AND ENDS
	// =========================

	public void OpenFight()
	{
		_viewDistance = Run.Encounter.ArenaSize / 2f + Vector2.One * CameraMargin;
		_zoomOut = Mathf.Max(_zoomOut, Run.Encounter.StartZoomOut);
		SetFightHud(true);

		// The ship can be another one than in the last fight
		ShowHelp();

		ShipData data = _runManager.State.Players.GetValueOrDefault(PlayerId) is { } own
			? GameData.GetShip(own.ShipId)
			: null;

		if (IsInvader)
			_guide.Stop();
		else if (!Settings.KnowsControls)
			_guide.Begin();
		else if (data?.CanHide == true && !Settings.KnowsCloak)
			_guide.BeginCloak();
		else if (data?.TurnsBack == true && !Settings.KnowsTurnBack)
			_guide.BeginTurnBack();
		else if (!Settings.KnowsLinks && OwnShip is { } flown && GetLinkable(flown).Count > 1)
			_guide.BeginLinks();
		else
			_guide.Stop();
	}

	// Who is in this fight. Where they are has to be found out.
	public void ShowPreview(FightPreview preview)
	{
		CloseOffer();
		_intro.ShowEnemies(preview, Run.Encounter.IsTargetKind, _runManager.State.BadShip);
		_intro.ShowRules(Run.Condition, Run.Goal);
		_intro.ShowWave(Run.IsArena ? _runManager.State.Wave : 0);
		_intro.Visible = true;

		// There is only room for one of them
		_helpPanel.Visible = false;
	}

	public void ShowBoss()
	{
		_entrance = BossEntrance.Create(Run.Encounter.Data, Run.Enemies);

		if (_entrance == null)
			return;

		// The list of enemies comes after it
		_hud.AddChild(_entrance);
		ShowEntranceHud(false);
	}

	private void ShowEntranceHud(bool visible)
	{
		_intro.Visible = visible;
		_topGroup.Visible = visible;
		_bottomGroup.Visible = visible && !IsInvader;
		_invaderBar.Visible = visible && IsInvader;
		_bossBars.Visible = visible;
		_arrows.Visible = visible;
		_partyHulls.Visible = visible && _part == null;
	}

	private void EndEntrance()
	{
		if (_entrance == null)
			return;

		_entrance.QueueFree();
		_entrance = null;
		ShowEntranceHud(true);
	}

	// Seconds until the fight starts, null while somebody is still loading
	public void TickPause(double? pauseLeft)
	{
		_intro.ShowTime(pauseLeft);

		if (_entrance?.IsOver == true || pauseLeft <= 0.0)
			EndEntrance();
	}

	public void EndPause()
	{
		EndEntrance();
		_intro.Visible = false;
		_helpPanel.Visible = _isHelpShown && Run.Encounter != null;
	}

	public void ShowResult(string text)
	{
		_intro.Visible = false;
		_isHelpShown = false;
		_guide.Stop();
		_statusLabel.Text = Words.Read(text);
	}

	public void AddRadio(string text, bool isWarning) => _radio.Add(text, isWarning);

	// What is held can't be heard any more
	public void LetGo()
	{
		_touch?.LetGo();
		_cruise.Stop();
	}

	// =========================
	// EVERY FRAME
	// =========================

	// Called by Run, after it knows where everybody is
	public void Tick(double delta)
	{
		// Without a ship of your own you watch somebody else
		Ship ship = OwnShip ?? Run.Ships.FirstOrDefault();

		_guide.Show(this, OwnShip, Run.IsPaused || Run.HasResult, delta);

		if (IsInvader)
			TickInvader(delta);
		else
			MoveCamera(ship, delta);

		ScaleHud();

		if (!IsChoosing)
			ShowFightStatus();

		ListenToFight(delta);
	}

	// Of linked guns the largest one decides, and one with a ring is enough
	public void ShowPointer()
	{
		// It has nothing to do with a fight, and its person has a view of their own for that
		if (IsShared)
			return;

		// Whoever watches has nothing to aim
		Ship ship = CanControl ? OwnShip : null;
		bool isFlying = ship != null || (CanControl && OwnEnemy != null);

		if (_part == null)
			Pointer.IsAiming = isFlying;

		// A controller only skips the entrance of a boss
		Controls.IsFighting = CanControl && !ShowsBoss;

		if (!isFlying)
			return;

		bool isLarge = false;
		bool hasRing = false;

		for (int i = 0; i < (ship?.Mounts.Count ?? 0); i++)
		{
			GunMountScript mount = ship.Mounts[i];

			if (!IsChosen(i) || !IsFired(mount))
				continue;

			isLarge |= mount.SlotType == SlotType.Large;
			hasRing |= mount.Weapon.FiringType == FiringType.Missile || mount.Gun.FansOut;
		}

		if (_padAim != null)
			_padAim.Dot = (isLarge, hasRing);

		if (_part == null)
			Pointer.SetDot(isLarge, hasRing);
	}

	private void ListenToFight(double delta)
	{
		// They only hear the fight itself
		if (IsInvader)
		{
			Run.Audio.Watch(Seat, Run, null, 0, 1, 0, null, false, 0f, delta);
			return;
		}

		Ship ownShip = OwnShip;
		var (hull, armor) = Run.GetLife(PlayerId);
		bool isPlaying = !_menu.IsOpen && !Run.HasResult;

		Run.Audio.Watch(
			Seat,
			Run,
			ownShip,
			hull,
			_runManager.State.Players[PlayerId].MaxHull,
			armor,
			FindSoundingGun(ownShip),
			isPlaying && Controls.IsPressed("fire"),
			Run.HasResult ? 0f : _cruise.GetThrust(Controls, !_menu.IsOpen),
			delta
		);
	}

	// The gun whose empty click is heard. Of linked ones only when all of them are empty.
	private Gun FindSoundingGun(Ship ship)
	{
		if (ship == null)
			return null;

		Gun active = ship.Mounts[Mathf.Min(_activeMount, ship.Mounts.Count - 1)].Gun;

		if (_linked != 0)
		{
			active = ship.Mounts
				.Where((mount, index) => IsChosen(index))
				.Select(mount => mount.Gun)
				.FirstOrDefault(gun => gun.HasAmmo && ship.Power.Has(gun.NeededPower)) ?? active;
		}

		return active is Hangar ? null : active;
	}

	private const float WreckGlide = 2.2f;

	// While the key is held the camera moves toward the mouse, up to this part of the way
	// from the middle of the screen to its edge, so that the own ship can always be seen
	private const float LookShare = 0.75f;
	private const float LookSpeed = 7f;
	private Vector2 _look;

	// Where the mouse is on the screen decides it and not where it is in the arena, or the
	// camera would run after itself
	private Vector2 GetLook()
	{
		if (FightInput.IsTouch || !CanControl || ShowsBoss || Run.HasBeatenBoss || !Controls.IsPressed("look_ahead"))
			return Vector2.Zero;

		return Controls.GetLook(_camera) * ScreenSize / 2f * LookShare / _camera.Zoom.X;
	}

	private void MoveCamera(Node2D ship, double delta)
	{
		// Not slow like everything else then
		double realDelta = delta / Engine.TimeScale;

		if (Run.HasBeatenBoss && Run.BossPlace is { } place)
			ViewCenter = ViewCenter.Lerp(place, 1f - Mathf.Exp(-WreckGlide * (float)realDelta));
		else if (ship != null)
			ViewCenter = ship.Position;

		Vector2 view = ViewCenter + (Run.Encounter?.ViewShift ?? Vector2.Zero);
		float zoomOut = _zoomOut;

		if (_entrance != null)
		{
			view = _entrance.GetView(view);
			zoomOut = _entrance.GetZoomOut(_zoomOut, _closestZoom, EntranceZoomOut);
		}

		_look = _look.Lerp(GetLook(), 1f - Mathf.Exp(-LookSpeed * (float)realDelta));
		_camera.Position = view + _look;

		float zoom = Mathf.Lerp(
			_camera.Zoom.X,
			_closestZoom / zoomOut,
			1f - Mathf.Exp(-ZoomSpeed * (float)delta)
		);

		_camera.Zoom = Vector2.One * zoom;
		_camera.Offset = Seat.Shake.Next(ViewCenter, delta) / zoom;

		// From far away more than the whole arena can be on the screen. Then it
		// is in the middle.
		SetCameraLimits(_viewDistance.Max(ScreenSize / 2f / zoom));
	}

	private void ShowFightStatus()
	{
		RunState state = _runManager.State;

		if (_part == null)
			ShowParty();

		_bossBars.Show(Run.Enemies);

		RunState.PlayerState own = state.Players.GetValueOrDefault(PlayerId);
		Ship ownShip = OwnShip;

		_itemBar.Show(ownShip);
		_ownStatus.Visible = _ownStatus.PowerBar.Visible = ownShip != null;

		if (ownShip != null)
		{
			var (ownHull, ownArmor) = Run.GetLife(PlayerId);

			_ownStatus.Show(ownShip, ownHull, own.MaxHull, ownArmor, RunState.GetMaxArmor(own), _cruise.Way);
			_hurtOverlay.Show(ownHull + ownArmor, ownHull, own.MaxHull);
		}
		else if (OwnEnemy is { } flown)
		{
			_hurtOverlay.Show(flown.Hull + flown.Armor, flown.Hull, flown.MaxHull);
		}
		else
		{
			_hurtOverlay.Show(-1f, 0f, 1f);
		}

		CombatEncounter encounter = Run.Encounter;
		float timeLeft = encounter.TimeLeft;

		_countdownLabel.Visible = timeLeft >= 0f;
		_countdownLabel.Text = Mathf.CeilToInt(timeLeft).ToString();
		_countdownLabel.Modulate = timeLeft <= LastSeconds ? UiStyle.Bad : Colors.White;

		// Once the result is shown, the objective doesn't replace it any more
		if (Run.HasResult)
			return;

		if (IsInvader)
		{
			_statusLabel.Text = DescribeForInvader(encounter.GetStatus());
			return;
		}

		// The party waits for them
		if (_runManager.OfferedKinds != null)
		{
			_statusLabel.Text = Words.T($"The invaders choose what they fly: {Mathf.Max(Mathf.CeilToInt(_runManager.ChoiceLeft), 0)}");
			return;
		}

		// Only given to the label when it is complete, or it would be laid out for every piece
		string status = (Run.IsArena ? Words.T($"Wave {state.Wave}  ·  ") : "") + encounter.GetStatus();

		if (encounter.Data.Type != NodeType.Boss && _arrows.CountEnemies() is { All: > 0 } enemies)
			status += Words.T($"\nEnemies: {enemies.All} ({enemies.Lost} not found)");

		if (encounter.Hint != "")
			status += $"\n{Words.T(encounter.Hint)}";

		if (Run.Condition != TwistKind.None)
			status += $"\n{Words.T(Twists.Get(Run.Condition).Name)}";

		if (Run.Goal != BonusGoal.None)
		{
			string result = encounter.Goal.IsLost ? "lost" : Words.T($"{FightGoal.GetCredits(Run.Goal)} credits");
			status += Words.T($"\nBonus: {FightGoal.Describe(Run.Goal)} ({result})");
		}

		if (!own.HasShip)
		{
			status +=
				Words.T(Run.IsArena
					? "\nYour ship was destroyed. If the others win, it comes back with half of its hull."
					: "\nYour ship was destroyed. If the others win, you can buy a new one right after.");
		}

		_statusLabel.Text = status;
	}

	private void ShowParty()
	{
		var party = new List<PartyHulls.Row>();

		foreach (var (id, player) in _runManager.State.Players)
		{
			if (id == PlayerId)
				continue;

			var (hull, armor) = Run.GetLife(id);

			party.Add(new PartyHulls.Row(
				player.Name,
				Run.GetPlayerColor(id),
				hull,
				player.MaxHull,
				armor,
				Mathf.CeilToInt(Run.FindShip(id)?.Shield?.Current ?? 0f)
			));
		}

		_partyHulls.Update(party);
	}

	// =========================
	// KEYS
	// =========================

	public override void _UnhandledInput(InputEvent @event)
	{
		if (Run.IsFrozen || IsShared)
			return;

		if (IsInvader)
		{
			HandleInvaderKey(@event);
			return;
		}

		if (@event.IsActionPressed("thrust_forward") && !_menu.IsOpen)
			_cruise.Press(1);
		else if (@event.IsActionPressed("thrust_reverse") && !_menu.IsOpen)
			_cruise.Press(-1);
		else if (@event.IsActionPressed(PadBindings.KeepFlying))
			_cruise.Lock(_cruise.Way != 0 ? 0 : Controls.Thrust < 0f ? -1 : 1);
		else if (@event.IsActionPressed("next_weapon"))
			ChangeWeapon(1);
		else if (@event.IsActionPressed("previous_weapon"))
			ChangeWeapon(-1);
		else if (@event.IsActionPressed("toggle_shield") && !FightInput.IsTouch)
			ToggleShield();
		else if (@event.IsActionPressed("ship_special"))
			ToggleSpecial();
		else if (@event.IsActionPressed("wing_order"))
			OrderWings(Aim);
		else if (@event.IsActionPressed("link_weapons"))
			SwitchLinks();
		else if (@event.IsActionPressed("next_wing"))
			PickNextHangar();
		else if (@event.IsActionPressed("ping"))
			SendPing(Aim);
		else if (@event.IsActionPressed("help"))
			ToggleHelp();
		else if (@event.IsActionPressed("zoom_in"))
			ChangeZoom(1f / ZoomStep);
		else if (@event.IsActionPressed("zoom_out"))
			ChangeZoom(ZoomStep);
	}

	// Not on phones and controllers, the user doesn't want it there, and not for a shield that
	// takes no power
	private void ToggleShield()
	{
		if (OwnShip?.ShieldItem is not { NeedsPower: false })
			_chargesShield = !_chargesShield;
	}

	public void ToggleSpecial() => _special = !_special;

	public void OpenMenu() => _menu.Open();

	// =========================
	// GUNS AND WINGS
	// =========================

	// Only this one, and one that the player fires
	public void ChooseWeapon(int mountIndex)
	{
		if (OwnShip is not { } ship || mountIndex >= ship.Mounts.Count || !IsFired(ship.Mounts[mountIndex]))
			return;

		_activeMount = mountIndex;
		_linked = 0;
	}

	// Hangars only get orders
	private static bool IsFired(GunMountScript mount)
	{
		return mount.Weapon is { IsAutomatic: false } && mount.Gun is not (null or Hangar);
	}

	// Whether the fire button is for this mount
	public bool IsChosen(int mountIndex)
	{
		return _linked == 0 ? mountIndex == _activeMount : (_linked & (1 << mountIndex)) != 0;
	}

	public bool HasLinkedGuns => _linked != 0;

	// Ships that fire everything together have nothing to link
	private static List<int> GetLinkable(Ship ship)
	{
		return Enumerable.Range(0, ship.Data.FiresTogether ? 0 : ship.Mounts.Count)
			.Where(index => IsFired(ship.Mounts[index]) && ship.Mounts[index].Gun.CanBeLinked)
			.ToList();
	}

	// All that can be linked, or back to only one
	private void SwitchLinks()
	{
		if (OwnShip is not { } ship)
			return;

		SetLinks(ship, _linked != 0 ? 0 : GetLinkable(ship).Aggregate(0, (bits, index) => bits | (1 << index)));
		Sounds.Play(Sound.Click);
	}

	// Adds this gun to those that fire, or takes it away again
	public void ToggleLink(int mountIndex)
	{
		if (OwnShip is not { } ship)
			return;

		if (!GetLinkable(ship).Contains(mountIndex))
		{
			ChooseWeapon(mountIndex);
			return;
		}

		int linked = _linked != 0 ? _linked : 1 << _activeMount;

		SetLinks(ship, IsChosen(mountIndex) && _linked != 0 ? linked & ~(1 << mountIndex) : linked | (1 << mountIndex));
	}

	// Only what is there and can be linked, and never only one
	private void SetLinks(Ship ship, int links)
	{
		List<int> chosen = GetLinkable(ship).Where(index => (links & (1 << index)) != 0).ToList();

		_linked = chosen.Count > 1 ? chosen.Aggregate(0, (bits, index) => bits | (1 << index)) : 0;

		if (chosen.Count > 0 && !chosen.Contains(_activeMount))
			_activeMount = chosen[0];

		if (_linked != 0 && !Settings.KnowsLinks)
			Settings.KnowsLinks = true;
	}

	// The next order is for this one, or for all of them with -1
	public void PickHangar(int mountIndex) => PickedHangar = mountIndex;

	// One after the other, and then all of them again
	private void PickNextHangar()
	{
		if (OwnShip is not { } ship)
			return;

		int[] hangars = Enumerable.Range(0, ship.Mounts.Count).Where(index => ship.Mounts[index].Gun is Hangar).ToArray();

		if (hangars.Length < 2)
			return;

		int next = Array.IndexOf(hangars, PickedHangar) + 1;

		PickedHangar = next < hangars.Length ? hangars[next] : -1;
		Sounds.Play(Sound.Click);
	}

	public void OrderWings(Vector2 place)
	{
		if (IsInvader)
		{
			OrderInvaderWings(place);
			return;
		}

		GiveOrder(PickedHangar, place);
		PickedHangar = -1;
	}

	// 1 is the closest
	public float ZoomOut
	{
		get => _zoomOut;
		set => _zoomOut = Mathf.Clamp(value, 1f, MaxZoomOut);
	}

	// Marks the enemy below the mouse, or that place
	public void SendPing(Vector2 place)
	{
		if (Run.Encounter == null || Run.HasResult)
			return;

		Enemy enemy = Run.Enemies
			.Where(other =>
				other.IsAlive &&
				!other.IsObstacle &&
				other.GlobalPosition.DistanceTo(place) < other.Size + PingReach)
			.MinBy(other => other.GlobalPosition.DistanceTo(place));

		_runManager.SendPing(enemy?.Id ?? 0, place);
	}

	// How far next to an enemy a click still means it
	private const float PingReach = 60f;

	// How far next to somebody a click still means them
	private static readonly float OrderReach = FightInput.IsTouch ? 120f : 80f;

	// To whatever is below the mouse. Nothing there means that they come home. Mount
	// is -1 for all wings.
	private void GiveOrder(int mountIndex, Vector2 place)
	{
		if (Run.Encounter == null || Run.IsPaused || Run.HasResult || OwnShip is not { } own)
			return;

		var options = Run.Ships
			.Where(ship => !ship.IsQueuedForDeletion())
			.Select(ship => (Id: ship.OwnerId, Distance: ship.GlobalPosition.DistanceTo(place) - ship.Radius))
			.Concat(Run.Enemies
				.Where(enemy =>
					enemy.IsAlive &&
					!enemy.IsUnseen &&
					!enemy.IsObstacle &&
					enemy is not (Missile or Mine or OwnMine or WingCraft))
				.Select(enemy => (Id: enemy.Id, Distance: enemy.GlobalPosition.DistanceTo(place) - enemy.Size)))
			.Where(option => option.Distance < OrderReach)
			.OrderBy(option => option.Distance)
			.ToArray();

		_runManager.OrderWings(mountIndex, options.Length > 0 ? options[0].Id : own.OwnerId);
		Sounds.Play(Sound.Ping);
	}

	// =========================
	// HELP AND INPUT
	// =========================

	// With the keys that this player has chosen
	private void ShowHelp()
	{
		static string Key(string action) => KeyBindings.GetName(action, true);

		if (IsInvader)
		{
			ShowInvaderHelp();
			return;
		}

		// Nothing to explain before the run is known
		if (_runManager.State?.Players.GetValueOrDefault(PlayerId) is not { } player)
			return;

		ShipData ship = GameData.GetShip(player.ShipId);
		string special = ship.SpecialName == ""
			? ""
			: Words.T($"{Key("ship_special")}  {ship.SpecialName}\n");

		if (FightInput.Device == InputDevice.Pad)
		{
			_helpLabel.Text = DescribePad(Key, ship, special);
			return;
		}

		_helpLabel.Text =
			Words.T($"{Key("thrust_forward")}/{Key("thrust_reverse")}  thrust{(Settings.HasCruise ? ", twice: keep going" : "")}\n" +
			$"{Key("rotate_left")}/{Key("rotate_right")}  turn\n" +
			$"{Key("fire")}  fire at the cursor\n" +
			$"{Key("previous_weapon")}/{Key("next_weapon")}  change weapon, {Key("link_weapons")} links them\n" +
			$"Small weapons fire alone\n" +
			$"{Key("focus")}  hold: all of them at the cursor\n" +
			$"{Key("ping")}  mark for the others\n" +
			$"{Key("wing_order")}  orders for your wings, {Key("next_wing")} picks one\n" +
			$"{string.Join(" ", Enumerable.Range(1, ship.UtilitySlots).Select(i => Key($"utility_{i}")))}  utility items\n" +
			$"{Key("toggle_shield")}  shield charging on/off\n") +
			special +
			Words.T($"{Key("look_ahead")}  hold: look toward the cursor\n") +
			Words.T($"{Key("zoom_in")}/{Key("zoom_out")}  zoom\n" +
			$"Esc  menu\n" +
			$"{Key("help")}  hide this");
	}

	private static string DescribePad(System.Func<string, string> key, ShipData ship, string special)
	{
		return (Settings.HasPadSwapped
				? Words.T("Right stick  fly and turn\nLeft stick  aim\n")
				: Words.T("Left stick  fly and turn\nRight stick  aim\n")) +
			Words.T($"{key(PadBindings.KeepFlying)}  keep flying, or stop that\n" +
			$"{key("fire")}  fire\n" +
			$"{key("previous_weapon")}/{key("next_weapon")}  change weapon\n" +
			$"{key("link_weapons")}  hold: link the big guns\n" +
			$"Small weapons fire alone\n" +
			$"{key("focus")}  hold: all of them at your aim\n" +
			$"{key("ping")}  mark for the others\n" +
			$"{key("wing_order")}  orders for your wings\n" +
			$"{key("next_wing")}  pick a wing\n" +
			$"{string.Join(" ", Enumerable.Range(1, ship.UtilitySlots).Select(i => key($"utility_{i}")))}  utility items\n") +
			special +
			Words.T($"{key("look_ahead")}  hold: look toward your aim\n" +
			$"{key("zoom_in")}  zoom in\n" +
			$"{key("zoom_out")}  zoom out\n" +
			$"{Words.T(PadSigns.GetName(JoyButton.Start))}  menu\n" +
			$"{key("help")}  hide this");
	}

	private void ToggleHelp()
	{
		_isHelpShown = !_isHelpShown;
		_helpPanel.Visible = _isHelpShown && Run.Encounter != null;
	}

	private void ChangeZoom(float factor)
	{
		_zoomOut = Mathf.Clamp(_zoomOut * factor, 1f, MaxZoomOut);
	}

	// Goes to the next mount with a gun that the player fires, 0 only leaves one
	// without
	private void ChangeWeapon(int step)
	{
		if (OwnShip is not { } ship)
			return;

		int count = ship.Mounts.Count;
		int before = _activeMount;

		SetLinks(ship, step == 0 ? _linked : 0);

		for (int i = 0; i < count; i++)
		{
			_activeMount = Mathf.PosMod(_activeMount + step, count);

			if (IsFired(ship.Mounts[_activeMount]))
				return;

			step = step == 0 ? 1 : step;
		}

		// Nothing to fire, and going around would change it in every tick
		_activeMount = Mathf.Min(before, count - 1);
	}

	public ShipInput ReadInput()
	{
		if (IsInvader)
			return ReadInvaderInput();

		// A controller couldn't turn it on again after a key has turned it off
		if (FightInput.Device == InputDevice.Pad)
			_chargesShield = true;

		// The ship may have other guns than in the last fight
		ChangeWeapon(0);

		// Clicks and keys are for the menu now
		if (_menu.IsOpen)
		{
			return new ShipInput(
				_cruise.GetThrust(Controls, false),
				0f,
				Aim,
				false,
				_activeMount,
				0,
				_chargesShield,
				_special,
				Linked: _linked
			);
		}

		int utilities = 0;
		Vector2 jumpWay = Vector2.Zero;

		for (int i = 0; i < GameData.UtilitySlots; i++)
		{
			if (!Controls.IsPressed($"utility_{i + 1}"))
				continue;

			utilities |= 1 << i;

			if (OwnShip is { } ship && ship.Utilities[i]?.Data.Kind == UtilityKind.Teleport)
				jumpWay = FindJumpWay(ship);
		}

		return new ShipInput(
			_cruise.GetThrust(Controls, true),
			Controls.Turn,
			Aim,
			Controls.IsPressed("fire"),
			_activeMount,
			utilities,
			_chargesShield,
			_special,
			Controls.IsPressed("focus"),
			_linked,
			jumpWay
		);
	}

	// Toward the mouse, or where a controller steers. As a direction, because the ship is already
	// further on the host than here, and a mouse close to it would be on its other side there.
	private Vector2 FindJumpWay(Ship ship)
	{
		if (Controls.FlyWay is var stick && stick != Vector2.Zero)
			return stick.Rotated(ship.Rotation).Normalized();

		Vector2 way = Aim - ship.Position;

		return way.LengthSquared() > 1f ? way.Normalized() : Vector2.Up.Rotated(ship.Rotation);
	}
}
