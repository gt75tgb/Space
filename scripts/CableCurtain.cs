using System;
using Godot;

// Loose cables that hang across a corridor. Ships fly through, but inside the
// rules of a nebula count, so enemies only see who is close or fires.
public partial class CableCurtain : Node2D
{
	private static readonly Color CableColor = new(0.2f, 0.19f, 0.21f, 0.9f);
	private static readonly Color TipColor = new(0.55f, 0.24f, 0.18f);

	private Run _run;
	private Rect2 _area;
	private float[] _places = Array.Empty<float>();
	private float[] _phases = Array.Empty<float>();

	// Area is in the arena. Cables hang from its top to its bottom, or from its left
	// to its right when it is wider than high.
	public void Setup(Run run, Rect2 area, int seed)
	{
		_run = run;
		_area = area;

		var random = new Random(seed);
		bool isAcross = area.Size.X > area.Size.Y;
		float length = isAcross ? area.Size.Y : area.Size.X;
		int count = (int)(length / 26f);

		_places = new float[count];
		_phases = new float[count];

		for (int i = 0; i < count; i++)
		{
			_places[i] = (i + 0.5f + (random.NextSingle() - 0.5f) * 0.6f) / count;
			_phases[i] = random.NextSingle() * Mathf.Tau;
		}
	}

	public bool Covers(Vector2 point) => _area.HasPoint(point);

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		bool isAcross = _area.Size.X > _area.Size.Y;
		float time = (float)_run.Time;

		for (int i = 0; i < _places.Length; i++)
		{
			// Hangs from one side, and the loose end swings
			Vector2 top = isAcross
				? new Vector2(_area.Position.X, _area.Position.Y + _places[i] * _area.Size.Y)
				: new Vector2(_area.Position.X + _places[i] * _area.Size.X, _area.Position.Y);
			Vector2 down = isAcross ? new Vector2(_area.Size.X, 0f) : new Vector2(0f, _area.Size.Y);
			Vector2 side = down.Orthogonal().Normalized();
			float swing = Mathf.Sin(time * 0.9f + _phases[i]) * 22f;
			var points = new Vector2[6];

			for (int j = 0; j < points.Length; j++)
			{
				float part = j / (points.Length - 1f);
				points[j] = top + down * part * 0.92f + side * swing * part * part;
			}

			DrawPolyline(points, CableColor, 5f);
			DrawCircle(points[^1], 5f, TipColor);
		}
	}
}
