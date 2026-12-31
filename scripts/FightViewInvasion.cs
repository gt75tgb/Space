using System.Linq;
using Godot;

// What an invader sees and does in a fight: they fly an enemy instead of a ship of the party.
// While they have none, the camera looks at the ones that they could take over.
public partial class FightView
{
	// Seconds that the camera stays where the own enemy was lost, so that they can see why
	private const double LossTime = 1.6;

	// Seconds that the key is held to leave the own enemy
	private const double LeaveTime = 1.5;

	// How fast the camera goes to another enemy
	private const float SwitchSpeed = 7f;
	private const double SwitchTime = 0.7;

	private InvasionScreen _offer;
	private InvaderBar _invaderBar;

	private Enemy _candidate;
	private long _lastFlown;
	private double _lossLeft;
	private double _switchLeft;
	private double _leaveHeld;

	public bool IsInvader => !IsShared && _runManager?.IsInvader(PlayerId) == true;

	// Null for the party, and while they fly nothing
	public Enemy OwnEnemy => IsInvader ? Run.FindFlown(PlayerId) : null;

	// What this player flies, on either side
	public Node2D OwnBody => OwnShip ?? (Node2D)OwnEnemy;

	// What they could take over right now
	public Enemy Candidate => IsInstanceValid(_candidate) ? _candidate : null;

	public bool CanTakeOver => Candidate != null && Run.TakeOverIn <= 0.0 && !Run.IsPaused && !Run.HasResult;

	// How far the key for leaving has been held, from 0 to 1
	public float LeaveProgress => (float)Mathf.Clamp(_leaveHeld / LeaveTime, 0.0, 1.0);

	private bool IsChoosing => _offer != null;

	private void PrepareInvader()
	{
		_invaderBar = new InvaderBar(this) { Visible = false };
		_hud.AddChild(_invaderBar);
		_hud.MoveChild(_invaderBar, _bottomGroup.GetIndex() + 1);

		var marks = new InvaderMarks(this);

		if (_part != null)
			marks.VisibilityLayer = _part.OwnLayer;

		AddChild(marks);
	}

	private void ForgetInvader()
	{
		_offer = null;
		_candidate = null;
		_lastFlown = 0;
		_lossLeft = 0.0;
		_switchLeft = 0.0;
		_leaveHeld = 0.0;
	}

	// =========================
	// CHOOSING
	// =========================

	// The page is gone again when the list of enemies comes
	public void ShowOffer()
	{
		SetFightHud(false);
		_statusLabel.Text = "";
		_offer = new InvasionScreen();

		// The one of the other pages is behind the arena, which is there already. On phones it
		// is only stars, so there has to be something dark behind them.
		foreach (Control ground in new Control[] { new ColorRect { Color = RenderingServer.GetDefaultClearColor() }, new Backdrop() })
		{
			ground.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			ground.MouseFilter = Control.MouseFilterEnum.Ignore;
			_screens.AddChild(ground);
		}

		_screens.AddChild(SheetView.Wrap(_offer));
	}

	private void CloseOffer()
	{
		if (_offer == null)
			return;

		foreach (Node child in _screens.GetChildren())
		{
			_screens.RemoveChild(child);
			child.QueueFree();
		}

		_offer = null;
		SetFightHud(true);
	}

	// =========================
	// EVERY FRAME
	// =========================

	private void TickInvader(double delta)
	{
		Enemy own = OwnEnemy;

		if (own != null)
		{
			if (own.Id != _lastFlown)
				_switchLeft = SwitchTime;

			_lastFlown = own.Id;
			_lossLeft = LossTime;
			_candidate = null;
		}
		else
		{
			_lossLeft -= delta;
			_lastFlown = 0;

			if (_lossLeft <= 0.0)
				KeepCandidate();
		}

		HoldToLeave(own, delta);

		Node2D seen = own ?? Candidate ?? (_lossLeft > 0.0 ? null : FindSomethingToWatch());

		MoveInvaderCamera(seen, delta);
		_invaderBar.Show(own);
	}

	// The closest one, for as long as nobody else takes it
	private void KeepCandidate()
	{
		if (Run.AreInvadersOut || Run.HasResult)
		{
			_candidate = null;
			return;
		}

		if (Candidate is { } last && Run.FreeEnemies.Contains(last))
			return;

		_candidate = Run.FreeEnemies.MinBy(enemy => enemy.Position.DistanceSquaredTo(ViewCenter));
		_switchLeft = SwitchTime;
	}

	// In a fight without invaders, or when none is left
	private Node2D FindSomethingToWatch()
	{
		return Run.Ships.FirstOrDefault(ship => !ship.IsHidden) ??
			(Node2D)Run.Enemies.FirstOrDefault(enemy => enemy.IsAlive && enemy.Counts);
	}

	// The camera glides to another one, and stays right on it after that
	private void MoveInvaderCamera(Node2D seen, double delta)
	{
		_switchLeft -= delta;

		if (seen == null || Run.HasBeatenBoss)
		{
			MoveCamera(null, delta);
			return;
		}

		if (_switchLeft > 0.0)
		{
			ViewCenter = ViewCenter.Lerp(seen.Position, 1f - Mathf.Exp(-SwitchSpeed * (float)delta));
			MoveCamera(null, delta);
			return;
		}

		MoveCamera(seen, delta);
	}

	private void HoldToLeave(Enemy own, double delta)
	{
		bool isHeld = own != null && CanControl && !Run.IsPaused && Controls.IsPressed("ship_special");

		if (!isHeld)
		{
			_leaveHeld = 0.0;
			return;
		}

		// Only once for every press
		if (_leaveHeld < LeaveTime && _leaveHeld + delta >= LeaveTime)
			_runManager.Fly(0);

		_leaveHeld += delta;
	}

	private string DescribeForInvader(string goal)
	{
		if (Run.AreInvadersOut)
			return Words.T($"This fight is only for the party. You fly again in the next one\n{goal:raw}");

		return Words.T($"Stop the party. This is what they are here for:\n{goal:raw}");
	}

	// =========================
	// KEYS
	// =========================

	// Goes through everything that nobody flies, from the left to the right
	public void ChangeCandidate(int step)
	{
		if (Candidate == null)
			return;

		Enemy[] free = Run.FreeEnemies.OrderBy(enemy => enemy.Position.X).ToArray();

		if (free.Length == 0)
			return;

		int index = System.Array.IndexOf(free, Candidate);

		_candidate = free[Mathf.PosMod(index + step, free.Length)];
		_switchLeft = SwitchTime;
		Sounds.Play(Sound.Click);
	}

	public void TakeCandidate()
	{
		if (CanTakeOver)
			_runManager.Fly(Candidate.Id);
	}

	private void HandleInvaderKey(InputEvent @event)
	{
		if (@event.IsActionPressed("next_weapon"))
			ChangeCandidate(1);
		else if (@event.IsActionPressed("previous_weapon"))
			ChangeCandidate(-1);
		else if (@event.IsActionPressed("fire") && OwnEnemy == null && !_menu.IsOpen && !FightInput.IsTouch)
			TakeCandidate();
		else if (@event.IsActionPressed("wing_order"))
			OrderInvaderWings(Aim);
		else if (@event.IsActionPressed("ping"))
			SendPing(Aim);
		else if (@event.IsActionPressed("help"))
			ToggleHelp();
		else if (@event.IsActionPressed("zoom_in"))
			ChangeZoom(1f / ZoomStep);
		else if (@event.IsActionPressed("zoom_out"))
			ChangeZoom(ZoomStep);
	}

	// At the ship that they point at, and otherwise back to protect their own
	public void OrderInvaderWings(Vector2 place)
	{
		if (OwnEnemy is not HangarShip own || Run.IsPaused || Run.HasResult)
			return;

		Ship target = Run.Ships
			.Where(ship => !ship.IsHidden && ship.GlobalPosition.DistanceTo(place) - ship.Radius < OrderReach)
			.MinBy(ship => ship.GlobalPosition.DistanceTo(place));

		_runManager.OrderWings(-1, target?.OwnerId ?? own.Id);
		Sounds.Play(Sound.Ping);
	}

	private ShipInput ReadInvaderInput()
	{
		// Nothing is held while the menu is open, or while they still choose
		if (!CanControl)
			return new ShipInput(0f, 0f, Aim, false, 0, 0, true);

		return new ShipInput(Controls.Thrust, Controls.Turn, Aim, Controls.IsPressed("fire"), 0, 0, true);
	}

	private void ShowInvaderHelp()
	{
		static string Key(string action) => KeyBindings.GetName(action, true);

		string fly = FightInput.Device == InputDevice.Pad
			? Words.T(Settings.HasPadSwapped ? "Right stick  fly, in every direction\nLeft stick  aim\n" : "Left stick  fly, in every direction\nRight stick  aim\n")
			: Words.T($"{Key("thrust_forward")}/{Key("thrust_reverse")}/{Key("rotate_left")}/{Key("rotate_right")}  fly up, down, left and right\n");

		_helpLabel.Text = fly +
			Words.T($"{Key("fire")}  hold: attack\n" +
			$"It turns and aims like it always does, so stand still for a good shot\n" +
			$"{Key("wing_order")}  orders for the wings of a carrier\n" +
			$"{Key("ship_special")}  hold: leave it and take another one\n" +
			$"{Key("ping")}  mark for the other invaders\n" +
			$"{Key("zoom_in")}/{Key("zoom_out")}  zoom\n" +
			$"{Key("help")}  hide this");
	}
}
