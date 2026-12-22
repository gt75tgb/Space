using Godot;

// The heart of the Capital ship. Once nothing protects it, it spins and fires
// in six directions, with gaps between them to fly through. Below half of its
// hull it spins the other way and fires faster.
public partial class CapitalCore : Enemy
{
	// Radians per second, and seconds between two shots of every barrel
	private const float SpinSpeed = 0.22f;
	private const double FireInterval = 0.6;

	private const float AngryBelow = 0.5f;
	private const float AngrySpin = 1.3f;
	private const double AngryInterval = 0.42;

	private static readonly Color AngryColor = new(2.4f, 0.8f, 0.4f);

	private bool _isAngry;
	private double _fireIn = 1.5;

	// All barrels fire at the same time, see Move
	protected override bool WantsToFire => false;

	protected override void Move(double delta)
	{
		if (IsProtected)
			return;

		Rotation += SpinSpeed * (_isAngry ? -AngrySpin : 1f) * (float)delta;
		_fireIn -= delta;

		if (_fireIn > 0.0)
			return;

		_fireIn = _isAngry ? AngryInterval : FireInterval;

		for (int i = 0; i < Mounts.Count; i++)
		{
			// Nobody is above it, there is only its own ship
			if (Vector2.Up.Rotated(Mounts[i].GlobalRotation).Y > -0.1f)
				Run.FireGun(Id, Mounts, i);
		}
	}

	protected override void OnHit()
	{
		if (_isAngry || Hull > MaxHull * AngryBelow)
			return;

		_isAngry = true;
		Run.Flash(GlobalPosition, 320f, AngryColor);
	}
}
