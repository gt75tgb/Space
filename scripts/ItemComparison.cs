using System.Collections.Generic;
using System.Linq;
using Godot;

// Says in a few words what a new item would change for somebody.
public static class ItemComparison
{
	public static void ShowOn(ItemCard card, RunState.PlayerState player, int itemId)
	{
		ItemData item = GameData.GetItem(itemId);

		if (RunState.FindReplaced(player, item) != null)
			card.SetPlace("replaces");
		else if (RunState.FindFreeMount(player, item) != null)
			card.SetPlace("free slot");
		else
			card.SetPlace("to storage");

		ShipData ship = GameData.GetShip(player.ShipId);
		var (note, color) = item is EngineData
			? DescribeEngine(
				itemId,
				player.Equipped.GetValueOrDefault(GameData.EngineMount, ship.EngineId),
				ship
			)
			: item is ReactorData reactor
			? DescribeReactor(
				reactor,
				(ReactorData)GameData.GetItem(player.Equipped.GetValueOrDefault(GameData.ReactorMount, GameData.BasicReactor)),
				ship
			)
			: Describe(itemId, player.Equipped.Values);

		card.SetNote(note, color);
	}

	// Against the one that it would most likely push out. Empty when there is
	// nothing to compare.
	public static (string Text, Color Color) Describe(int itemId, IEnumerable<int> equipped)
	{
		ItemData item = GameData.GetItem(itemId);

		int[] others = equipped
			.Where(id => GameData.GetItem(id).SlotType == item.SlotType)
			.Where(id => GetValue(id) > 0f)
			.OrderBy(GetValue)
			.ToArray();

		if (others.Length == 0 || GetValue(itemId) <= 0f)
			return ("", UiStyle.Quiet);

		float change = GetValue(itemId) - GetValue(others[0]);
		string unit = item is ShieldData ? "shield" : "dmg/s";
		string name = GameData.GetItemName(others[0]);

		if (Mathf.Abs(change) < 0.5f)
			return (Words.T($"Same {unit} as {name}"), UiStyle.Quiet);

		return change > 0f
			? (Words.T($"▲ {change:0} {unit} vs. {name}"), UiStyle.Good)
			: (Words.T($"▼ {-change:0} {unit} vs. {name}"), UiStyle.Bad);
	}

	// For example "Power 120 → 144, 7 → 9.8 per second"
	private static (string Text, Color Color) DescribeReactor(ReactorData reactor, ReactorData current, ShipData ship)
	{
		string Compare(float own, float now, float then) =>
			now == then ? $"{own * now:0.#}" : Words.T($"{own * now:0.#} → {own * then:0.#}");

		if (reactor.Capacity == current.Capacity && reactor.Recharge == current.Recharge)
			return ("The same as yours", UiStyle.Quiet);

		return (
			Words.T($"Power {Compare(ship.MaxPower, current.Capacity, reactor.Capacity)}, " +
				$"{Compare(ship.PowerPerSecond, current.Recharge, reactor.Recharge)} per second"),
			reactor.Capacity >= current.Capacity && reactor.Recharge >= current.Recharge
				? UiStyle.Good
				: UiStyle.Quiet
		);
	}

	// What an engine would do to this ship, for example "Speed 120 → 156,
	// accel 5 → 4.5"
	public static (string Text, Color Color) DescribeEngine(
		int itemId,
		int currentId,
		ShipData ship)
	{
		var engine = (EngineData)GameData.GetItem(itemId);
		var current = (EngineData)GameData.GetItem(currentId);
		float factor = EngineData.GetFactor(GameData.GetPower(itemId));
		float currentFactor = EngineData.GetFactor(GameData.GetPower(currentId));

		var changes = new List<string>();
		bool isBetter = engine.Power >= current.Power;

		void Compare(string name, string format, float baseValue, float now, float then)
		{
			string before = (baseValue * now * currentFactor).ToString(format);
			string after = (baseValue * then * factor).ToString(format);

			if (before == after)
				return;

			changes.Add(Words.T($"{name} {before} → {after}"));
			isBetter &= then * factor > now * currentFactor;
		}

		Compare("speed", "0", ship.MaxSpeed, current.Speed, engine.Speed);
		Compare("accel", "0.#", ship.Acceleration, current.Acceleration, engine.Acceleration);

		// There is only room for two on a card
		if (changes.Count < 2)
			Compare("turn", "0", ship.TurnSpeed, current.Turning, engine.Turning);

		if (changes.Count == 0)
			return ("Flies the same as yours", UiStyle.Quiet);

		string text = string.Join(", ", changes);

		return (
			char.ToUpper(text[0]) + text[1..],
			isBetter ? UiStyle.Good : UiStyle.Quiet
		);
	}

	// What gets compared, 0 when it can't be
	private static float GetValue(int itemId)
	{
		float power = GameData.GetPower(itemId);

		return GameData.GetItem(itemId) switch
		{
			WeaponData => GameData.GetWeaponStats(itemId).Damage,
			ShieldData shield => shield.Capacity * power,
			_ => 0f
		};
	}
}
