using System.Collections.Generic;
using System.Linq;
using Godot;

// What changes on the hull of the Capital ship: cables from every part to what
// it protects, lamps along the hangar, and fires where parts have been. Every
// machine works it out from the enemies that are there.
public partial class CapitalHull : Node2D
{
	// Above 1, so that they glow. One for the cables of every stage.
	private static readonly Color[] CableColors =
	{
		new(2.2f, 1f, 0.35f),
		new(0.5f, 1.2f, 2.4f),
		new(2.2f, 0.6f, 1.7f)
	};

	private static readonly Color DeadColor = new(0.06f, 0.05f, 0.06f);
	private static readonly Color LampColor = new(2.4f, 1.5f, 0.4f);
	private static readonly Color AlarmColor = new(3f, 0.4f, 0.3f);

	// Where the cables of each stage run, the same as in tools/make_boss.py
	private static readonly float[] TrenchAt = { -1150f, -1180f, -1210f };
	private const float CableEnd = 272f;

	// Light that runs along the cables
	private const float PulseGap = 260f;
	private const float PulseSpeed = 220f;

	// The lamps at both sides of the hangar
	private const int Lamps = 6;
	private const float LampSide = 292f;
	private const float FirstLamp = -1060f;
	private const float LampGap = 44f;

	[Export]
	public PackedScene Fire;

	private class Part
	{
		public int Stage;
		public bool IsThere;
		public Node2D Fire;
	}

	private Run _run;

	// They never move, and one that comes back is in the same place
	private readonly Dictionary<Vector2I, Part> _parts = new();

	// Red lamps while something big comes out
	public bool IsAlarm { get; set; }

	public void Setup(Run run)
	{
		_run = run;
	}

	public override void _Process(double delta)
	{
		foreach (Part part in _parts.Values)
			part.IsThere = false;

		foreach (Enemy enemy in _run.Enemies.Where(enemy => enemy.Stage > 0 && enemy.IsAlive))
		{
			var place = (Vector2I)enemy.Position.Round();

			if (!_parts.TryGetValue(place, out Part part))
				_parts[place] = part = new Part { Stage = enemy.Stage };

			part.IsThere = true;
		}

		foreach (var pair in _parts)
			ShowFire(pair.Key, pair.Value);

		QueueRedraw();
	}

	private void ShowFire(Vector2 place, Part part)
	{
		if (part.IsThere)
		{
			part.Fire?.QueueFree();
			part.Fire = null;
		}
		else if (part.Fire == null)
		{
			part.Fire = Fire.Instantiate<Node2D>();
			part.Fire.Position = place;
			AddChild(part.Fire);
		}
	}

	public override void _Draw()
	{
		int stage = _parts.Values
			.Where(part => part.IsThere)
			.Select(part => part.Stage)
			.DefaultIfEmpty(0)
			.Min();

		foreach (var pair in _parts)
		{
			// The core is where they end
			if (pair.Value.Stage <= CableColors.Length)
				DrawCable(pair.Key, pair.Value, pair.Value.Stage == stage);
		}

		DrawLamps();
	}

	private void DrawCable(Vector2 place, Part part, bool isActive)
	{
		float trench = TrenchAt[part.Stage - 1];
		var corner = new Vector2(place.X, trench);
		var end = new Vector2(Mathf.Sign(place.X) * CableEnd, trench);

		if (!part.IsThere)
		{
			DrawLine(place, corner, DeadColor, 8f);
			return;
		}

		Color color = CableColors[part.Stage - 1];
		var body = new Color(color * 0.35f, 1f);

		DrawLine(place, corner, body, 8f);
		DrawLine(corner, end, body, 8f);

		if (!isActive)
			return;

		// From the part to the middle
		float down = place.DistanceTo(corner);
		float length = down + corner.DistanceTo(end);
		float start = (float)(_run.Time * PulseSpeed % PulseGap);

		for (float way = start; way < length; way += PulseGap)
		{
			Vector2 point = way < down
				? place.MoveToward(corner, way)
				: corner.MoveToward(end, way - down);

			DrawCircle(point, 9f, color);
		}
	}

	// One after the other, toward the way out
	private void DrawLamps()
	{
		Color color = IsAlarm ? AlarmColor : LampColor;
		int lit = (int)(_run.Time * (IsAlarm ? 14.0 : 6.0)) % Lamps;

		for (int i = 0; i < Lamps; i++)
		{
			float light = i == lit ? 1f : 0.22f;
			float y = FirstLamp + i * LampGap;

			foreach (float x in new[] { -LampSide, LampSide })
				DrawCircle(new Vector2(x, y), 7f, new Color(color * light, 1f));
		}
	}
}
