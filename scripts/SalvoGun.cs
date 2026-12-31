using Godot;

// Loads shells while the button is held and fires all of them when it is let
// go.
public partial class SalvoGun : Gun
{
	[Export]
	public int MaxLoaded = 5;

	// Seconds for every shell, and the rest after a salvo for each of them
	[Export]
	public double LoadTime = 0.8;

	[Export]
	public double RestTime = 0.6;

	[Export]
	public float DegreesPerShell = 1.6f;

	// In what is sent to clients, added to the ammo
	private const int LoadedState = 1000;

	public int Loaded { get; private set; }

	public override bool CanBeLinked => false;

	// Also before the first salvo
	public override bool FansOut => true;

	// It has times of its own instead of the rate of fire
	public override void LoadSlower(float factor)
	{
		base.LoadSlower(factor);
		LoadTime *= factor;
		RestTime *= factor;
	}

	private double _loadIn;
	private double _restLeft;
	private int _fired = 1;

	// How many there are is the shot that everyone gets
	public override float GetShotValue(float distance) => _fired;

	public override int State
	{
		get => Ammo + Loaded * LoadedState;
		set
		{
			Ammo = value % LoadedState;
			Loaded = value / LoadedState;
		}
	}

	public override bool TryFire(bool triggerHeld, double delta)
	{
		_restLeft -= delta;

		if (triggerHeld)
		{
			_loadIn -= delta;

			if (_restLeft <= 0.0 && _loadIn <= 0.0 && Loaded < Mathf.Min(MaxLoaded, Ammo))
			{
				Loaded++;
				_loadIn = LoadTime;
			}

			return false;
		}

		_loadIn = 0.0;

		if (Loaded == 0)
			return false;

		_fired = Loaded;
		_restLeft = RestTime * Loaded;
		Loaded = 0;
		return true;
	}

	public override void SpendAmmo() => SpendAmmo(_fired);

	public override void SpawnBullet(
		Node parent,
		Vector2 position,
		float rotation,
		bool dealsDamage,
		float distance = 0f)
	{
		BulletsPerShot = Mathf.Clamp(Mathf.RoundToInt(distance), 1, MaxLoaded);
		SpreadDegrees = DegreesPerShell * (BulletsPerShot - 1);
		int shells = BulletsPerShot;

		base.SpawnBullet(parent, position, rotation, dealsDamage, distance);

		// The rate of fire is the one of full salvos, and small ones are ready sooner
		CooldownLeft = RestTime * shells;
	}
}
