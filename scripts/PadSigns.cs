using System;
using System.Linq;
using Godot;

// What the buttons of the controller are called that is used now. Godot only knows their
// places: the lowest of the four on the right is always JoyButton.A, whatever is printed on it.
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

	private static PadKind _kind;

	public static void Look(int device)
	{
		string name = Input.GetJoyName(device);
		Godot.Collections.Dictionary info = Input.GetJoyInfo(device);
		int vendor = info.TryGetValue("vendor_id", out Variant id) && int.TryParse(id.AsString(), out int number) ? number : 0;

		bool Has(params string[] words) => words.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));

		_kind = vendor == Sony || Has("playstation", "ps3", "ps4", "ps5", "dualshock", "dualsense") ? PadKind.PlayStation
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

	private static string Pick(string xbox, string playStation, string nintendo) => _kind switch
	{
		PadKind.PlayStation => playStation,
		PadKind.Nintendo => nintendo,
		_ => xbox
	};
}
