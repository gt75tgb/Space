using Godot;

// A weapon that has a wing instead of shots. It is never the active weapon, but it can be
// picked for the next order, see Run.OrderWings. Its ammo is the craft that can still replace lost ones, and the fire
// rate is how often it builds one.
public partial class Hangar : Gun
{
	[Export]
	public int WingSize = 5;

	public override bool CanBeLinked => false;

	private HangarBay _bay;

	// Nothing to fire
	public override bool TryFire(bool triggerHeld, double delta) => false;

	// Host only. Nothing is left, neither outside nor inside.
	public bool IsSpent => !HasAmmo && _bay?.IsSpent == true;

	// Host only, called every tick
	public void TickWing(Ship ship, int mountIndex, bool mayLaunch, double delta)
	{
		_bay ??= new HangarBay(
			ship.Run,
			ship,
			OwnerId,
			mountIndex,
			BulletScene,
			WingSize,
			1.0 / FireRate,
			DamageFactor,
			Upgrades,
			ItemId)
		{
			Exit = ship.ToLocal(GlobalPosition),
			TakeSpare = TakeSpare
		};
		_bay.MayLaunch = mayLaunch;
		_bay.Tick(delta);
	}

	private bool TakeSpare()
	{
		if (!HasAmmo)
			return false;

		SpendAmmo();
		return true;
	}
}
