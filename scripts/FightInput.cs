using System.Linq;
using Godot;

// What the player wants in a fight, no matter if it comes from a mouse and keys or from
// fingers. Whatever needs to know that asks here, and never Input itself.
public static class FightInput
{
	// Fingers instead of a mouse. On a PC "-- --touch" turns it on, to try it out.
	public static bool IsTouch { get; } =
		OS.HasFeature("mobile") || OS.GetCmdlineUserArgs().Contains("--touch");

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
		return Input.IsActionPressed(action) || Touch?.IsPressed(action) == true;
	}

	public static float Thrust => Add(Input.GetAxis("thrust_reverse", "thrust_forward"), Touch?.Thrust ?? 0f);
	public static float Turn => Add(Input.GetAxis("rotate_left", "rotate_right"), Touch?.Turn ?? 0f);

	private static float Add(float keys, float stick) => Mathf.Clamp(keys + stick, -1f, 1f);

	// The point in the arena that the player aims at
	public static Vector2 GetAim(CanvasItem from)
	{
		return IsTouch && Touch != null ? Touch.Aim : from.GetGlobalMousePosition();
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

	// The words about the mouse in each language, and what they are on a touch screen. Longer
	// ones come first.
	private static readonly System.Collections.Generic.Dictionary<string, (string Mouse, string Touch)[]> TouchWords = new()
	{
		["en"] = new[] { ("the mouse", "your aim"), ("your mouse", "your aim"), ("Click", "Tap"), ("click", "tap") },
		["fi"] = new[] { ("hiireen", "tähtäimeen"), ("hiirtä", "tähtäintä"), ("hiiren", "tähtäimen"), ("Klikkaa", "Napauta"), ("klikkaa", "napauta") },
		["fr"] = new[] { ("de la souris", "du viseur"), ("la souris", "le viseur"), ("Cliquez", "Touchez"), ("cliquez", "touchez") },
		["es"] = new[] { ("del ratón", "de la mira"), ("al ratón", "a la mira"), ("el ratón", "la mira"), ("Haz clic", "Toca"), ("haz clic", "toca") }
	};

	// Texts about items talk about the mouse. Also translates it.
	public static string Adapt(string text)
	{
		text = Words.T(text);

		if (!IsTouch || text == null)
			return text;

		foreach (var (mouse, touch) in TouchWords[Words.Language])
			text = text.Replace(mouse, touch);

		return text;
	}
}
