using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The keys that this player has chosen. The normal ones are in project.godot,
// and only the changed ones are saved.
public static class KeyBindings
{
	public const string Section = "keys";

	// What can be changed, with the name that players see. Esc always opens the
	// menu.
	public static readonly (string Action, string Name)[] Actions =
	{
		("thrust_forward", "Fly forward"),
		("thrust_reverse", "Fly backward"),
		("rotate_left", "Turn left"),
		("rotate_right", "Turn right"),
		("fire", "Fire"),
		("focus", "Hold: small weapons at the mouse"),
		("look_ahead", "Hold: look toward the mouse"),
		("ping", "Mark something for the others"),
		("wing_order", "Orders for your wings"),
		("previous_weapon", "Previous weapon"),
		("next_weapon", "Next weapon"),
		("link_weapons", "Link the big guns, or only one"),
		("next_wing", "Pick a wing for the next order"),
		("toggle_shield", "Shield charging on or off"),
		("utility_1", "Utility item 1"),
		("utility_2", "Utility item 2"),
		("utility_3", "Utility item 3"),
		("utility_4", "Utility item 4"),
		("utility_5", "Utility item 5"),
		("ship_special", "What only this ship can do"),
		("zoom_in", "Zoom in"),
		("zoom_out", "Zoom out"),
		("help", "Show the keys")
	};

	// One step of the wheel is too short for everything that is held down
	private static readonly HashSet<string> WheelActions = new()
	{
		"previous_weapon", "next_weapon", "link_weapons", "next_wing", "toggle_shield", "ship_special", "zoom_in", "zoom_out", "help"
	};

	// Also when a controller is used now, or isn't any more, because it has other names
	public static event Action Changed;

	private static readonly Dictionary<string, InputEvent[]> _normal = new();

	// Once, before anything asks for a key
	public static void Load()
	{
		foreach (var (action, _) in Actions)
		{
			_normal[action] = InputMap.ActionGetEvents(action).ToArray();

			InputEvent[] saved = Read(Settings.GetKeys(action));

			if (saved.Length > 0)
				Apply(action, saved);
		}

		FightInput.RemoveMouse();
		PadBindings.Load();
	}

	public static void RefreshNames() => Changed?.Invoke();

	public static InputEvent[] Get(string action) => InputMap.ActionGetEvents(action).ToArray();

	public static void Set(string action, params InputEvent[] events)
	{
		Apply(action, events);
		Settings.SetKeys(action, Write(events));
		Changed?.Invoke();
	}

	// Each gets what the other one had
	public static void Swap(string action, string other)
	{
		InputEvent[] mine = Get(action);

		Set(action, Get(other));
		Set(other, mine);
	}

	public static void Reset(string action)
	{
		Apply(action, _normal[action]);
		Settings.SetKeys(action, "");
		Changed?.Invoke();
	}

	public static bool IsNormal(string action) => Write(Get(action)) == Write(_normal[action]);

	// Whether this can work for that action
	public static bool CanUse(string action, InputEvent @event)
	{
		return !IsWheel(@event) || WheelActions.Contains(action);
	}

	// Another action that already has this key, null when it is free
	public static string FindOther(string action, InputEvent @event)
	{
		string key = Write(@event);

		return Actions
			.Select(entry => entry.Action)
			.FirstOrDefault(other => other != action && Get(other).Any(used => Write(used) == key));
	}

	public static string GetLabel(string action)
	{
		return Actions.First(entry => entry.Action == action).Name;
	}

	// What to press, for example "1 or Space". Short is only the first one.
	public static string GetName(string action, bool isShort = false)
	{
		if (FightInput.IsTouch)
			return Words.T(FightInput.GetTouchName(action));

		return FightInput.Device == InputDevice.Pad ? PadBindings.GetName(action) : GetKeyName(action, isShort);
	}

	// Always the key, for the page where they are changed
	public static string GetKeyName(string action, bool isShort = false)
	{
		string[] names = Get(action).Select(key => Words.T(GetName(key))).ToArray();

		if (names.Length == 0)
			return "–";

		return isShort ? names[0] : string.Join(Words.T(" or "), names);
	}

	// For the squares of the weapon bar, which are small
	public static string GetShortName(string action)
	{
		if (FightInput.IsTouch)
			return Words.T(FightInput.GetTouchName(action));

		if (FightInput.Device == InputDevice.Pad)
			return PadBindings.GetName(action);

		return Get(action).FirstOrDefault() switch
		{
			null => "–",
			InputEventMouseButton { ButtonIndex: MouseButton.Left } => Words.T("LMB"),
			InputEventMouseButton { ButtonIndex: MouseButton.Right } => Words.T("RMB"),
			InputEventMouseButton { ButtonIndex: MouseButton.Middle } => Words.T("MMB"),
			InputEventMouseButton { ButtonIndex: not (MouseButton.WheelUp or MouseButton.WheelDown) } mouse =>
				$"M{(int)mouse.ButtonIndex}",
			InputEvent key => Words.T(GetName(key))
		};
	}

	public static string GetName(InputEvent @event)
	{
		switch (@event)
		{
			case InputEventMouseButton mouse:
				return mouse.ButtonIndex switch
				{
					MouseButton.Left => "Left mouse",
					MouseButton.Right => "Right mouse",
					MouseButton.Middle => "Middle mouse",
					MouseButton.WheelUp => "Wheel up",
					MouseButton.WheelDown => "Wheel down",
					_ => Words.T($"Mouse {(int)mouse.ButtonIndex}")
				};

			case InputEventKey key:
				// What is printed on that key, which depends on the keyboard
				Key printed = DisplayServer.KeyboardGetKeycodeFromPhysical(key.PhysicalKeycode);
				return OS.GetKeycodeString(printed == Key.None ? key.PhysicalKeycode : printed);

			default:
				return "?";
		}
	}

	// Null for everything that can't be used, such as moving the mouse
	public static InputEvent Simplify(InputEvent @event)
	{
		return @event switch
		{
			InputEventKey { Pressed: true, Echo: false } key when key.PhysicalKeycode != Key.None =>
				new InputEventKey { PhysicalKeycode = key.PhysicalKeycode },
			InputEventMouseButton { Pressed: true } mouse =>
				new InputEventMouseButton { ButtonIndex = mouse.ButtonIndex },
			_ => null
		};
	}

	private static bool IsWheel(InputEvent @event)
	{
		return @event is InputEventMouseButton
		{
			ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown or
				MouseButton.WheelLeft or MouseButton.WheelRight
		};
	}

	private static void Apply(string action, InputEvent[] events)
	{
		InputMap.ActionEraseEvents(action);

		foreach (InputEvent @event in events)
			InputMap.ActionAddEvent(action, @event);
	}

	// In the settings a key looks like "key:87" and a mouse button like "mouse:1"
	private static string Write(params InputEvent[] events)
	{
		return string.Join(",", events.Select(@event => @event switch
		{
			InputEventKey key => $"key:{(long)key.PhysicalKeycode}",
			InputEventMouseButton mouse => $"mouse:{(long)mouse.ButtonIndex}",
			_ => ""
		}));
	}

	private static InputEvent[] Read(string text)
	{
		var events = new List<InputEvent>();

		foreach (string part in text.Split(',', StringSplitOptions.RemoveEmptyEntries))
		{
			string[] pieces = part.Split(':');

			// Somebody could have changed the file by hand
			if (pieces.Length != 2 || !long.TryParse(pieces[1], out long code) || code <= 0)
				continue;

			if (pieces[0] == "key")
				events.Add(new InputEventKey { PhysicalKeycode = (Key)code });
			else if (pieces[0] == "mouse")
				events.Add(new InputEventMouseButton { ButtonIndex = (MouseButton)code });
		}

		return events.ToArray();
	}
}
