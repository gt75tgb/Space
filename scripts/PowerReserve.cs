using System;

// The power of a ship. Energy weapons, the shield and most utility items all
// take from it, and it slowly fills up again.
public class PowerReserve
{
	private readonly float _perSecond;

	public float Max { get; }

	// Clients set this to what the host reports
	public float Current { get; set; }

	public PowerReserve(float max, float perSecond)
	{
		Max = max;
		Current = max;
		_perSecond = perSecond;
	}

	public bool Has(float amount) => Current >= amount;

	public void Use(float amount)
	{
		Current = Math.Max(Current - amount, 0f);
	}

	public void Give(float amount)
	{
		Current = Math.Min(Current + amount, Max);
	}

	// Uses up all of it. Returns how much there was.
	public float Drain()
	{
		float drained = Current;

		Current = 0f;
		return drained;
	}

	public void Refill(double delta)
	{
		Current = Math.Min(Current + _perSecond * (float)delta, Max);
	}
}
