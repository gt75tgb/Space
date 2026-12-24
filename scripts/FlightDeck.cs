using System.Collections.Generic;
using System.Linq;

// Host only. Decides which hangars of a ship have their wing out, because a ship with many
// of them may only use some at once (ShipData.WingsOut). The others wait inside, where lost
// craft are replaced too. An order for a hangar that waits calls its wing out, and the one
// that has got no order of its own for the longest time comes home.
public class FlightDeck
{
	private readonly Ship _ship;
	private readonly int[] _hangars;

	// Mount indices, the one that has to go next first
	private readonly List<int> _out;

	private int Limit => _ship.Data.WingsOut;

	public FlightDeck(Ship ship)
	{
		_ship = ship;
		_hangars = Enumerable.Range(0, ship.Mounts.Count)
			.Where(index => ship.Mounts[index].Gun is Hangar)
			.ToArray();
		_out = _hangars.Take(Limit).ToList();
	}

	private Hangar Get(int index) => (Hangar)_ship.Mounts[index].Gun;

	private Wing Find(int index) => _ship.Run.Wings.Find(_ship.OwnerId, index);

	public void Tick(double delta)
	{
		ReplaceEmptyOnes();

		foreach (int index in _hangars)
		{
			Get(index).TickWing(_ship, index, MayLaunch(index), delta);

			bool isOut = _out.Contains(index);

			// Everybody gets to know it by the order
			if (Find(index) is { } wing && isOut == (wing.Order == WingOrder.Land))
				_ship.Run.Wings.Give(wing, isOut ? WingOrder.Defend : WingOrder.Land, _ship.OwnerId);
		}
	}

	// Before an order for this one
	public void Call(int index)
	{
		if (!_hangars.Contains(index))
			return;

		_out.Remove(index);
		_out.Add(index);

		if (_out.Count > Limit)
			_out.RemoveAt(0);
	}

	// Those that come home have to be inside before others start
	private bool MayLaunch(int index)
	{
		return _out.Contains(index) &&
			_hangars.Count(other => other != index && Find(other)?.Craft.Count > 0) < Limit;
	}

	// Without any craft it only takes the place of another one
	private void ReplaceEmptyOnes()
	{
		for (int i = 0; i < _out.Count; i++)
		{
			if (!Get(_out[i]).IsSpent)
				continue;

			int next = System.Array.FindIndex(_hangars, index => !_out.Contains(index) && !Get(index).IsSpent);

			if (next < 0)
				return;

			_out[i] = _hangars[next];
		}
	}
}
