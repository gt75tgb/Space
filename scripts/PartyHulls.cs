using System.Collections.Generic;
using Godot;

// Everyone else in the party during a fight: hull, armor and shield in one
// bar, in that order.
public partial class PartyHulls : VBoxContainer
{
	public readonly record struct Row(
		string Name,
		Color Color,
		int Hull,
		int MaxHull,
		int Armor,
		int Shield);

	private static readonly Vector2 BarSize = new(210f, 14f);

	private readonly List<(Label Name, StatBar Bar)> _rows = new();

	// Bars are only created when the party changes
	public void Update(IReadOnlyList<Row> party)
	{
		if (_rows.Count != party.Count)
			CreateRows(party.Count);

		for (int i = 0; i < party.Count; i++)
		{
			var (name, color, hull, maxHull, armor, shield) = party[i];

			_rows[i].Name.Text = hull > 0 ? name : $"{name}, destroyed";
			_rows[i].Name.Modulate = hull > 0 ? color : UiStyle.Quiet;
			_rows[i].Bar.Show(
				"",
				Mathf.Max(maxHull, hull + armor + shield),
				(hull, UiStyle.Hull),
				(hull > 0 ? armor : 0, UiStyle.Armor),
				(shield, UiStyle.Shield)
			);
		}
	}

	private void CreateRows(int count)
	{
		foreach (Node child in GetChildren())
			child.QueueFree();

		_rows.Clear();

		for (int i = 0; i < count; i++)
		{
			var label = new Label();
			var bar = new StatBar { CustomMinimumSize = BarSize };

			label.AddThemeConstantOverride("outline_size", 5);
			label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.8f));
			AddChild(label);
			AddChild(bar);
			_rows.Add((label, bar));
		}
	}
}
