using System;
using Godot;

// The ways that a run can end. The number is what gets saved, so only add new ones at the
// end.
public enum Ending
{
	// After the Capital ship, after the Ring, and after both bosses of NG+10
	Capital,
	Ring,
	Count
}

public sealed record EndingPage(string Text, Func<EndingPicture> CreatePicture);

// The short stories after the last boss. In all of them Daybreak turns back time to the day
// when the party came home, see concepts/story/STORY.md. In the last one there is also
// light for a warning, and for the name of a single ship.
public static class Endings
{
	public static readonly Ending[] All = Enum.GetValues<Ending>();

	public static string GetTitle(Ending ending) => ending switch
	{
		Ending.Capital => "The city that could fly",
		Ending.Ring => "Soon",
		_ => "Nine seconds"
	};

	// Before it was seen
	public static string GetHint(Ending ending) => ending switch
	{
		Ending.Capital => "Win a run against the Capital ship",
		Ending.Ring => "Win a run against the Ring",
		_ => Words.T($"Win a run with NG+{RunRules.MaxLevel}")
	};

	// Every run ends in the same morning. For the whole party the same one of them.
	private const string WonLine = "Daybreak fires. For nine seconds there is no time at all. Then it is day 4,018.";

	private static readonly string[] LostLines =
	{
		"The last thing you see is fire. The first thing you see is a gate. Day 4,018.",
		"Somebody is still calling your name when it is morning again.",
		"It is still warm, and it doesn't let go. It never does.",
		"You wake up with your hand on a switch that you haven't reached yet.",
		"Somewhere a Skarn finds a wreck that nobody has lost.",
		"\"Welcome home, Longsight,\" says the gate, very softly."
	};

	// Above the numbers of the last screen
	public static string GetLastLine(RunState state) =>
		state.IsWon ? WonLine : LostLines[Mathf.PosMod(state.RunId, LostLines.Length)];

	// Of a run that was won. An arena has no story.
	public static Ending? Find(RunState state)
	{
		if (!state.IsWon || state.IsArena)
			return null;

		if (state.Rules.HasTwoBosses)
			return Ending.Count;

		return GameData.GetEncounter(state.EncounterId).SceneName == "RingEncounter.tscn" ? Ending.Ring : Ending.Capital;
	}

	// The called ship is the one of the forty-one that was found in this run, null for none
	public static EndingPage[] GetPages(Ending ending, string calledShip) => ending switch
	{
		Ending.Capital => new EndingPage[]
		{
			new(
				"When the fires are out, you fly along the wreck. Below the black shell of the Skarn there are windows. Behind the " +
				"windows there are streets, and a tram that still waits at its stop.\n\n" +
				"It was never a warship. You have found Meridian.",
				() => new WreckPicture()
			),
			new(
				"The Queen lies where the council used to sit. She is dying, and it doesn't seem to bother her.\n\n" +
				"\"We have won,\" she says, with all of her voices at once. \"Every world, and every star. You are nine days late. " +
				"What is left that you could take from us?\"\n\n" +
				"You look past her, at the mirrors. \"Nine days,\" somebody says.",
				() => new QueenPicture()
			),
			new(
				"The Keystone slides in as if it knew the way. Eleven million mirrors turn, and all the light of Ananke falls on a " +
				"single point. You give Daybreak one date: the first day of the war.\n\n" +
				"The universe holds its breath. In front of you a gate opens, and a voice as deep as a quarry says: " +
				"\"Welcome home, Longsight. You are nine days late.\"",
				() => new GatePicture(0)
			)
		},
		Ending.Ring => new EndingPage[]
		{
			new(
				"The Eye goes out, and behind it lies Daybreak. The Skarn have put a gun into it, and hung their eggs around it, " +
				"because it is warm there. On the door somebody from the Accord has written HEATING, so that nobody would ever ask.\n\n" +
				"Nobody ever did.",
				() => new EyePicture()
			),
			new(
				"Between the plans lie letters from the front. \"We need ships.\" \"We need shells.\" \"We are still here.\" There are " +
				"four thousand of them, all from the lithoids, and all of them have the same stamp: SOON.\n\n" +
				"So this is what the war was lost for.",
				() => new LetterPicture()
			),
			new(
				"The place for the Keystone should be new. But it is worn smooth, like a step that many people have walked on. In the " +
				"wall next to it there are scratches, in rows of five. You know the hand. It is yours.\n\n" +
				"For a while nobody says anything. Then you put the Keystone in, make one more scratch, and turn the key. " +
				"This time it has to be worth it.",
				() => new CountPicture()
			)
		},
		_ => new EndingPage[]
		{
			new(
				"This time there is nobody left who could stop you, and so for once you have time to think.\n\n" +
				"A ship can't go back further than the day on which the Keystone woke up. The engineers didn't know that, because they " +
				"never had one. That is why you are always late. But a voice weighs nothing. A voice could get there in time.",
				() => new LoomPicture()
			),
			new(
				Words.T("The Loom has light for nine seconds. You take the microphone, and notice that you know the words already. Every " +
				"refugee knows them.\n\n" +
				"\"Leave the city. Take the children first. Don't wait for us, we are going to be late.\" ") +
				(calledShip == null
					? Words.T("There is time for one name, and you don't have one. So you say: \"All of you. Please.\"")
					: Words.T($"There is time for one name, and you have read it on a wreck. \"{calledShip}, turn around. You don't have to stay.\"")),
				() => new VoicePicture(Words.T(calledShip ?? "All of you"))
			),
			new(
				Words.T("Day 4,018. The city has fallen, and forty-one ships stayed behind to hold the door.\n\n" +
				"\"Welcome home,\" says Slow Rain, and then nothing for a long time. \"Something is different. ") +
				(calledShip == null
					? Words.T("Somebody out there is humming.\"\n\n")
					: Words.T("There is one ship more at the gate than there was in the song.\"\n\n")) +
				Words.T("So that is how it is done, you think. One at a time. And you turn your ship around."),
				() => new GatePicture(calledShip == null ? 0 : 1)
			)
		}
	};
}
