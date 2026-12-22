using System.Linq;
using Godot;

// A mine that a player has dropped. Waits until an enemy comes close.
public partial class OwnMine : Enemy
{
	[Export]
	public float Damage = 110f;

	[Export]
	public float TriggerRadius = 85f;

	[Export]
	public float ExplosionRadius = 160f;

	[Export]
	public double ArmTime = 0.8;

	[Export]
	public double Lifetime = 45.0;

	// Host only
	public long OwnerId { get; private set; }
	public int ItemId { get; private set; }
	private float _power = 1f;
	private Upgrade _upgrades;

	public override bool IsFriendly => true;
	public override bool HasArrow => false;
	public override bool TakesTurns => false;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = 0;
		FightSounds.Play(FightSound.MineDrop, GlobalPosition);
	}

	public void BelongTo(long ownerId, int itemId, float power, Upgrade upgrades)
	{
		OwnerId = ownerId;
		ItemId = itemId;
		_power = power;
		_upgrades = upgrades;
		WeaponUpgrades.ApplyToShot(this, upgrades);
	}

	protected override void Move(double delta)
	{
		ArmTime -= delta;
		Lifetime -= delta;

		if (ArmTime > 0.0)
			return;

		bool isClose = Run.Enemies.Any(enemy =>
			enemy.IsAlive &&
			!enemy.IsFriendly &&
			!enemy.IsObstacle &&
			enemy is not Missile &&
			enemy.GlobalPosition.DistanceTo(GlobalPosition) < TriggerRadius + enemy.Size);

		if (!isClose && Lifetime > 0.0)
			return;

		Run.DetonateEnemy(
			this,
			ExplosionRadius,
			Damage * _power,
			Layers.HitByPlayers & ~Layers.Gas,
			false,
			DamageKind.Plasma,
			new Attacker(OwnerId, ItemId),
			_upgrades
		);
	}
}
