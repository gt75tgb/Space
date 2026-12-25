using System.Collections.Generic;
using System.Linq;
using Godot;

// Grayed out squares of the weapons that shops only sell later in the run, in
// groups like "From stop 5".
public partial class ComingUp : HBoxContainer
{
	private const float SquareSize = 44f;
	private const float SmallestSquare = 18f;
	private const float Gap = 3f;
	private const float GroupGap = 12f;

	// From this size on, two rows of squares are as high as a big one
	private const float TwoRowSize = 20f;

	// A group with few squares is still as wide as its title. The first title
	// is longer.
	private const float FirstTitleWidth = 88f;
	private const float TitleWidth = 50f;

	// So that all of them fit next to the button
	private const float MostWidth = 440f;

	private float _squareSize = SquareSize;
	private static readonly Color LockedColor = new(1f, 1f, 1f, 0.4f);

	private ShipData _ship;

	public ComingUp()
	{
		AddThemeConstantOverride("separation", (int)GroupGap);
	}

	// Row is the depth where the party is now. Slots are what the ship
	// has room for. What isn't unlocked never comes in this run.
	public void ShowAfter(int row, IEnumerable<SlotType> slots, ShipData ship, FactionLevels unlocks)
	{
		_ship = ship;

		// Another ship can have room for other weapons
		foreach (Node child in GetChildren())
		{
			RemoveChild(child);
			child.QueueFree();
		}

		var weapons = GameData.Weapons.Weapons
			.Where(weapon =>
				weapon.CanBeFound &&
				unlocks.Has(weapon) &&
				weapon.FirstRow > row &&
				slots.Contains(weapon.SlotType))
			.GroupBy(weapon => weapon.FirstRow)
			.OrderBy(group => group.Key)
			.ToArray();

		float GetWidth(float size) => weapons.Select((group, i) => Mathf.Max(
			GetColumns(group.Count(), size) * (size + Gap) - Gap,
			i == 0 ? FirstTitleWidth : TitleWidth) + GroupGap).Sum() - GroupGap;

		_squareSize = SquareSize;

		while (_squareSize > SmallestSquare && GetWidth(_squareSize) > MostWidth)
			_squareSize--;

		foreach (var group in weapons)
			AddGroup(RunMap.GetFirstStop(group.Key) + 1, group);
	}

	private static int GetColumns(int squares, float size)
	{
		return size <= TwoRowSize ? (squares + 1) / 2 : squares;
	}

	private void AddGroup(int stop, IEnumerable<WeaponData> weapons)
	{
		var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		var title = new Label { Text = GetChildCount() == 0 ? Words.T($"From stop {stop}") : Words.T($"Stop {stop}") };
		var squares = new GridContainer
		{
			Columns = GetColumns(weapons.Count(), _squareSize),
			MouseFilter = MouseFilterEnum.Ignore
		};

		column.AddThemeConstantOverride("separation", 2);
		squares.AddThemeConstantOverride("h_separation", (int)Gap);
		squares.AddThemeConstantOverride("v_separation", (int)Gap);
		title.AddThemeFontSizeOverride("font_size", 13);
		UiStyle.SetTextColor(title, UiStyle.Quiet);

		AddChild(column);
		column.AddChild(title);
		column.AddChild(squares);

		foreach (WeaponData weapon in weapons)
		{
			var square = new ItemSlot(_squareSize) { Modulate = LockedColor };
			int itemId = weapon.ItemId;

			square.ShowItem(weapon.ItemId, "");
			square.Pressed += () => ItemPopup.Open(this, itemId, _ship);
			squares.AddChild(square);
		}
	}
}
