using System.Linq;
using Godot;

// Something that they have left behind, whoever they were
public sealed record Clue(string Name, string Text);

// What the first ones have left behind, see concepts/story/STORY.md. In every sector one of
// these drifts through a fight (ClueSite), and whoever reads it has it in the logbook. They
// come in a fixed order, because they tell a story: strange things first, then that they
// could turn back time, and at the very end who they were. The place in the list is what
// gets saved, so never move one.
public static class Clues
{
	public const int PerSector = 7;

	// The last one only shows up at the Loom, for somebody who has all the others
	public const int LastOne = 3 * PerSector;

	// How many the host needs for the Echo weapons and the Relic is in the data of those
	// (NeedsClues). What they give when there is nothing new to read, as a part of the hull.
	public const float PatchPart = 0.1f;

	public static readonly string[] Places = { "The human worlds", "The stone front", "The nests" };

	public static readonly Clue[] All =
	{
		// What people have dug up. Nobody knows what it means.
		new("The cup",
			"A cup of white china, older than the star it was found at. It is still warm. The museum has written: purpose unknown. Somebody has written below that: tea?"),
		new("The step",
			"One step of a staircase, worn down in the middle. It takes three hundred years of feet to do that. There is nothing above it and nothing below it, and there never was."),
		new("No dust",
			"The farmers plough around it. In four hundred years no dust has ever settled on it. The children say that is because it hasn't happened yet."),
		new("Rows of five",
			"Eleven thousand scratches, in rows of five. A professor has proved that they count days. A student asked why it is always the same day, and got a bad mark."),
		new("The deep layer",
			"The deeper they dug, the newer it looked. The report ends there, because the money did."),
		new("Number 9,114",
			"A piece of a ship, with a number: 9,114. In the rock below it lies 9,115. Everybody thinks that they were counting down."),
		new("Return to sender",
			"A customs form from the first year of the Accord. One stone, small and gray, always a bit warm. Not accepted. The address of the sender is behind the last star of the rim."),

		// What stone remembers. At the end of these it is clear that they came from later.
		new("The first sound",
			"Lithoids are named after the first sound that they have kept. The oldest one of all was called Footsteps."),
		new("In that order",
			"There is a song about everybody who has ever come here. About them it says that they left, and then that they came. We asked again. It says: in that order."),
		new("The chairs",
			"A hall below the rock, with ninety thousand chairs. Below it is one with nine hundred, and below that a room with nine. At the bottom there is one chair, and it looks at the door."),
		new("One word",
			"The lithoids have kept a word that was said to them before they could hear. It means either \"sorry\" or \"again\"."),
		new("The lamp",
			"It lights up when somebody comes close. It has no battery. \"It borrows the light from later,\" says the engineer, and then she goes for a walk."),
		new("Three pictures",
			"Burned into the stone: a city, and something that falls on it. Next to it the same picture, without the thing that falls. Next to that the same picture, without the city."),
		new("The list",
			"A machine sweeps the same rock, again and again. It has a list of mornings to which somebody has gone back. Nearly all of them are crossed out. The last one is yours."),

		// What they have written themselves. Whoever reads closely knows it before the end.
		new("First page",
			"We had lost, and we had a machine that turns back the day. You would have done it too."),
		new("Second page",
			"We came nine days too late. So we built a better one, and went back further. It worked. Something else was lost instead."),
		new("A page with a stain",
			"Every time some of us stayed, because they liked it there. We should have counted them. The stain is coffee. There is one with the same shape on the table in your galley."),
		new("About the machines",
			"A morning that you leave stays open. So we built the Caretakers, who close it from the outside. They are good machines. They don't ask who is still in there, and they don't know us any more."),
		new("A page about rain",
			"There is nobody before us any more. We have looked. There are oceans, and it rains. They will say that we were the first. We were the last, and only walked the wrong way."),
		new("Past the last star",
			"We have put it to sleep, and carry it to where nobody goes. Only somebody who can't bear a loss would fly that far. That is exactly who shouldn't find it. We know them quite well."),
		new("The last page",
			"If you read this, it is awake, and you are nine days late. A ship leaves a morning open. A voice doesn't. We only understood that when there was nobody left to call. The name below it is scratched out."),

		// At the Loom
		new("The name",
			"The same page once more, and here nobody has scratched it out. It says: Longsight. Below it all of you have signed, in your own hands, only older. The ink is older than the star.")
	};

	public static int Found => Enumerable.Range(0, All.Length).Count(Progress.HasClue);
	public static bool HasAll => Found == All.Length;

	// The next one for this player, -1 when there is nothing new. Who has all of a sector gets
	// what is still missing from those before it.
	public static int FindNext(int sector, bool isAtLoom)
	{
		sector = Mathf.Clamp(sector, 0, Places.Length - 1);

		int found = Enumerable.Range(sector * PerSector, PerSector)
			.Concat(Enumerable.Range(0, sector * PerSector))
			.Where(clue => !Progress.HasClue(clue))
			.DefaultIfEmpty(-1)
			.First();

		return found < 0 && isAtLoom && !Progress.HasClue(LastOne) ? LastOne : found;
	}

	// How many clues open the next thing, 0 when there is nothing left
	public static int GetNextUnlock(int found)
	{
		return GameData.Items.Select(item => item.NeedsClues)
			.Concat(GameData.Ships.Ships.Select(ship => ship.NeedsClues))
			.Where(needed => needed > found)
			.DefaultIfEmpty(0)
			.Min();
	}

	// The text, over whatever screen is open, and then what it has opened
	public static void Open(Node parent, Clue clue)
	{
		var rows = new VBoxContainer();
		Label text = Popup.CreateLabel(clue.Text, 17, Colors.White);

		text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		text.HorizontalAlignment = HorizontalAlignment.Center;
		text.CustomMinimumSize = new Vector2(560f, 100f);
		rows.AddThemeConstantOverride("separation", 10);
		rows.AddChild(text);

		Label count = Popup.CreateLabel(Words.T($"Clue {Found} of {All.Length}, see the logbook"), 14, UiStyle.Quiet);

		count.HorizontalAlignment = HorizontalAlignment.Center;
		rows.AddChild(count);
		Popup.Open(parent, clue.Name, rows).Closed += () => ShowUnlocks(parent);
	}

	// Each only once, also when the run ended before it could be shown
	private static void ShowUnlocks(Node parent)
	{
		if (!GodotObject.IsInstanceValid(parent) || !parent.IsInsideTree())
			return;

		int needed = GetNextUnlock(Progress.ShownClueUnlocks);

		if (needed == 0 || needed > Found || Unlock.FindForClues(needed) is not { } unlock)
			return;

		Progress.ShownClueUnlocks = needed;
		UnlockPopup.Open(parent, needed, unlock).Closed += () => ShowUnlocks(parent);
	}
}
