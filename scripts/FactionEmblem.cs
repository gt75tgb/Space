using Godot;

// The sign of a faction, drawn as big as the control is.
public partial class FactionEmblem : Control
{
	private const int CirclePoints = 48;

	private readonly Faction _faction;

	public FactionEmblem(Faction faction, float size)
	{
		_faction = faction;
		CustomMinimumSize = Vector2.One * size;
		SizeFlagsVertical = SizeFlags.ShrinkCenter;
		MouseFilter = MouseFilterEnum.Ignore;
	}

	// Godot creates one of these without arguments when it loads the script
	public FactionEmblem()
	{
	}

	public override void _Draw()
	{
		Color color = UiStyle.Ink(Factions.GetColor(_faction));

		// Everything below is in parts of the radius, around the middle
		float radius = Mathf.Min(Size.X, Size.Y) / 2f;
		DrawSetTransform(Size / 2f, 0f, Vector2.One * radius);

		if (_faction == Faction.Meridian)
			DrawMeridian(color);
		else if (_faction == Faction.Skarn)
			DrawSkarn(color);
	}

	// A globe with its lines, and a gate that flies around it
	private void DrawMeridian(Color color)
	{
		const float Line = 0.07f;

		DrawArc(Vector2.Zero, 0.68f, 0f, Mathf.Tau, CirclePoints, color, Line * 1.4f, true);
		DrawLine(new Vector2(0f, -0.68f), new Vector2(0f, 0.68f), color, Line, true);
		DrawLine(new Vector2(-0.68f, 0f), new Vector2(0.68f, 0f), color, Line, true);

		var meridian = new Vector2[CirclePoints + 1];

		for (int i = 0; i <= CirclePoints; i++)
		{
			Vector2 way = Vector2.FromAngle(Mathf.Tau * i / CirclePoints);
			meridian[i] = new Vector2(way.X * 0.34f, way.Y * 0.68f);
		}

		DrawPolyline(meridian, color, Line, true);
		DrawArc(Vector2.Zero, 0.93f, -0.5f, 1.2f, CirclePoints / 2, color, Line, true);
		DrawArc(Vector2.Zero, 0.93f, Mathf.Pi - 0.5f, Mathf.Pi + 1.2f, CirclePoints / 2, color, Line, true);
	}

	// A skull with tusks
	private void DrawSkarn(Color color)
	{
		Color hole = UiLook.IsLogbook ? UiLook.Card : new Color(0.03f, 0.04f, 0.06f);

		DrawColoredPolygon(new Vector2[]
		{
			new(-0.95f, -0.85f), new(-0.55f, -0.62f), new(0f, -0.75f), new(0.55f, -0.62f),
			new(0.95f, -0.85f), new(0.78f, -0.1f), new(0.5f, 0.2f), new(0.38f, 0.62f),
			new(-0.38f, 0.62f), new(-0.5f, 0.2f), new(-0.78f, -0.1f)
		}, color);

		foreach (float side in new[] { -1f, 1f })
		{
			DrawColoredPolygon(new Vector2[]
			{
				new(0.58f * side, -0.22f), new(0.14f * side, 0.04f), new(0.46f * side, 0.12f)
			}, hole);
			DrawColoredPolygon(new Vector2[]
			{
				new(0.46f * side, 0.42f), new(0.88f * side, 0.2f), new(0.72f * side, 0.95f)
			}, color.Lightened(0.35f));
			DrawLine(new Vector2(0.13f * side, 0.36f), new Vector2(0.13f * side, 0.62f), hole, 0.07f);
		}
	}
}
