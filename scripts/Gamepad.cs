using System;
using System.Linq;
using Godot;

// The controllers. The only file that listens to them, and gives what they say to the SeatPad of
// the person who holds one. Without split screen that is always the same one, whatever
// controller is used. Not on phones.
public partial class Gamepad : Node
{
	// The mark of everything that comes from here and not from a real mouse or key
	public const int EventDevice = 77;

	// Checks every screen that opens, and lets made-up controllers through for tests
	public static readonly bool IsChecking =
		OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--pad-check");

	// It can leave the tree and come back
	private const string KnownList = "known_to_gamepad";

	// So far a mouse has to move in one go until it is used again. A table shakes.
	private const float MouseWake = 10f;
	private const ulong MouseRest = 300;

	// In front of all menus
	private const int FrameLayer = 100;

	private float _mouseWay;
	private ulong _mouseMoved;

	// The one for the whole window, null on phones
	public static PadCursor Cursor { get; private set; }

	private static SeatPad Pad => Seats.First.Pad;

	// Gets the next button that is pressed, instead of everything else. Null means that Start
	// was pressed, which never changes. For the options.
	public static Action<PadKey?> Waiting { get; set; }

	// Hears every button of every controller before anybody else, with its device. True when it
	// has used it. For the page where people take their places.
	public static Func<int, JoyButton, bool> Joining { get; set; }

	public override void _Ready()
	{
		if (FightInput.IsTouch)
		{
			SetProcess(false);
			SetProcessInput(false);
			return;
		}

		ProcessMode = ProcessModeEnum.Always;

		// Or every open copy of the game would do the same
		Input.IgnoreJoypadOnUnfocusedApplication = true;

		RemoveNormalButtons();

		Cursor = new PadCursor(IsChecking);
		AddChild(Cursor);

		// Only seen in the menu of split screen
		var layer = new CanvasLayer { Layer = FrameLayer };

		AddChild(layer);
		layer.AddChild(Cursor.CreateFrame());
		Input.JoyConnectionChanged += OnConnectionChanged;
		GetTree().NodeAdded += OnNodeAdded;
	}

	public override void _ExitTree()
	{
		if (Cursor == null)
			return;

		Cursor = null;
		Input.JoyConnectionChanged -= OnConnectionChanged;
		GetTree().NodeAdded -= OnNodeAdded;
	}

	private void OnNodeAdded(Node node)
	{
		// Two people can press a button at the same moment. The focus can only be in one place,
		// and the click of the one who loses it would be lost too.
		if (SplitScreen.Open != null && node is BaseButton button)
			button.FocusMode = Control.FocusModeEnum.None;

		// An open list is a window of its own, and gets everything that is pressed instead of us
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
		if (isConnected)
			return;

		if (SplitScreen.Open is { } split)
			split.LoseDevice((int)device);
		else if (device == Pad.Device)
			Pad.LetGo();
	}

	public override void _Notification(int what)
	{
		// What is let go now is never heard
		if (what != NotificationApplicationFocusOut || Cursor == null)
			return;

		foreach (Seat seat in Seats.All)
			seat.Pad.LetGo();
	}

	public override void _Input(InputEvent @event)
	{
		if (Listen(@event))
			GetViewport().SetInputAsHandled();
		else if (SplitScreen.Open == null && FightInput.Device == InputDevice.Pad && IsFromHand(@event))
		{
			Pad.LetGo();
			SetDevice(InputDevice.Keys);
		}
	}

	private bool IsFromHand(InputEvent @event)
	{
		if (@event is InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true })
			return @event.Device != EventDevice;

		if (@event is not InputEventMouseMotion motion || Cursor.HasMovedItself(motion))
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
		if (!Seats.First.Controls.IsFighting)
			Callable.From(RefreshTexts).CallDeferred();
	}

	public void RefreshTexts()
	{
		GetNode<LobbyManager>("/root/LobbyManager").RefreshTexts();
		GetNode<RunManager>("/root/RunManager").RefreshTexts();
	}

	// Whether it came from a controller
	private bool Listen(InputEvent @event)
	{
		if (@event is not (InputEventJoypadButton or InputEventJoypadMotion) || !IsKnown(@event.Device))
			return false;

		int device = @event.Device;

		if (SplitScreen.Open is { } split)
		{
			// Whoever holds it, or somebody who has no seat
			if (Seats.All.FirstOrDefault(seat => seat.Device == device) is { } seat)
			{
				using (Seats.As(seat))
					Hear(seat.Pad, @event);
			}
			else if (@event is InputEventJoypadButton { Pressed: true } pressed)
				split.HearStranger(device, pressed.ButtonIndex);

			return true;
		}

		if (@event is InputEventJoypadButton { Pressed: true } button && Joining?.Invoke(device, button.ButtonIndex) == true)
		{
			// From now on the page shows what is chosen
			Use(Pad, device);
			return true;
		}

		Hear(Pad, @event);
		return true;
	}

	private void Hear(SeatPad pad, InputEvent @event)
	{
		int device = @event.Device;

		if (@event is InputEventJoypadButton button)
			Press(pad, device, (int)button.ButtonIndex, button.Pressed);
		else if (@event is InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft or JoyAxis.TriggerRight } trigger)
		{
			int number = trigger.Axis == JoyAxis.TriggerLeft ? PadSigns.LeftTrigger : PadSigns.RightTrigger;

			if (pad.HearTrigger(number, trigger.AxisValue) is not { } isPressed || (!isPressed && device != pad.Device))
				return;

			Press(pad, device, number, isPressed);

			// After that, because the first press lets go of everything
			pad.KeepTrigger(number, isPressed);
		}
		else if (@event is InputEventJoypadMotion motion)
		{
			if (Mathf.Abs(motion.AxisValue) >= SeatPad.WakeFrom)
				Use(pad, device);

			if (device == pad.Device)
				pad.OnStick(motion.Axis, motion.AxisValue);
		}
	}

	// The first press may only show where the cursor is
	private void Press(SeatPad pad, int device, int button, bool isPressed)
	{
		bool counts = !isPressed || Use(pad, device) || button == (int)JoyButton.Start;

		if (counts && device == pad.Device)
			pad.OnButton(button, isPressed);
	}

	// Wheels, flight sticks and the like have their buttons anywhere
	private static bool IsKnown(int device) => Input.IsJoyKnown(device) || IsChecking;

	// The one that is used last counts, and the others are ignored until something is pressed
	// there. False when this press is used up.
	private bool Use(SeatPad pad, int device)
	{
		// There everybody has the one that they came with
		if (SplitScreen.Open != null)
			return true;

		if (pad.Device != device)
		{
			pad.LetGo();
			pad.Device = device;

			if (FightInput.Device == InputDevice.Pad)
				KeyBindings.RefreshNames();
		}

		if (FightInput.Device == InputDevice.Pad)
			return true;

		SetDevice(InputDevice.Pad);

		return Seats.First.Controls.IsFighting || Cursor.Begin();
	}

	// =========================
	// ACTIONS
	// =========================

	public static InputEventAction CreateAction(string action, bool isPressed)
	{
		return new InputEventAction { Device = EventDevice, Action = action, Pressed = isPressed };
	}

	public static void SendAction(string action, bool isPressed) => Input.ParseInputEvent(CreateAction(action, isPressed));

	public override void _Process(double delta)
	{
		// Never behind another window, but tests may have none
		bool canMove = GetWindow().HasFocus() || IsChecking;

		if (SplitScreen.Open is { } split)
		{
			SetMouse(split.NeedsMouse);
			Seats.ForAll(seat => seat.Pad.Tick(delta, canMove));
			return;
		}

		bool isUsed = FightInput.Device == InputDevice.Pad;
		bool isFighting = Seats.First.Controls.IsFighting;

		// The aim has a dot of its own
		SetMouse(!isUsed || (!isFighting && !Cursor.IsChoosing));

		if (!isUsed)
			return;

		if (!isFighting && canMove)
			Cursor.Watch(delta);

		Pad.Tick(delta, canMove);
	}

	public static bool IsMouseShown => Input.MouseMode == Input.MouseModeEnum.Visible;

	private static void SetMouse(bool isShown)
	{
		var mode = isShown ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Hidden;

		if (Input.MouseMode != mode)
			Input.MouseMode = mode;
	}
}
