using Godot;

// Small lightning that runs around a ball of plasma. Only for the eyes.
public partial class Crackle : Node2D
{
	// Of the ball, before it is scaled
	[Export]
	public float Radius = 14f;

	[Export]
	public int Arcs = 4;

	private const double FlickerInterval = 0.06;
	private const int Pieces = 5;
	private const float ShortestArc = 0.7f;
	private const float LongestArc = 1.7f;

	// How far it strays from the edge of the ball, as a part of its radius
	private const float Jaggedness = 0.28f;

	// Above 1, so that it glows. The same as the lightning that it turns into.
	private static readonly Color HaloColor = new(0.35f, 0.9f, 2.2f, 0.35f);
	private static readonly Color CoreColor = new(1.6f, 2.3f, 3f);

	private Vector2[][] _arcs = System.Array.Empty<Vector2[]>();
	private double _flickerIn;

	public override void _Process(double delta)
	{
		_flickerIn -= delta;

		if (!Visible || _flickerIn > 0.0)
			return;

		_flickerIn = FlickerInterval;
		_arcs = new Vector2[Settings.HasFewerEffects ? Arcs / 2 : Arcs][];

		for (int i = 0; i < _arcs.Length; i++)
			_arcs[i] = CreateArc();

		QueueRedraw();
	}

	private Vector2[] CreateArc()
	{
		float start = (float)GD.RandRange(0.0, Mathf.Tau);
		float length = (float)GD.RandRange(ShortestArc, LongestArc);
		var points = new Vector2[Pieces + 1];

		for (int i = 0; i <= Pieces; i++)
		{
			float distance = Radius * (1.1f + (float)GD.RandRange(-Jaggedness, Jaggedness));
			points[i] = Vector2.FromAngle(start + length * i / Pieces) * distance;
		}

		return points;
	}

	public override void _Draw()
	{
		foreach (Vector2[] arc in _arcs)
		{
			DrawPolyline(arc, HaloColor, 5f);
			DrawPolyline(arc, CoreColor, 1.4f);
		}
	}
}
