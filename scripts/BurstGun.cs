using Godot;

// Fires a few shots quickly one after the other, and then waits. On average it
// still fires FireRate shots a second, so a burst does the same damage over time
// as single shots would. A burst that has begun is finished, even when the button
// is let go.
public partial class BurstGun : Gun
{
	[Export]
	public int BurstCount = 5;

	// Seconds between two shots of a burst
	[Export]
	public float BurstInterval = 0.06f;

	// How far apart the shots of a burst can go, in degrees from one side to the other
	[Export]
	public float BurstSpread = 4f;

	// Whether a whole burst takes one ammo, instead of one for each of its shots
	[Export]
	public bool SpendsPerBurst;

	// Where each shot of a burst goes, from -1 to 1 of half the spread. Always the same
	// order, so that every machine draws them the same way without anything being sent.
	private static readonly float[] Offsets = { 0.1f, -0.7f, 0.5f, -0.3f, 1f, -1f, 0.75f, -0.45f };

	// Host only
	private double _wait;
	private int _fired;

	// On every machine: which shot of the burst this is, for its direction and the screen
	private int _shown;

	// The pause after a burst, so that the whole burst takes as long as that many
	// single shots
	private double Pause =>
		Mathf.Max(BurstCount / FireRate - (BurstCount - 1) * BurstInterval, BurstInterval);

	// Host only. Whether it fires a burst right now, or has ended one less than that many
	// seconds ago.
	public bool IsInBurst(double after) => _fired > 0 || _wait > Pause - after;

	public override bool TryFire(bool triggerHeld, double delta)
	{
		_wait -= delta;

		if ((!triggerHeld && _fired == 0) || _wait > 0.0)
			return false;

		_fired++;

		if (_fired < BurstCount)
		{
			_wait = BurstInterval;
		}
		else
		{
			_fired = 0;
			_wait = Pause;
		}

		return true;
	}

	// Comes after TryFire, so the first shot of a burst is number 1. It pays for all of
	// them, and the others still come when that was the last ammo.
	public override void SpendAmmo()
	{
		if (!SpendsPerBurst || _fired == 1)
			base.SpendAmmo();
	}

	public override void SpawnBullet(
		Node parent,
		Vector2 position,
		float rotation,
		bool dealsDamage,
		float distance = 0f)
	{
		float offset = Offsets[_shown % Offsets.Length] * Mathf.DegToRad(BurstSpread) / 2f;

		base.SpawnBullet(parent, position, rotation + offset, dealsDamage, distance);

		_shown = (_shown + 1) % BurstCount;
		CooldownLeft = _shown == 0 ? Pause : BurstInterval;
	}
}
