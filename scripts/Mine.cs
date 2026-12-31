using Godot;

// Waits until a ship or a craft of the players comes close. Can be shot from a safe distance.
public partial class Mine : Enemy
{
	[Export]
	public float Damage = 18f;

	[Export]
	public float TriggerRadius = 90f;

	[Export]
	public float ExplosionRadius = 180f;

	// Seconds until it works, so that it can't appear on top of somebody
	[Export]
	public double ArmTime = 2.0;

	public override void _Ready()
	{
		base._Ready();
		FightSounds.Play(FightSound.MineDrop, GlobalPosition);
	}

	protected override void Move(double delta)
	{
		ArmTime -= delta;

		if (ArmTime > 0.0)
			return;

		if (Nearby.Find(this, GlobalPosition, TriggerRadius, Layers.Players).Count > 0 ||
			Run.Wings.FindOwnCraft(GlobalPosition, TriggerRadius) != null)
			Run.DetonateEnemy(this, ExplosionRadius, Damage, Layers.HitByBlasts, attacker: new Attacker(0, LaunchedBy));
	}
}
