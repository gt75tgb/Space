using System;
using System.Collections.Generic;
using Godot;

// One square for each utility slot in the loadout.
public partial class UtilitySquares : HBoxContainer
{
	private const float SquareSize = 60f;

	// More than four only fit when they are smaller
	private const int MostBigOnes = 4;
	private const float SmallSquareSize = 48f;

	// With the number of the slot, from 0. Only for slots with something in.
	public event Action<int> Clicked;

	private readonly List<ItemSlot> _squares = new();

	// Ships have different numbers of them
	public void SetCount(int count)
	{
		foreach (ItemSlot square in _squares)
			square.QueueFree();

		_squares.Clear();

		for (int i = 0; i < count; i++)
		{
			int slot = i;
			var square = new ItemSlot(count > MostBigOnes ? SmallSquareSize : SquareSize);

			square.Pressed += () => Clicked?.Invoke(slot);
			_squares.Add(square);
			AddChild(square);
		}
	}

	// Asks for the item of every slot, null for empty ones.
	public void Update(Func<int, ItemData> getItem)
	{
		for (int i = 0; i < _squares.Count; i++)
		{
			ItemData item = getItem(i);

			_squares[i].ShowItem(item?.ItemId, (i + 1).ToString());
			_squares[i].Disabled = item == null;
		}
	}
}
