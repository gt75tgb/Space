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

	// In Gunmetal they are on a plate at the edge of the screen
	public override void _Draw()
	{
		if (!UiLook.IsGunmetal || _rows.Count == 0)
			return;

		float end = _rows[^1].Bar.Position.Y + BarSize.Y + 12f;
		var corners = new Vector2[]
		{
			new(-20f, -4f), new(BarSize.X, -4f), new(BarSize.X + 10f, 6f),
			new(BarSize.X + 10f, end - 10f), new(BarSize.X, end), new(-20f, end)
		};

		DrawColoredPolygon(corners, UiLook.Plate);
		DrawPolyline(corners, UiLook.DarkEdge, 2f, true);
		DrawLine(new Vector2(-20f, -3f), new Vector2(BarSize.X, -3f), UiLook.LightEdge, 1.5f);
	}

	// Bars are only created when the party changes
	public void Update(IReadOnlyList<Row> party)
	{
		if (_rows.Count != party.Count)
			CreateRows(party.Count);

		for (int i = 0; i < party.Count; i++)
		{
			var (name, color, hull, maxHull, armor, shield) = party[i];

			_rows[i].Name.Text = hull > 0 ? name : Words.T($"{name:raw}, destroyed");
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

	// Its place is only known after this
	public override void _Notification(int what)
	{
		if (what == NotificationSortChildren)
			QueueRedraw();
	}

	private void CreateRows(int count)
	{
		foreach (Node child in GetChildren())
			child.QueueFree();

		_rows.Clear();

		for (int i = 0; i < count; i++)
		{
			var label = new Label { ThemeTypeVariation = "SpaceLabel" };
			var bar = new StatBar { CustomMinimumSize = BarSize };

			label.AddThemeConstantOverride("outline_size", 5);
			label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.8f));
			AddChild(label);
			AddChild(bar);
			_rows.Add((label, bar));
		}

		QueueRedraw();
	}
}
