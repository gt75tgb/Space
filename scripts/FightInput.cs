using System.Linq;
using Godot;

public enum InputDevice
{
	Keys,
	Pad,
	Touch
}

// What one person wants in a fight, no matter if it comes from a mouse and keys, a controller or
// from fingers. Whatever needs to know that asks here, and never Input itself. There is one for
// every Seat, and what is static counts for all of them.
public class FightInput
{
	private readonly Seat _seat;

	public FightInput(Seat seat) => _seat = seat;

	// Fingers instead of a mouse. On a PC "-- --touch" turns it on, to try it out.
	public static bool IsTouch { get; } =
		OS.HasFeature("mobile") || OS.GetCmdlineUserArgs().Contains("--touch");

	// What was used last. A mouse belongs to the keys.
	public static InputDevice Device { get; set; } = IsTouch ? InputDevice.Touch : InputDevice.Keys;

	// A ship can be flown right now, and nothing is in front of it. Set by the FightView in every
	// frame.
	public bool IsFighting { get; set; }

	// Only there during a run
	public PadAim Pad { get; set; }

	// Only there during a run on a touch screen
	public TouchControls Touch { get; set; }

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

	public bool IsPressed(string action)
	{
		if (Seats.IsSplit)
			return _seat.Pad.IsHeld(action) || (action == "look_ahead" && _seat.Pad.IsLooking);

		return Input.IsActionPressed(action) || Touch?.IsPressed(action) == true || (action == "look_ahead" && _seat.Pad.IsLooking);
	}

	// A controller also presses the actions, but those only know everything or nothing
	public float Thrust => Device == InputDevice.Pad
		? -_seat.Pad.FlyStick.Y
		: Add(Input.GetAxis("thrust_reverse", "thrust_forward"), Touch?.Thrust ?? 0f);
	public float Turn => Device == InputDevice.Pad
		? _seat.Pad.FlyStick.X
		: Add(Input.GetAxis("rotate_left", "rotate_right"), Touch?.Turn ?? 0f);

	// Where the stick that flies is pushed: up is forward and not up on the screen. Zero without a
	// controller.
	public Vector2 FlyWay => Device == InputDevice.Pad ? _seat.Pad.FlyStick : Vector2.Zero;

	private static float Add(float keys, float stick) => Mathf.Clamp(keys + stick, -1f, 1f);

	// The point in the arena that the player aims at
	public Vector2 GetAim(CanvasItem from)
	{
		return IsTouch && Touch != null ? Touch.Aim
			: Device == InputDevice.Pad && Pad != null ? Pad.Aim
			: from.GetGlobalMousePosition();
	}

	// Which part of the way from the middle of the screen to its edge, for looking ahead
	public Vector2 GetLook(CanvasItem from)
	{
		if (Device == InputDevice.Pad)
			return _seat.Pad.AimStick;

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

	// And in split screen, where there is nothing to click with
	private static readonly System.Collections.Generic.Dictionary<string, (string Click, string Press)[]> ChooseWords = new()
	{
		["en"] = new[] { ("Click on", "Select"), ("Click", "Select"), ("click", "select") },
		["fi"] = new[] { ("Klikkaa", "Paina"), ("klikkaa", "paina") },
		["fr"] = new[] { ("Cliquez", "Appuyez"), ("cliquez", "appuyez") },
		["es"] = new[] { ("Haz clic", "Pulsa"), ("haz clic", "pulsa") }
	};

	// What works in another way with a controller, and not only with another word for the mouse
	private static readonly System.Collections.Generic.Dictionary<string, string> PadTexts = new()
	{
		["Jumps 450 px toward the mouse"] = "Jumps 450 px the way you steer"
	};

	// Texts about items talk about the mouse. Also translates it. Always is for the page about
	// a controller, which can be read with a mouse.
	public static string Adapt(string text, bool isAlways = false)
	{
		if (Device == InputDevice.Pad && text != null && PadTexts.TryGetValue(text, out string other))
			text = other;

		text = Words.T(text);

		if ((Device == InputDevice.Keys && !isAlways) || text == null)
			return text;

		foreach (var (mouse, aim) in AimWords[Words.Language])
			text = text.Replace(mouse, aim);

		if (!IsTouch && !Seats.IsSplit)
			return text;

		foreach (var (click, tap) in (IsTouch ? TapWords : ChooseWords)[Words.Language])
			text = text.Replace(click, tap);

		return text;
	}
}
