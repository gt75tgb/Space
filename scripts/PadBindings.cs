using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// A button of a controller. The second set are the same buttons while another one is held,
// because there are more actions than buttons.
public readonly record struct PadKey(int Button, bool IsSecond = false);

// Which button of a controller does what in a fight, like KeyBindings for the keys. They are
// never in the input map: Gamepad sends the actions. Menus always have the same buttons.
public static class PadBindings
{
	// Only controllers have these two
	public const string KeepFlying = "keep_flying";
	public const string Second = "second_buttons";

	public const string NextWeapon = "next_weapon";

	private const string SecondMark = "second:";

	// Holding the one for the next weapon links the big guns (SeatPad). The shield charging can't
	// be turned off with a controller, the user doesn't want it there.
	private static readonly (string Action, PadKey Key)[] Normal =
	{
		("fire", new(PadSigns.RightTrigger)),
		("focus", new(PadSigns.LeftTrigger)),
		(NextWeapon, new((int)JoyButton.RightShoulder)),
		("previous_weapon", new((int)JoyButton.RightShoulder, true)),
		("utility_1", new((int)JoyButton.A)),
		("utility_2", new((int)JoyButton.X)),
		("utility_3", new((int)JoyButton.B)),
		("utility_4", new((int)JoyButton.Y)),
		("utility_5", new((int)JoyButton.A, true)),
		(Second, new((int)JoyButton.LeftShoulder)),
		("ship_special", new((int)JoyButton.RightStick)),
		(KeepFlying, new((int)JoyButton.LeftStick)),
		("ping", new((int)JoyButton.DpadUp)),
		("wing_order", new((int)JoyButton.DpadRight)),
		("next_wing", new((int)JoyButton.DpadLeft)),
		("zoom_in", new((int)JoyButton.DpadUp, true)),
		("zoom_out", new((int)JoyButton.DpadDown, true)),
		("help", new((int)JoyButton.Back))
	};

	public static IEnumerable<string> Actions => Normal.Select(entry => entry.Action);

	private static readonly Dictionary<string, PadKey> _keys = new();

	// Once, before anybody presses something
	public static void Load()
	{
		InputMap.AddAction(KeepFlying);

		foreach (var (action, key) in Normal)
			_keys[action] = Read(Settings.GetPadButton(action)) ?? key;
	}

	public static PadKey Get(string action) => _keys[action];

	public static void Set(string action, PadKey key)
	{
		_keys[action] = key;
		Settings.SetPadButton(action, IsNormal(action) ? "" : Write(key));
		KeyBindings.RefreshNames();
	}

	// The other one gets what this one had. The one for the second set only works alone, so
	// whatever used the new one together with it has to follow too.
	public static void Swap(string action, PadKey key, string other)
	{
		PadKey before = _keys[action];

		if (action == Second || other == Second)
		{
			// Both ways it is only about the button and not about the set
			foreach (string used in Actions.Where(used => used != action && _keys[used].Button == key.Button).ToArray())
				Set(used, _keys[used] with { Button = before.Button });
		}
		else
			Set(other, before);

		Set(action, key);
	}

	public static void Reset(string action) => Set(action, GetNormal(action));

	public static bool IsNormal(string action) => _keys[action] == GetNormal(action);

	public static PadKey GetNormal(string action) => Normal.First(entry => entry.Action == action).Key;

	// Another action that already has this button, null when it is free. The one for the second
	// set can't do anything else, also not together with itself.
	public static string FindOther(string action, PadKey key)
	{
		return Actions.FirstOrDefault(other => other != action &&
			(_keys[other] == key || ((action == Second || other == Second) && _keys[other].Button == key.Button)));
	}

	// Without one in the second set the normal one counts, so that holding that button doesn't
	// stop anybody from firing
	public static string Find(int button, bool isSecond)
	{
		return (isSecond ? FindExact(new PadKey(button, true)) : null) ?? FindExact(new PadKey(button));
	}

	private static string FindExact(PadKey key) => Actions.FirstOrDefault(action => action != Second && _keys[action] == key);

	public static string GetLabel(string action) => action switch
	{
		KeepFlying => "Keep flying, or stop that",
		Second => "Hold: second set, look at aim",
		NextWeapon => "Next weapon, hold: link guns",
		_ => KeyBindings.GetLabel(action)
	};

	// Translated, for example "LB+X"
	public static string GetName(string action) => action switch
	{
		"thrust_forward" or "thrust_reverse" or "rotate_left" or "rotate_right" =>
			Words.T(Settings.HasPadSwapped ? "Right stick" : "Left stick"),
		"look_ahead" => GetName(Get(Second)),
		"link_weapons" => GetName(Get(NextWeapon)),
		_ => _keys.TryGetValue(action, out PadKey key) ? GetName(key) : "–"
	};

	public static string GetName(PadKey key)
	{
		string name = Words.T(PadSigns.GetName(key.Button));

		return key.IsSecond ? $"{Words.T(PadSigns.GetName(Get(Second).Button))}+{name}" : name;
	}

	private static string Write(PadKey key) => (key.IsSecond ? SecondMark : "") + key.Button;

	private static PadKey? Read(string text)
	{
		bool isSecond = text.StartsWith(SecondMark);

		return int.TryParse(isSecond ? text[SecondMark.Length..] : text, out int button) && button >= 0
			? new PadKey(button, isSecond)
			: null;
	}
}
