using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The controller. The only file that listens to one: in a fight its buttons press the same
// actions as the keys (PadBindings), and menus get a cursor from it (PadCursor), so that nearly
// nothing else has to know about it. Not on phones.
public partial class Gamepad : Node
{
	// The mark of everything that comes from here and not from a real mouse or key
	public const int EventDevice = 77;

	// A stick has to be pushed this far to say that the controller is used now, because many
	// never come back to the middle completely
	private const float WakeFrom = 0.5f;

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

	// Checks every screen that opens, and lets made-up controllers through for tests
	private static readonly bool IsChecking =
		OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--pad-check");

	// It can leave the tree and come back
	private const string KnownList = "known_to_gamepad";

	// A trigger is pressed from the first number on, and let go below the second one
	private const float TriggerFrom = 0.5f;
	private const float TriggerUntil = 0.35f;

	// The same for the stick that flies, for whatever only wants to know if it was pushed
	private const float PushFrom = 0.3f;
	private const float PushUntil = 0.2f;

	// The button for the second set also looks ahead, but not when it is only there for a
	// moment to press another one with it
	private const ulong LookAfter = 250;

	// So far a mouse has to move in one go until it is used again. A table shakes.
	private const float MouseWake = 10f;
	private const ulong MouseRest = 300;

	private static Gamepad _own;

	private PadCursor _cursor;
	private Vector2 _left;
	private Vector2 _right;
	private int _heldWay = -1;
	private double _repeatIn;
	private float _mouseWay;
	private ulong _mouseMoved;

	// The one that was used last. The others are ignored until something is pressed there.
	private int _device = -1;

	// What is held in a fight, and which action that was when it was pressed. The four ways of
	// the stick have numbers below 0.
	private readonly Dictionary<int, string> _pressed = new();
	private readonly HashSet<int> _triggers = new();
	private ulong? _secondSince;

	private float _rumble;
	private ulong _rumbleEnd;

	private static bool IsInMenu => !FightInput.IsFighting;

	// Gets the next button that is pressed, instead of everything else. Null means that Start
	// was pressed, which never changes. For the options.
	public static Action<PadKey?> Waiting { get; set; }

	// What the sticks say in a fight, from the dead zone to the edge
	public static Vector2 FlyStick => StickAim.Straighten(GetStick(!Settings.HasPadSwapped));
	public static Vector2 AimStick => GetStick(Settings.HasPadSwapped);

	public static bool IsLooking =>
		_own?._secondSince is { } since && FightInput.IsFighting && Time.GetTicksMsec() - since >= LookAfter;

	private static Vector2 GetStick(bool isLeft)
	{
		return _own == null || IsInMenu ? Vector2.Zero : Shape(isLeft ? _own._left : _own._right);
	}

	// Nothing in the middle, and never more than its edge
	private static Vector2 Shape(Vector2 stick)
	{
		float length = stick.Length();
		float zone = Settings.PadDeadZone;

		return length <= zone ? Vector2.Zero : stick / length * Mathf.Min((length - zone) / (1f - zone), 1f);
	}

	public override void _Ready()
	{
		if (FightInput.IsTouch)
		{
			SetProcess(false);
			SetProcessInput(false);
			return;
		}

		_own = this;
		ProcessMode = ProcessModeEnum.Always;

		// Or every open copy of the game would do the same
		Input.IgnoreJoypadOnUnfocusedApplication = true;

		RemoveNormalButtons();

		_cursor = new PadCursor(IsChecking);
		AddChild(_cursor);
		Input.JoyConnectionChanged += OnConnectionChanged;
		GetTree().NodeAdded += OnNodeAdded;
	}

	public override void _ExitTree()
	{
		if (_cursor == null)
			return;

		Input.JoyConnectionChanged -= OnConnectionChanged;
		GetTree().NodeAdded -= OnNodeAdded;
	}

	// An open list is a window of its own, and gets everything that is pressed instead of us
	private void OnNodeAdded(Node node)
	{
		if (node is not PopupMenu list || list.HasMeta(KnownList))
			return;

		list.SetMeta(KnownList, true);
		list.WindowInput += @event => Listen(@event);
	}

	// Godot moves its focus with the D-pad and the left stick, and then two things would move
	private static void RemoveNormalButtons()
	{
		foreach (StringName action in InputMap.GetActions())
		{
			foreach (InputEvent used in InputMap.ActionGetEvents(action))
			{
				if (used is InputEventJoypadButton or InputEventJoypadMotion)
					InputMap.ActionEraseEvent(action, used);
			}
		}
	}

	private void OnConnectionChanged(long device, bool isConnected)
	{
		if (!isConnected && device == _device)
			LetGo();
	}

	public override void _Notification(int what)
	{
		// What is let go now is never heard
		if (what == NotificationApplicationFocusOut && _cursor != null)
			LetGo();
	}

	private void LetGo()
	{
		_left = _right = Vector2.Zero;
		_heldWay = -1;
		_secondSince = null;
		_triggers.Clear();
		ReleaseActions();
		_cursor.Release(MouseButton.Left);
		_cursor.Release(MouseButton.Right);
	}

	public override void _Input(InputEvent @event)
	{
		if (Listen(@event))
			GetViewport().SetInputAsHandled();
		else if (FightInput.Device == InputDevice.Pad && IsFromHand(@event))
		{
			LetGo();
			SetDevice(InputDevice.Keys);
		}
	}

	private bool IsFromHand(InputEvent @event)
	{
		if (@event is InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true })
			return @event.Device != EventDevice;

		if (@event is not InputEventMouseMotion motion || _cursor.HasMovedItself(motion))
			return false;

		ulong now = Time.GetTicksMsec();

		_mouseWay = now - _mouseMoved > MouseRest ? 0f : _mouseWay;
		_mouseWay += motion.Relative.Length();
		_mouseMoved = now;
		return _mouseWay >= MouseWake;
	}

	// Texts name the buttons of what is used now
	private void SetDevice(InputDevice device)
	{
		FightInput.Device = device;
		_mouseWay = 0f;
		KeyBindings.RefreshNames();

		// Screens build their lists again then, so not before the cursor knows where it is
		if (IsInMenu)
			Callable.From(RefreshTexts).CallDeferred();
	}

	private void RefreshTexts()
	{
		GetNode<LobbyManager>("/root/LobbyManager").RefreshTexts();
		GetNode<RunManager>("/root/RunManager").RefreshTexts();
	}

	// Whether it came from a controller
	private bool Listen(InputEvent @event)
	{
		if (@event is not (InputEventJoypadButton or InputEventJoypadMotion) || !IsKnown(@event.Device))
			return false;

		if (@event is InputEventJoypadButton button)
			Hear(button.Device, (int)button.ButtonIndex, button.Pressed);
		else if (@event is InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft or JoyAxis.TriggerRight } trigger)
			HearTrigger(trigger);
		else if (@event is InputEventJoypadMotion motion)
		{
			if (Mathf.Abs(motion.AxisValue) >= WakeFrom)
				Use(motion.Device);

			if (motion.Device == _device)
				OnStick(motion.Axis, motion.AxisValue);
		}

		return true;
	}

	// The first press may only show where the cursor is
	private void Hear(int device, int button, bool isPressed)
	{
		bool counts = !isPressed || Use(device) || button == (int)JoyButton.Start;

		if (counts && device == _device)
			OnButton(button, isPressed);
	}

	// It reports every small move, but is only pressed once
	private void HearTrigger(InputEventJoypadMotion motion)
	{
		int button = motion.Axis == JoyAxis.TriggerLeft ? PadSigns.LeftTrigger : PadSigns.RightTrigger;
		bool wasPressed = _triggers.Contains(button);
		bool isPressed = motion.AxisValue >= (wasPressed ? TriggerUntil : TriggerFrom);

		if (isPressed == wasPressed || (!isPressed && motion.Device != _device))
			return;

		Hear(motion.Device, button, isPressed);

		// After that, because the first press lets go of everything
		if (isPressed)
			_triggers.Add(button);
		else
			_triggers.Remove(button);
	}

	// Wheels, flight sticks and the like have their buttons anywhere
	private static bool IsKnown(int device) => Input.IsJoyKnown(device) || IsChecking;

	// False when this press is used up
	private bool Use(int device)
	{
		if (_device != device)
		{
			LetGo();
			PadSigns.Look(device);

			if (FightInput.Device == InputDevice.Pad)
				KeyBindings.RefreshNames();
		}

		_device = device;

		if (FightInput.Device == InputDevice.Pad)
			return true;

		SetDevice(InputDevice.Pad);

		return !IsInMenu || _cursor.Begin();
	}

	private void OnStick(JoyAxis axis, float value)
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

	private void OnButton(int button, bool isPressed)
	{
		if (button == PadBindings.Get(PadBindings.Second).Button)
			_secondSince = isPressed ? Time.GetTicksMsec() : null;

		// Everywhere, or it would be held down for ever when a menu has opened or closed
		if (!isPressed)
		{
			LetGoOf(button);
			return;
		}

		if (Waiting != null)
			Waiting(button == (int)JoyButton.Start ? null : new PadKey(button, _secondSince != null && button != PadBindings.Get(PadBindings.Second).Button));
		else if (button == (int)JoyButton.Start)
			OpenMenu();
		else if (IsInMenu)
			PressInMenu(button);
		else if (PadBindings.Find(button, _secondSince != null) is { } action)
			PressAction(button, action);
	}

	private void LetGoOf(int button)
	{
		if (button == (int)JoyButton.A)
			_cursor.Release(MouseButton.Left);
		else if (button == (int)JoyButton.X)
			_cursor.Release(MouseButton.Right);
		else if (button == _heldWay)
			_heldWay = -1;

		ReleaseAction(button);
	}

	private void PressInMenu(int button)
	{
		if (Directions.TryGetValue(button, out Vector2I way))
		{
			_heldWay = button;
			_repeatIn = FirstRepeat;
			_cursor.Jump(way);
			return;
		}

		switch ((JoyButton)button)
		{
			case JoyButton.A:
				_cursor.Press(MouseButton.Left);
				break;
			case JoyButton.X:
				_cursor.Press(MouseButton.Right);
				break;
			case JoyButton.B:
				_cursor.GoBack();
				break;
		}
	}

	// Closes it too, but what is open in front of it first
	private void OpenMenu()
	{
		var menu = GetNode<PauseMenu>("/root/PauseMenu");

		if (menu.IsOpen)
			_cursor.GoBack();
		else
			menu.Open();
	}

	// =========================
	// FIGHTS
	// =========================

	private void PressAction(int button, string action)
	{
		_pressed[button] = action;
		SendAction(action, true);
	}

	private void ReleaseAction(int button)
	{
		if (_pressed.Remove(button, out string action))
			SendAction(action, false);
	}

	private void ReleaseActions()
	{
		foreach (int button in _pressed.Keys.ToArray())
			ReleaseAction(button);
	}

	public static void SendAction(string action, bool isPressed)
	{
		Input.ParseInputEvent(new InputEventAction { Device = EventDevice, Action = action, Pressed = isPressed });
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
	public static void Rumble(float strength, float seconds)
	{
		if (_own == null || FightInput.Device != InputDevice.Pad || !Settings.HasRumble || strength <= 0.05f)
			return;

		ulong now = Time.GetTicksMsec();

		if (now < _own._rumbleEnd && strength < _own._rumble)
			return;

		strength = Mathf.Min(strength, 1f);
		_own._rumble = strength;
		_own._rumbleEnd = now + (ulong)(seconds * 1000f);
		Input.StartJoyVibration(_own._device, strength, strength * strength, seconds);
	}

	public override void _Process(double delta)
	{
		bool isUsed = FightInput.Device == InputDevice.Pad;

		// The aim has a dot of its own
		var mouse = isUsed && FightInput.IsFighting ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;

		if (Input.MouseMode != mouse)
			Input.MouseMode = mouse;

		if (!isUsed)
			return;

		if (IsInMenu)
		{
			ReleaseActions();
			MoveCursor(delta);
			return;
		}

		Vector2 fly = FlyStick;

		_heldWay = -1;
		WatchPush(-1, "thrust_forward", -fly.Y);
		WatchPush(-2, "thrust_reverse", fly.Y);
		WatchPush(-3, "rotate_left", -fly.X);
		WatchPush(-4, "rotate_right", fly.X);
	}

	private void MoveCursor(double delta)
	{
		// Never behind another window, but tests may have none
		if (!GetWindow().HasFocus() && !IsChecking)
			return;

		_cursor.Watch(delta);

		Vector2 stick = Shape(_left);

		if (stick != Vector2.Zero)
			_cursor.Move(stick, delta);

		if (_heldWay < 0)
			return;

		_repeatIn -= delta;

		if (_repeatIn > 0.0)
			return;

		_repeatIn = NextRepeat;
		_cursor.Jump(Directions[_heldWay]);
	}
}
