using System;
using System.Globalization;

// What some random numbers of a daily run are for. Each of them has its own, so that one
// more roll in one place never changes what comes in another. Only add new ones at the end.
public enum SeedUse
{
	Loadout,
	Bosses,
	Map,
	EventOrder,
	Market,
	Repairs,
	Salvage,
	Event,
	Choice,
	EventMarket,
	Fight,
	Rewards,
	DuelPrize,
	SectorRewards,
	NewShip,
	Waves,
	Arrivals,
	Twists,
	WreckNames,
	Augments,
	MarketAugments
}

// A run that is the same for everybody on one day. There is no server: the day in UTC is
// the seed. Every stop has random numbers of its own, made from the day, the sector and the
// number of the stop on the map. So a stop is the same for everybody who gets there, no
// matter which way they took, and no two stops are alike.
public static class DailyRun
{
	// For example 20261224. The same moment everywhere on earth.
	public static int Today
	{
		get
		{
			DateTime now = DateTime.UtcNow;
			return now.Year * 10000 + now.Month * 100 + now.Day;
		}
	}

	// For example "24 December 2026"
	public static string Describe(int date)
	{
		return new DateTime(date / 10000, date / 100 % 100, date % 100)
			.ToString(Words.T("d MMMM yyyy"), GetCulture());
	}

	// For the names of the months. English has none of its own here, because that writes dates
	// in many ways.
	private static CultureInfo GetCulture()
	{
		return Words.Language == Words.English
			? CultureInfo.InvariantCulture
			: CultureInfo.GetCultureInfo(Words.Language);
	}

	// Until the next one, for example "5 h 12 min"
	public static string DescribeTimeLeft()
	{
		DateTime now = DateTime.UtcNow;
		TimeSpan left = now.Date.AddDays(1) - now;

		return left.TotalHours >= 1.0 ? Words.T($"{(int)left.TotalHours} h {left.Minutes} min") : Words.T($"{left.Minutes + 1} min");
	}

	// One number out of several, which looks random. Never use GetHashCode for this, because
	// that is allowed to be different on every machine.
	public static int Mix(params int[] parts)
	{
		unchecked
		{
			ulong mixed = 0x9E3779B97F4A7C15ul;

			foreach (int part in parts)
			{
				mixed ^= (uint)part;
				mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9ul;
				mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBul;
				mixed ^= mixed >> 31;
			}

			return (int)(mixed & 0x7FFFFFFF);
		}
	}

	// The same from 0 up to 1
	public static double MixToPart(params int[] parts) => Mix(parts) / (int.MaxValue + 1.0);

	public static Random CreateRandom(params int[] parts) => new(Mix(parts));
}
