using System;
using System.Linq;
using Godot;

// A ship for somebody who has lost theirs, one of those that a run can start
// with. With more than one of them there is a button to look at the next.
public partial class ShipOffer : VBoxContainer
{
	// With the ID of the ship
	public event Action<int> Bought;

	private readonly RunState.PlayerState _player;
	private readonly Vector2 _size;
	private readonly ShipData[] _ships =
		GameData.Ships.Ships.Where(ship => ship.IsStarter).ToArray();
	private int _index;
	private Button _buy;

	public ShipOffer(RunState.PlayerState player, Vector2 size)
	{
		_player = player;
		_size = size;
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

		_buy = new Button { CustomMinimumSize = _size, ClipText = true };
		_buy.AddThemeFontSizeOverride("font_size", 14);
		_buy.Pressed += Buy;
		AddChild(_buy);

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

	private void ShowShip()
	{
		ShipData ship = _ships[_index];
		int missing = ship.Price - _player.Credits;

		_buy.Text = Words.T($"New ship: {ship.ShipName}, {ship.Price} credits\n") +
			(missing > 0
				? Words.T($"You need {missing} more credits")
				: Words.T($"Empty, but with {RunState.NewShipCredits} credits and a shop"));
		_buy.TooltipText = "What was on your old ship is gone. Upgrades and an opened large mount stay";
		_buy.Disabled = missing > 0;
	}

	private void Buy()
	{
		// The next state from the host builds the screen again
		foreach (Node child in GetChildren())
		{
			if (child is Button button)
				button.Disabled = true;
		}

		Sounds.Play(Sound.Buy);
		Bought?.Invoke(_ships[_index].ShipId);
	}
}
