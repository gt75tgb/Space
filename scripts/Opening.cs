using System;

// What has happened before the first run. Everybody reads it once, over the first map, and
// again in the logbook if they like. Every run starts on this day, see Endings.
public static class Opening
{
	public const string Title = "Day 4,018";

	// Over the map, until the party has left for the first stop of a run
	public const string Greeting = "Day 4,018. \"Welcome home, Longsight.\"";

	private static readonly EndingPage[] Pages =
	{
		new(
			"Eleven years ago you flew out past the last star of the rim, to find the one thing that the Accord couldn't build. " +
			"Now it lies in your hold. It is small and gray, and always a bit warm.\n\n" +
			"You are bringing home the end of the war.",
			() => new HomePicture()
		),
		new(
			"Gate Eleven lets you through, and every channel is empty. The war ended nine days ago.\n\n" +
			"The Skarn have broken the front, and Meridian has fallen in one night. It was a city that could fly, and ninety " +
			"million people lived in it. Every world from here to the core belongs to the Skarn now.",
			() => new FallenPicture()
		),
		new(
			"But they don't know what they have won. Far behind their nests, at the black hole Ananke, hangs the Loom, and in the " +
			"middle of it waits Daybreak, a machine that can turn back time. Only one part of it is missing. You have it.\n\n" +
			"\"Then we go and put it in,\" somebody says on the radio. It is strange. You could have sworn that you had heard " +
			"that before.",
			() => new LoomPicture()
		)
	};

	public static EndingPages Create(Action onClosed) => new(Title, Pages, onClosed);
}
