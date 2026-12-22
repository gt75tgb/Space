using Godot;

// One of the plates around a Mirror. Nothing can hurt it, and bullets bounce off,
// see Bullet.
public partial class MirrorPlate : AnimatableBody2D, IDamageable
{
	private const int Pieces = 8;

	private static readonly Color PlateColor = new(0.55f, 0.7f, 0.85f);
	private static readonly Color ShineColor = new(1.3f, 1.8f, 2.3f);

	private Vector2[] _shape = { };
	private float _flash;

	public Mirror Mirror { get; private set; }

	// Angle is how far around the middle it reaches, in radians
	public void Setup(Mirror mirror, float distance, float width, float angle)
	{
		Mirror = mirror;
		SyncToPhysics = false;
		CollisionMask = 0;
		CollisionLayer = Layers.Enemies;
		_shape = new Vector2[(Pieces + 1) * 2];

		for (int i = 0; i <= Pieces; i++)
		{
			Vector2 way = Vector2.Up.Rotated(angle * ((float)i / Pieces - 0.5f));

			_shape[i] = way * (distance + width);
			_shape[^(i + 1)] = way * distance;
		}

		AddChild(new CollisionPolygon2D { Polygon = _shape });
	}

	// The way something flies after it has hit the plate here
	public float Reflect(Vector2 point, float rotation)
	{
		Vector2 normal = (point - Mirror.GlobalPosition).Normalized();

		_flash = 1f;
		return Vector2.FromAngle(rotation).Bounce(normal).Angle();
	}

	public void TakeDamage(
		float damage,
		DamageKind kind = DamageKind.Normal,
		Attacker attacker = default,
		bool ignoresShields = false)
	{
		_flash = 1f;
	}

	public override void _Process(double delta)
	{
		_flash = Mathf.Max(_flash - (float)delta * 4f, 0f);
		QueueRedraw();
	}

	public override void _Draw()
	{
		DrawColoredPolygon(_shape, PlateColor.Darkened(0.45f).Lerp(ShineColor, _flash * 0.6f));
		DrawPolyline(_shape[..(Pieces + 1)], new Color(ShineColor, 0.8f), 3f);
	}
}
