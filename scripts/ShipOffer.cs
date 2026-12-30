using System;
using System.Linq;
using Godot;

// A ship for somebody who has lost theirs, one of those that a run can start
// with. Either empty, or for more credits with everything that was on the old one. With more
// than one ship there is a button to look at the next.
public partial class ShipOffer : VBoxContainer
{
	// With the ID of the ship, and whether the old items come with it
	public event Action<int, bool> Bought;

	private readonly RunState.PlayerState _player;
	private readonly Vector2 _size;
	private readonly bool _isVertical;
	private readonly ShipData[] _ships =
		GameData.Ships.Ships.Where(ship => ship.IsStarter).ToArray();
	private int _index;
	private Button _buy;

	// Null when nothing was on the old ship
	private Button _restore;

	public ShipOffer(RunState.PlayerState player, Vector2 size, bool isVertical)
	{
		_player = player;
		_size = size;
		_isVertical = isVertical;
	}

	// Godot creates one of these without arguments when it loads the script
	public ShipOffer()
	{
	}

	public override void _Ready()
	{
		if (_player == null)
			return;

		AddThemeConstantOverride("separation", 8);

		var offers = new BoxContainer { Vertical = _isVertical };

		offers.AddThemeConstantOverride("separation", 8);
		AddChild(offers);

		_buy = AddOffer(offers, false);

		if (_player.Wreck.Count > 0)
			_restore = AddOffer(offers, true);

		ShowShip();

		if (_ships.Length < 2)
			return;

		var next = new Button { CustomMinimumSize = _size };

		next.AddThemeFontSizeOverride("font_size", 14);
		next.Text = "Look at another ship";
		next.Pressed += () =>
		{
			_index = (_index + 1) % _ships.Length;
			ShowShip();
		};
		AddChild(next);
	}

	private Button AddOffer(Container list, bool withItems)
	{
		var button = new Button { CustomMinimumSize = _size, ClipText = true };

		button.AddThemeFontSizeOverride("font_size", 14);
		button.Pressed += () => Buy(withItems);
		list.AddChild(button);
		return button;
	}

	private void ShowShip()
	{
		ShipData ship = _ships[_index];
		int missing = ship.Price - _player.Credits;

		_buy.Text = Words.T($"New ship: {ship.ShipName}, {ship.Price} credits\n") +
			(missing > 0
				? Words.T($"You need {missing} more credits")
				: Words.T($"Empty, but with {RunState.NewShipCredits} credits and a shop"));
		_buy.TooltipText = "Without what was on your old ship. Upgrades and an opened large mount stay";
		_buy.Disabled = missing > 0;

		if (_restore != null)
			ShowRestored(ship);
	}

	private void ShowRestored(ShipData ship)
	{
		int price = RunState.GetRestoredPrice(_player, ship);
		int missing = price - _player.Credits;
		int count = _player.Wreck.Count;
		int fitting = RunState.CountRestored(_player, ship);

		string title = price < 0
			? Words.T($"With your old items: you get {-price} credits")
			: Words.T($"With your old items: {price} credits");
		string text = missing > 0
			? Words.T($"You need {missing} more credits")
			: fitting < count
				? Words.T($"{fitting} of {count} items fit, the others are stored")
				: Words.T("Everything that was on your old ship");

		var items = _player.Wreck.Values
			.GroupBy(itemId => GameData.GetItem(itemId).ItemId)
			.Select(group => $"{group.Count()} × {Words.T(GameData.GetItem(group.Key).ItemName)}");

		_restore.Text = $"{title}\n{text}";
		_restore.TooltipText =
			Words.T($"The ship and all of these at their full price, minus the {RunState.NewShipCredits} credits of an empty one:") +
			"\n" + string.Join("\n", items);
		_restore.Disabled = missing > 0;
	}

	private void Buy(bool withItems)
	{
		// The next state from the host builds the screen again
		foreach (Node child in FindChildren("*", "Button", true, false))
			((Button)child).Disabled = true;

		Sounds.Play(Sound.Buy);
		Bought?.Invoke(_ships[_index].ShipId, withItems);
	}
}
