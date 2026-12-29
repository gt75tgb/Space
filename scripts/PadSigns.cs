using System;
using System.Linq;
using Godot;

// What the buttons of the controller are called that is used now, or by whoever is meant in
// split screen (Seats.Current). Godot only knows their places: the lowest of the four on the right is always JoyButton.A, whatever is printed on it.
public static class PadSigns
{
	// Triggers are no buttons for Godot, but they are for us
	public const int LeftTrigger = 100;
	public const int RightTrigger = 101;

	private enum PadKind
	{
		Xbox,
		PlayStation,
		Nintendo
	}

	private const int Sony = 0x054c;
	private const int Nintendo = 0x057e;

	// By the name of the controller, because asking for all of it takes longer
	private static readonly System.Collections.Generic.Dictionary<string, PadKind> _kinds = new();

	private static PadKind Kind
	{
		get
		{
			int device = Seats.Current.Pad.Device;

			if (device < 0)
				return PadKind.Xbox;

			string name = Input.GetJoyName(device);

			return _kinds.TryGetValue(name, out PadKind known) ? known : _kinds[name] = Find(device, name);
		}
	}

	private static PadKind Find(int device, string name)
	{
		Godot.Collections.Dictionary info = Input.GetJoyInfo(device);
		int vendor = info.TryGetValue("vendor_id", out Variant id) && int.TryParse(id.AsString(), out int number) ? number : 0;

		bool Has(params string[] words) => words.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));

		return vendor == Sony || Has("playstation", "ps3", "ps4", "ps5", "dualshock", "dualsense") ? PadKind.PlayStation
			: vendor == Nintendo || Has("nintendo", "switch", "joy-con") ? PadKind.Nintendo
			: PadKind.Xbox;
	}

	public static string GetName(JoyButton button) => GetName((int)button);

	// In English, whoever shows it translates it
	public static string GetName(int button) => button switch
	{
		LeftTrigger => Pick("LT", "L2", "ZL"),
		RightTrigger => Pick("RT", "R2", "ZR"),
		(int)JoyButton.A => Pick("A", "Cross", "B"),
		(int)JoyButton.B => Pick("B", "Circle", "A"),
		(int)JoyButton.X => Pick("X", "Square", "Y"),
		(int)JoyButton.Y => Pick("Y", "Triangle", "X"),
		(int)JoyButton.Back => Pick("View", "Create", "-"),
		(int)JoyButton.Start => Pick("Menu button", "Options button", "+"),
		(int)JoyButton.LeftStick => Pick("LS", "L3", "LS"),
		(int)JoyButton.RightStick => Pick("RS", "R3", "RS"),
		(int)JoyButton.LeftShoulder => Pick("LB", "L1", "L"),
		(int)JoyButton.RightShoulder => Pick("RB", "R1", "R"),
		(int)JoyButton.DpadUp => "D-pad up",
		(int)JoyButton.DpadDown => "D-pad down",
		(int)JoyButton.DpadLeft => "D-pad left",
		(int)JoyButton.DpadRight => "D-pad right",
		(int)JoyButton.Touchpad => "Touchpad",
		_ => "B" + button
	};

	// Beside tabs that these two buttons go through
	public static Label CreateTabHint(int size)
	{
		Label hint = Popup.CreateLabel($"{GetName(JoyButton.LeftShoulder)} / {GetName(JoyButton.RightShoulder)}", size, UiStyle.Quiet);

		hint.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
		return hint;
	}

	private static string Pick(string xbox, string playStation, string nintendo) => Kind switch
	{
		PadKind.PlayStation => playStation,
		PadKind.Nintendo => nintendo,
		_ => xbox
	};
}
