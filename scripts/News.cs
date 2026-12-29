using System;
using System.Linq;
using Godot;

// One page that explains something new. The ID is what gets saved, so it must
// never change, and a new page needs one that was never used.
public sealed record NewsPage(string Id, string Title, Func<string> Text, Func<Control> CreatePicture)
{
	// About something that phones and controllers don't have
	public bool IsOnlyForKeys { get; init; }
}

// Explains what is new when the game starts, every page only once. What was
// shown is in Progress, which stays on the PC when the game is deleted.
public static class News
{
	// In the order in which they are shown
	private static readonly NewsPage[] Pages =
	{
		new(
			"shield_switch",
			"Turning off the shield charging",
			() => Words.T($"Pressing {KeyBindings.GetKeyName("toggle_shield")} stops shield regeneration. " +
				$"This can be useful in situations where you need all power for your weapons. " +
				$"Press it again to charge the shield."),
			() => new ShieldSwitchPicture()
		)
		{
			IsOnlyForKeys = true
		},
		new(
			"life_indicators",
			"Hull, shield and armor",
			() => "Hits go through the shield first, then the armor, then the hull. " +
				"Without hull a ship is destroyed. " +
				"The bars of others only show up once they are damaged.",
			() => new LifeIndicatorPicture()
		),
		new(
			"wings",
			"Hangars and wings",
			() => Words.T($"Hangars have small fighters or bombers that fly by themselves. " +
				$"With {KeyBindings.GetName("wing_order", true)} you tell them whom to attack or defend. ") +
				(FightInput.IsTouch
					? "Tap a hangar instead, and the order is only for that one."
					: Words.T($"With more than one, {KeyBindings.GetName("next_wing", true)} picks the wing for the next order.")),
			() => new WingOrderPicture()
		)
	};

	// Coming back from the lobby isn't a start
	private static bool _wasAsked;

	public static void ShowNew(Node parent)
	{
		if (_wasAsked)
			return;

		_wasAsked = true;

		NewsPage[] pages = Pages
			.Where(page => !Progress.HasSeen(page.Id) && !(page.IsOnlyForKeys && FightInput.Device != InputDevice.Keys))
			.ToArray();

		if (pages.Length > 0)
			NewsPages.Open(parent, pages);
	}
}
