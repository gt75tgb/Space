using System;

// The shield of a ship or an enemy. Takes damage before armor and hull do. The
// shields of enemies stop everything, and come back when nothing hits them for
// a while. Those of players stop only a part of every hit, and charge all the
// time.
public class ShieldCharge
{
	private readonly double _rechargeDelay;
	private readonly float _rechargeRate;
	private readonly float _flatBlock;
	private readonly float _blockShare;
	private readonly float _returnsAt;
	private double _sinceHit;

	public float Max { get; }

	// Clients set this to what the host reports
	public float Current { get; set; }

	// It was empty and doesn't have enough charge yet to come back. Clients
	// set this too.
	public bool IsBroken { get; set; }

	// Whether it stops anything right now
	public bool IsUp => Current > 0f && !IsBroken;

	// Flat block is how much damage it always stops, and block share how much of
	// the rest, from 0 to 1. Returns at is how full it has to be after it broke,
	// also from 0 to 1.
	public ShieldCharge(
		float max,
		double rechargeDelay,
		float rechargeRate,
		float flatBlock = 0f,
		float blockShare = 1f,
		float returnsAt = 0f)
	{
		Max = max;
		Current = max;
		_rechargeDelay = rechargeDelay;
		_rechargeRate = rechargeRate;
		_flatBlock = flatBlock;
		_blockShare = blockShare;
		_returnsAt = returnsAt;
	}

	// Returns the damage that gets through.
	public float Absorb(float damage, DamageKind kind)
	{
		_sinceHit = 0.0;

		// What a broken one has charged so far is safe
		if (!IsUp)
			return damage;

		float flat = Math.Min(damage, _flatBlock);
		float stopped = flat + (damage - flat) * _blockShare;

		float charge = Current;
		float left = DamageRules.Absorb(ref charge, stopped, DamageRules.VersusShield(kind));

		Current = charge;
		IsBroken = Current <= 0f && _returnsAt > 0f;
		return damage - stopped + left;
	}

	// Uses up all of it. Returns how much there was.
	public float Drain()
	{
		float drained = Current;

		Current = 0f;
		IsBroken = _returnsAt > 0f;
		_sinceHit = 0.0;
		return drained;
	}

	// Takes some of it away without a hit
	public void Take(float amount)
	{
		Current = Math.Max(Current - amount, 0f);
		IsBroken |= Current <= 0f && _returnsAt > 0f;
	}

	// From somebody else, without the power of its ship. Returns how much it got.
	public float Give(float amount)
	{
		float before = Current;

		Current = Math.Min(Current + amount, Max);

		if (Current >= Max * _returnsAt)
			IsBroken = false;

		return Current - before;
	}

	// How much it would get now if nothing limits it. Speed is 1 normally and
	// lower where charging is harder.
	public float GetWanted(double delta, float speed = 1f)
	{
		return Math.Min(_rechargeRate * speed * (float)delta, Max - Current);
	}

	// Returns how much it got, which is never more than most.
	public float Recharge(double delta, float speed = 1f, float most = float.MaxValue)
	{
		_sinceHit += delta;

		if (_sinceHit < _rechargeDelay)
			return 0f;

		float amount = Math.Min(GetWanted(delta, speed), most);

		Current += amount;

		if (Current >= Max * _returnsAt)
			IsBroken = false;

		return amount;
	}
}
