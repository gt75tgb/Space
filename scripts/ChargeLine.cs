using Godot;

// The line from a Shield charger to the ship that it helps. Very faint, and it waves
// like a hair in the wind: both ends are held, and the middle drifts and trails behind.
public partial class ChargeLine : Node2D
{
	private const int Points = 40;

	private static readonly Color LineColor = new(0.45f, 0.85f, 1.5f);
	private const float CoreAlpha = 0.15f;
	private const float HaloAlpha = 0.03f;
	private const float CoreWidth = 2f;
	private const float HaloWidth = 9f;

	// Seconds until it is there or gone
	private const float FadeTime = 0.8f;

	// How far it waves to the side, as a part of its length and at most
	private const float SwayPart = 0.06f;
	private const float MostSway = 20f;

	// How quickly the middle follows when the ships move, and how far it can stay behind
	private const float FollowSpeed = 2.5f;
	private const float MostTrail = 40f;

	private readonly Vector2[] _points = new Vector2[Points];
	private readonly Color[] _core = new Color[Points];
	private readonly Color[] _halo = new Color[Points];

	// Several lines should not wave the same way
	private float _time = GD.Randf() * 100f;
	private float _strength;
	private Vector2? _middle;

	public Gun From;
	public Ship To;
	public bool IsOn;

	public override void _Ready()
	{
		// It doesn't turn with the gun
		TopLevel = true;
		ZIndex = 1;
	}

	public override void _Process(double delta)
	{
		if (!IsInstanceValid(To))
		{
			QueueFree();
			return;
		}

		_time += (float)delta;
		_strength = Mathf.MoveToward(_strength, IsOn ? 1f : 0f, (float)delta / FadeTime);

		if (_strength > 0f)
			Bend((float)delta);
		else
			_middle = null;

		QueueRedraw();
	}

	private void Bend(float delta)
	{
		Vector2 from = From.MuzzlePosition;
		Vector2 way = To.GlobalPosition - from;
		Vector2 side = way.Normalized().Orthogonal();
		Vector2 real = from + way / 2f;

		Vector2 middle = (_middle ?? real).Lerp(real, 1f - Mathf.Exp(-FollowSpeed * delta));
		Vector2 trail = (middle - real).LimitLength(MostTrail);

		_middle = real + trail;

		float sway = Mathf.Min(way.Length() * SwayPart, MostSway);

		for (int i = 0; i < Points; i++)
		{
			float part = i / (Points - 1f);

			// 0 at both ends, 1 in the middle
			float slack = 4f * part * (1f - part);

			// One slow bow, and smaller waves that run along it
			float wave =
				0.55f * Mathf.Sin(_time * 0.7f) +
				0.35f * Mathf.Sin(part * 7f - _time * 1.7f) +
				0.15f * Mathf.Sin(part * 15f - _time * 2.9f);

			_points[i] = from + way * part + (trail + side * wave * sway) * slack;

			// Fades out over the ship at its end
			float alpha = _strength * Mathf.Min(part * 8f, 1f) * Mathf.Min((1f - part) * 4f, 1f);

			_core[i] = new Color(LineColor, CoreAlpha * alpha);
			_halo[i] = new Color(LineColor, HaloAlpha * alpha);
		}
	}

	public override void _Draw()
	{
		if (_strength <= 0f)
			return;

		DrawPolylineColors(_points, _halo, HaloWidth, true);
		DrawPolylineColors(_points, _core, CoreWidth, true);
	}
}
