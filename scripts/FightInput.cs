using System.Linq;
using Godot;

public enum InputDevice
{
	Keys,
	Pad,
	Touch
}

// What the player wants in a fight, no matter if it comes from a mouse and keys or from
// fingers. Whatever needs to know that asks here, and never Input itself.
public static class FightInput
{
	// Fingers instead of a mouse. On a PC "-- --touch" turns it on, to try it out.
	public static bool IsTouch { get; } =
		OS.HasFeature("mobile") || OS.GetCmdlineUserArgs().Contains("--touch");

	// What was used last. A mouse belongs to the keys.
	public static InputDevice Device { get; set; } = IsTouch ? InputDevice.Touch : InputDevice.Keys;

	// A ship can be flown right now, and nothing is in front of it. Set by Run in every frame.
	public static bool IsFighting { get; set; }

	// Only there during a run
	public static PadAim Pad { get; set; }

	// Only there during a run on a touch screen
	public static TouchControls Touch { get; set; }

	// The mouse is pressed by the first finger, so it must not fire. Keys still work, for
	// whoever has a keyboard.
	public static void RemoveMouse()
	{
		if (!IsTouch)
			return;

		foreach (var (action, _) in KeyBindings.Actions)
		{
			foreach (InputEventMouseButton button in InputMap.ActionGetEvents(action).OfType<InputEventMouseButton>())
				InputMap.ActionEraseEvent(action, button);
		}
	}

	public static bool IsPressed(string action)
	{
		return Input.IsActionPressed(action) || Touch?.IsPressed(action) == true || (action == "look_ahead" && Gamepad.IsLooking);
	}

	// A controller also presses the actions, but those only know everything or nothing
	public static float Thrust => Device == InputDevice.Pad
		? -Gamepad.FlyStick.Y
		: Add(Input.GetAxis("thrust_reverse", "thrust_forward"), Touch?.Thrust ?? 0f);
	public static float Turn => Device == InputDevice.Pad
		? Gamepad.FlyStick.X
		: Add(Input.GetAxis("rotate_left", "rotate_right"), Touch?.Turn ?? 0f);

	private static float Add(float keys, float stick) => Mathf.Clamp(keys + stick, -1f, 1f);

	// The point in the arena that the player aims at
	public static Vector2 GetAim(CanvasItem from)
	{
		return IsTouch && Touch != null ? Touch.Aim
			: Device == InputDevice.Pad && Pad != null ? Pad.Aim
			: from.GetGlobalMousePosition();
	}

	// Which part of the way from the middle of the screen to its edge, for looking ahead
	public static Vector2 GetLook(CanvasItem from)
	{
		if (Device == InputDevice.Pad)
			return Gamepad.AimStick;

		Vector2 half = from.GetViewportRect().Size / 2f;

		return ((from.GetViewport().GetMousePosition() - half) / half).Clamp(-Vector2.One, Vector2.One);
	}

	// A name for a sentence on a touch screen, see KeyBindings.GetName
	public static string GetTouchName(string action) => action switch
	{
		"thrust_forward" or "thrust_reverse" or "rotate_left" or "rotate_right" => "the left stick",
		"fire" => Settings.AimsByTouch ? "FIRE" : "the right stick",
		"focus" => "FOCUS",
		"ping" => "MARK",
		"wing_order" => "WINGS",
		"link_weapons" => "holding a finger on a gun",
		"next_wing" => "a tap on a hangar",
		"previous_weapon" or "next_weapon" => "a tap on a weapon",
		"ship_special" => "CLOAK",
		"zoom_in" or "zoom_out" => "two fingers",
		"help" => "the menu",
		_ => action.StartsWith("utility_") ? Words.T($"item {action[^1]}") : action
	};

	// The words about the mouse in each language, and what they are without one. Longer ones
	// come first.
	private static readonly System.Collections.Generic.Dictionary<string, (string Mouse, string Aim)[]> AimWords = new()
	{
		["en"] = new[] { ("the mouse", "your aim"), ("your mouse", "your aim") },
		["fi"] = new[] { ("hiireen", "tähtäimeen"), ("hiirtä", "tähtäintä"), ("hiiren", "tähtäimen"), ("hiiri", "tähtäin") },
		["fr"] = new[] { ("de la souris", "du viseur"), ("la souris", "le viseur") },
		["es"] = new[] { ("del ratón", "de la mira"), ("al ratón", "a la mira"), ("el ratón", "la mira") }
	};

	// The same for clicking on a touch screen. A controller has a cursor that clicks.
	private static readonly System.Collections.Generic.Dictionary<string, (string Click, string Tap)[]> TapWords = new()
	{
		["en"] = new[] { ("Click", "Tap"), ("click", "tap") },
		["fi"] = new[] { ("Klikkaa", "Napauta"), ("klikkaa", "napauta") },
		["fr"] = new[] { ("Cliquez", "Touchez"), ("cliquez", "touchez") },
		["es"] = new[] { ("Haz clic", "Toca"), ("haz clic", "toca") }
	};

	// Texts about items talk about the mouse. Also translates it. Always is for the page about
	// a controller, which can be read with a mouse.
	public static string Adapt(string text, bool isAlways = false)
	{
		text = Words.T(text);

		if ((Device == InputDevice.Keys && !isAlways) || text == null)
			return text;

		foreach (var (mouse, aim) in AimWords[Words.Language])
			text = text.Replace(mouse, aim);

		if (!IsTouch)
			return text;

		foreach (var (click, tap) in TapWords[Words.Language])
			text = text.Replace(click, tap);

		return text;
	}
}
