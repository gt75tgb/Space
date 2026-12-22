using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// How often an item comes up, which is also about how good it is.
public enum Rarity
{
	Common,
	Uncommon,
	Rare
}

public static class Rarities
{
	// How often one comes up compared to a rare one
	public static int GetWeight(Rarity rarity) => rarity switch
	{
		Rarity.Common => 4,
		Rarity.Uncommon => 2,
		_ => 1
	};

	public static Color GetColor(Rarity rarity) => rarity switch
	{
		Rarity.Common => Colors.White,
		Rarity.Uncommon => new Color(0.5f, 0.95f, 0.55f),
		_ => new Color(0.45f, 0.72f, 1f)
	};

	// A random order where common ones tend to be at the front, so taking the
	// first few of them respects how rare they are. The same seed always gives
	// the same order.
	public static T[] Shuffle<T>(IEnumerable<T> items, Random random) where T : ItemData
	{
		return items
			.Select(item => (Item: item, Place: -Math.Log(1.0 - random.NextDouble()) / GetWeight(item.Rarity)))
			.OrderBy(entry => entry.Place)
			.Select(entry => entry.Item)
			.ToArray();
	}
}
