using Godot;

// Ships and most shots fly through it, but energy weapons make it explode. That
// hurts both sides, and sets off other gas nearby.
public partial class GasPocket : Enemy
{
	// Seconds until other gas explodes too, so that it can be seen spreading
	private const double SpreadTime = 0.15;

	[Export]
	public float Damage = 25f;

	[Export]
	public float ExplosionRadius = 260f;

	private double? _fuse;

	public override bool IsObstacle => true;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Gas;
	}

	protected override void Move(double delta)
	{
		_fuse -= delta;

		if (_fuse <= 0.0)
			Detonate();
	}

	protected override void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
		if (kind == DamageKind.Energy)
			Detonate();
	}

	private void Detonate()
	{
		foreach (Node2D body in Nearby.Find(this, GlobalPosition, ExplosionRadius, Layers.Gas))
		{
			if (body is GasPocket other && other != this)
				other._fuse ??= SpreadTime;
		}

		Run.DetonateEnemy(this, ExplosionRadius, Damage, Layers.BothSides);
	}
}
