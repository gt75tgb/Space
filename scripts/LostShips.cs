using System;
using System.Linq;
using Godot;

// One of the forty-one ships of the Accord that stayed behind when Meridian fell
public sealed record LostShip(string Name, string Story);

// All of them, with what is left of their stories. In every run a piece of one of them
// drifts through a fight (LostWreck), and whoever reads its name has it in the logbook. The
// place in the list is what gets saved, so only add new texts, never move them.
public static class LostShips
{
	// The light of Daybreak has touched her. She isn't found in a fight, but in the event
	// "First the names".
	public const int MorningDebt = 0;
	public const int ReadingEvent = 17;

	public static readonly LostShip[] All =
	{
		new("Morning Debt",
			"The light of Daybreak has touched her. She was lost nine days ago, and she is forty years old."),
		new("Long Patience",
			"The ship of the admiral. Her last order was to hold until the last transport is away, and the one before it was to save some coffee."),
		new("First Lantern",
			"She flew ahead of the transports, so that they could see where they were going. Her lamp still turns when something comes close."),
		new("Quiet Harbor",
			"A hospital ship with four hundred beds. She left the city three times, with nine hundred on board. The fourth time she was empty."),
		new("Second Opinion",
			"Her captain voted against all of it, and was the first to report ready."),
		new("Winter Orchard",
			"There were apple trees in her cargo hold. She gave their place to children, and only took the seeds."),
		new("Halfway Home",
			"Her crew had two days left until their leave. The board with the days still says two."),
		new("Honest Mistake",
			"She was never supposed to be there. Somebody had typed her number instead of another one."),
		new("Small Mercy",
			"The smallest of them, with a crew of six. Their table is still set for seven."),
		new("Paper Crown",
			"A prince of some moon paid for her, to have his name in the history books. It isn't in any."),
		new("Seven Sisters",
			"There were eight on board. They never said which of them wasn't one."),
		new("Loud Neighbor",
			"She carried the biggest radio ever built. She turned it to full power, so that the Skarn would follow her and nobody else."),
		new("Borrowed Light",
			"Her engine came from another ship, her guns from a third one. Every part of her had been lost before."),
		new("Last Word",
			"The captain wrote home every evening. The final letter ends in the middle of a joke."),
		new("Blue Hour",
			"Her clocks stopped nine seconds before the attack began. Nobody can say how she knew."),
		new("Grandfather's Watch",
			"The oldest hull of the fleet. She creaked so much that the crew gave her a vote."),
		new("Good Company",
			"She had a band on board. On the last tape they play until the end. The lithoids in the crew have kept it, so it still comes out of the walls."),
		new("Empty Pocket",
			"The crew had sold everything to be allowed on board. Then they gave their places away, and stayed."),
		new("Next of Kin",
			"She carried the letters of those who stayed behind. All of them were delivered. She had gone back for more."),
		new("Steady Hand",
			"Her pilot had never scratched a ship in thirty years. The hull has a single mark, exactly in the middle."),
		new("Third Winter",
			"She had enough food for three years. When she was found after nine days, all of it was eaten."),
		new("Open Question",
			"Full of professors who had built Daybreak. The last log has forty answers, and all of them are crossed out."),
		new("Salt and Iron",
			"Miners, who only came along for the pay. They stayed the longest, their engine was warm for a week."),
		new("Kind Regards",
			"She was built to deliver mail. The bags are still sealed, and somebody has watered the plants."),
		new("Bright Side",
			"The crew painted her yellow to annoy the admiral. The paint has held better than the steel."),
		new("Common Ground",
			"Half of her crew were Unsung. Nobody at home was told. They held the door for longer than anybody else."),
		new("Unsent Letter",
			"In the captain's drawer lies an order to turn around, signed and dated. It was never given."),
		new("Old Acquaintance",
			"She had met the keeper of Gate Eleven long before that day. There is a photo of both of them, and one of them is laughing."),
		new("Nine Lives",
			"She had already been lost eight times. The ship's cat is not on the list of the dead."),
		new("Distant Drum",
			"Her crew kept time with a drum when the engines were off. The stone around her has the same rhythm now."),
		new("Fair Warning",
			"She was the first to believe the nine seconds. She repeated them on every channel, until she had no voice left."),
		new("Evening Class",
			"A school ship, with thirty cadets. They had passed their exam that morning, and nobody had told them yet."),
		new("Warm Welcome",
			"Her doors were welded shut from the outside. All of her crew had already left by then, through the roof."),
		new("Plain Speaking",
			"The recorder still works. It says: \"They aren't angry. They are happy.\""),
		new("Second Breakfast",
			"The cook wrote the log, because everybody else was busy. It is mostly about soup, until the last page."),
		new("Sleeping Dog",
			"She flew without lights and without a sound, and got further than any other. You are not supposed to know that."),
		new("Safe Bet",
			"Two of her crew had bet on the day when you would come home. The money is still under a cup."),
		new("Loose Thread",
			"There is a rope tied to her, very long and cut at the end. It leads toward the Loom."),
		new("Better Weather",
			"Every day somebody wrote the weather into her log. On the last page it says: singing."),
		new("Mother of Pearl",
			"The stone grew around her so slowly that they had time to plant flowers between the plates."),
		new("Late Arrival",
			"She came an hour after the battle, and found nobody. She could have left. She waited for you.")
	};

	// Null for -1, which means none of them
	public static string GetName(int index) => index >= 0 && index < All.Length ? All[index].Name : null;

	// The story, over whatever screen is open
	public static void Open(Node parent, LostShip ship)
	{
		int found = Enumerable.Range(0, All.Length).Count(Progress.HasFound);
		var rows = new VBoxContainer();
		Label story = Popup.CreateLabel(ship.Story, 17, Colors.White);

		story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		story.HorizontalAlignment = HorizontalAlignment.Center;
		story.CustomMinimumSize = new Vector2(560f, 78f);
		rows.AddThemeConstantOverride("separation", 10);
		rows.AddChild(story);

		Label count = Popup.CreateLabel(Words.T($"One of the forty-one. You have found {found} of them, see the logbook"), 14, UiStyle.Quiet);

		count.HorizontalAlignment = HorizontalAlignment.Center;
		rows.AddChild(count);
		Popup.Open(parent, ship.Name, rows);
	}

	// One of them for a run, but never the Morning Debt. In a daily run a new one every day
	// until all of them had a turn, and otherwise one that this player hasn't found yet.
	public static int Pick(Random random, int dailyDate)
	{
		int[] others = Enumerable.Range(1, All.Length - 1).ToArray();

		if (dailyDate > 0)
		{
			var day = new DateTime(dailyDate / 10000, dailyDate / 100 % 100, dailyDate % 100);
			int turn = (int)(day - DateTime.UnixEpoch).TotalDays;

			DailyRun.CreateRandom(turn / others.Length, (int)SeedUse.WreckNames).Shuffle(others);
			return others[turn % others.Length];
		}

		int[] missing = others.Where(index => !Progress.HasFound(index)).ToArray();

		if (missing.Length > 0)
			others = missing;

		return others[random.Next(others.Length)];
	}
}
