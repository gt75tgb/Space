using System.Collections.Generic;
using System.Linq;
using Godot;

// What one person holds on their controller, and what that does: in a fight its buttons press the
// same actions as the keys (PadBindings), and pages get a cursor from it (PadCursor). Gets
// everything from the Gamepad.
//
// Without split screen the actions go through Godot, as if they were keys. In split screen they
// only count for this seat, and its view gets them.
public class SeatPad
{
	// A stick has to be pushed this far to say that the controller is used now, because many
	// never come back to the middle completely
	public const float WakeFrom = 0.5f;

	// Seconds until a direction that is held jumps again, and from then on
	private const double FirstRepeat = 0.35;
	private const double NextRepeat = 0.11;

	private static readonly Dictionary<int, Vector2I> Directions = new()
	{
		[(int)JoyButton.DpadUp] = Vector2I.Up,
		[(int)JoyButton.DpadDown] = Vector2I.Down,
		[(int)JoyButton.DpadLeft] = Vector2I.Left,
		[(int)JoyButton.DpadRight] = Vector2I.Right
	};

	// A trigger is pressed from the first number on, and let go below the second one
	private const float TriggerFrom = 0.5f;
	private const float TriggerUntil = 0.35f;

	// The same for the stick that flies, for whatever only wants to know if it was pushed
	private const float PushFrom = 0.3f;
	private const float PushUntil = 0.2f;

	// The button for the second set also looks ahead, but not when it is only there for a
	// moment to press another one with it
	private const ulong LookAfter = 250;

	private readonly Seat _seat;

	private Vector2 _left;
	private Vector2 _right;
	private int _heldWay = -1;
	private double _repeatIn;

	// Where the stick is pushed on a page without a cursor, and when that begins and ends
	private Vector2I _stickWay;
	private const float StepFrom = 0.55f;
	private const float StepUntil = 0.35f;

	// What is held in a fight, and which action that was when it was pressed. The four ways of
	// the stick have numbers below 0.
	private readonly Dictionary<int, string> _pressed = new();
	private readonly HashSet<int> _triggers = new();
	private ulong? _secondSince;

	// The button for the next weapon does that when it is let go, because held for longer it links
	// the big guns instead. -1 when it isn't held, or has already done that.
	private int _weaponButton = -1;
	private ulong _weaponSince;

	// Seconds until the page has changed for whoever has just taken the shared cursor
	private const double HandOverTime = 0.06;

	// Every button that is down, also those that do nothing
	private readonly HashSet<int> _down = new();

	private float _rumble;
	private ulong _rumbleEnd;

	public SeatPad(Seat seat) => _seat = seat;

	// The one that was used last, -1 before the first one. In split screen it never changes by
	// itself.
	public int Device { get; set; } = -1;

	private PadCursor Cursor => SplitScreen.Open?.Find(_seat)?.Cursor ?? Gamepad.Cursor;

	private bool IsInMenu => !_seat.Controls.IsFighting;

	// What the sticks say in a fight, from the dead zone to the edge
	public Vector2 FlyStick => StickAim.Straighten(GetStick(!Settings.HasPadSwapped));
	public Vector2 AimStick => GetStick(Settings.HasPadSwapped);

	public bool IsLooking =>
		_secondSince is { } since && !IsInMenu && Time.GetTicksMsec() - since >= LookAfter;

	private Vector2 GetStick(bool isLeft) => IsInMenu ? Vector2.Zero : Shape(isLeft ? _left : _right);

	// Nothing in the middle, and never more than its edge
	private static Vector2 Shape(Vector2 stick)
	{
		float length = stick.Length();
		float zone = Settings.PadDeadZone;

		return length <= zone ? Vector2.Zero : stick / length * Mathf.Min((length - zone) / (1f - zone), 1f);
	}

	// =========================
	// WHAT COMES IN
	// =========================

	public void OnStick(JoyAxis axis, float value)
	{
		switch (axis)
		{
			case JoyAxis.LeftX:
				_left.X = value;
				break;
			case JoyAxis.LeftY:
				_left.Y = value;
				break;
			case JoyAxis.RightX:
				_right.X = value;
				break;
			case JoyAxis.RightY:
				_right.Y = value;
				break;
		}
	}

	// It reports every small move, but is only pressed once. Null when nothing has changed.
	public bool? HearTrigger(int button, float value)
	{
		bool wasPressed = _triggers.Contains(button);
		bool isPressed = value >= (wasPressed ? TriggerUntil : TriggerFrom);

		return isPressed == wasPressed ? null : isPressed;
	}

	public void KeepTrigger(int button, bool isPressed)
	{
		if (isPressed)
			_triggers.Add(button);
		else
			_triggers.Remove(button);
	}

	public void OnButton(int button, bool isPressed)
	{
		if (button == PadBindings.Get(PadBindings.Second).Button)
			_secondSince = isPressed ? Time.GetTicksMsec() : null;

		if (isPressed)
			_down.Add(button);
		else
			_down.Remove(button);

		// Everywhere, or it would be held down for ever when a menu has opened or closed
		if (!isPressed)
		{
			LetGoOf(button);
			return;
		}

		if (Gamepad.Waiting is { } waiting)
			waiting(button == (int)JoyButton.Start ? null : new PadKey(button, _secondSince != null && button != PadBindings.Get(PadBindings.Second).Button));
		else if (button == (int)JoyButton.Start)
			OpenMenu();
		else if (IsInMenu)
			PressInMenu(button);
		else if (PadBindings.Find(button, _secondSince != null) is { } action)
			PressAction(button, action);
	}

	public void LetGo()
	{
		_left = _right = Vector2.Zero;
		_heldWay = -1;
		_stickWay = Vector2I.Zero;
		_secondSince = null;
		_triggers.Clear();
		_down.Clear();
		ReleaseActions();
		Cursor?.Release(_seat, MouseButton.Left);
		Cursor?.Release(_seat, MouseButton.Right);
	}

	private void LetGoOf(int button)
	{
		if (button == (int)JoyButton.A)
			Cursor.Release(_seat, MouseButton.Left);
		else if (button == (int)JoyButton.X)
			Cursor.Release(_seat, MouseButton.Right);
		else if (button == _heldWay)
			_heldWay = -1;

		ReleaseAction(button);
	}

	// =========================
	// PAGES
	// =========================

	private void PressInMenu(int button)
	{
		bool isNew = !Cursor.IsOf(_seat);

		if (!Cursor.Take(_seat))
			return;

		// The page still shows what the one before could do, for example that they are done
		if (isNew && (JoyButton)button is JoyButton.A or JoyButton.X)
		{
			PressLater(Cursor, button);
			return;
		}

		if (Directions.TryGetValue(button, out Vector2I way))
		{
			_heldWay = button;
			_repeatIn = FirstRepeat;
			Cursor.Jump(way);
			return;
		}

		switch ((JoyButton)button)
		{
			case JoyButton.A:
				Cursor.Press(MouseButton.Left);
				break;
			case JoyButton.X:
				Cursor.Press(MouseButton.Right);
				break;
			case JoyButton.B:
				Cursor.GoBack();
				break;
			case JoyButton.LeftShoulder when Cursor.IsChoosing:
				Cursor.StepTab(-1);
				break;
			case JoyButton.RightShoulder when Cursor.IsChoosing:
				Cursor.StepTab(1);
				break;
		}
	}

	private void PressLater(PadCursor cursor, int button)
	{
		MouseButton click = button == (int)JoyButton.A ? MouseButton.Left : MouseButton.Right;

		cursor.GetTree().CreateTimer(HandOverTime).Timeout += () =>
		{
			if (!GodotObject.IsInstanceValid(cursor) || !cursor.IsInsideTree() || !cursor.IsOf(_seat))
				return;

			using (Seats.As(_seat))
			{
				cursor.Press(click);

				if (!_down.Contains(button))
					cursor.Release(_seat, click);
			}
		};
	}

	// Closes it too, but what is open in front of it first
	private void OpenMenu()
	{
		if (!Cursor.Take(_seat) || Cursor.Menu is not { } menu)
			return;

		if (menu.IsOpen)
			Cursor.GoBack();
		else
			menu.Open();
	}

	private void MoveCursor(double delta)
	{
		if (Cursor.IsChoosing)
			StepWithStick();
		else
		{
			Vector2 stick = Shape(_left);

			_stickWay = Vector2I.Zero;

			if (stick != Vector2.Zero && Cursor.Take(_seat))
				Cursor.Move(stick, delta);
		}

		if (_heldWay < 0 && _stickWay == Vector2I.Zero)
			return;

		_repeatIn -= delta;

		if (_repeatIn > 0.0)
			return;

		_repeatIn = NextRepeat;

		if (Cursor.Take(_seat))
			Cursor.Jump(_heldWay >= 0 ? Directions[_heldWay] : _stickWay);
	}

	// Like the D-pad
	private void StepWithStick()
	{
		Vector2I way = FindStickWay();

		if (way == _stickWay)
			return;

		_stickWay = way;
		_repeatIn = FirstRepeat;

		if (way != Vector2I.Zero && Cursor.Take(_seat))
			Cursor.Jump(way);
	}

	private Vector2I FindStickWay()
	{
		// Whoever is on their way in one direction doesn't change it by a small slip
		if (_stickWay != Vector2I.Zero && _left.Dot(_stickWay) >= StepUntil && _left.Normalized().Dot(_stickWay) > 0.6f)
			return _stickWay;

		if (_left.Length() < StepFrom)
			return Vector2I.Zero;

		return Mathf.Abs(_left.X) > Mathf.Abs(_left.Y)
			? new Vector2I(Mathf.Sign(_left.X), 0)
			: new Vector2I(0, Mathf.Sign(_left.Y));
	}

	// =========================
	// FIGHTS
	// =========================

	// Only right in split screen. Without it the actions are pressed for the whole game.
	public bool IsHeld(string action) => _pressed.ContainsValue(action);

	private void PressAction(int button, string action)
	{
		if (action == PadBindings.NextWeapon)
		{
			_weaponButton = button;
			_weaponSince = Time.GetTicksMsec();
			return;
		}

		_pressed[button] = action;
		SendAction(action, true);
	}

	private void ReleaseAction(int button)
	{
		if (button == _weaponButton)
		{
			_weaponButton = -1;

			if (!IsInMenu)
				TapAction(PadBindings.NextWeapon);
		}

		if (_pressed.Remove(button, out string action))
			SendAction(action, false);
	}

	private void TapAction(string action)
	{
		SendAction(action, true);
		SendAction(action, false);
	}

	private void WatchWeaponButton()
	{
		if (_weaponButton < 0 || Time.GetTicksMsec() - _weaponSince < HoldButton.HoldTime * 1000.0)
			return;

		_weaponButton = -1;
		TapAction("link_weapons");
	}

	private void ReleaseActions()
	{
		_weaponButton = -1;

		foreach (int button in _pressed.Keys.ToArray())
			ReleaseAction(button);
	}

	private void SendAction(string action, bool isPressed)
	{
		if (!Seats.IsSplit)
			Gamepad.SendAction(action, isPressed);
		else
			SplitScreen.Open?.Find(_seat)?.Push(Gamepad.CreateAction(action, isPressed), _seat);
	}

	// For pressing twice to keep flying, and for whoever explains the controls. How far it is
	// pushed is in FlyStick.
	private void WatchPush(int way, string action, float push)
	{
		bool wasPushed = _pressed.ContainsKey(way);
		bool isPushed = push > (wasPushed ? PushUntil : PushFrom);

		if (isPushed && !wasPushed)
			PressAction(way, action);
		else if (!isPushed && wasPushed)
			ReleaseAction(way);
	}

	// Weak ones never end a strong one early
	public void Rumble(float strength, float seconds)
	{
		if (Device < 0 || FightInput.Device != InputDevice.Pad || !Settings.HasRumble || strength <= 0.05f)
			return;

		ulong now = Time.GetTicksMsec();

		if (now < _rumbleEnd && strength < _rumble)
			return;

		strength = Mathf.Min(strength, 1f);
		_rumble = strength;
		_rumbleEnd = now + (ulong)(seconds * 1000f);
		Input.StartJoyVibration(Device, strength, strength * strength, seconds);
	}

	// Every frame while a controller is used. Never moves the cursor behind another window.
	public void Tick(double delta, bool canMoveCursor)
	{
		if (IsInMenu)
		{
			ReleaseActions();

			if (canMoveCursor)
				MoveCursor(delta);

			return;
		}

		WatchWeaponButton();

		Vector2 fly = FlyStick;

		// A stick that still flies when a page opens has to come back first
		_stickWay = FindStickWay();
		_heldWay = -1;
		WatchPush(-1, "thrust_forward", -fly.Y);
		WatchPush(-2, "thrust_reverse", fly.Y);
		WatchPush(-3, "rotate_left", -fly.X);
		WatchPush(-4, "rotate_right", fly.X);
	}
}
