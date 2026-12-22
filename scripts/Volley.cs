using Godot;

// All bullets that left a gun with the same shot. Host only, for Ranging: hits in a row
// on the same enemy get stronger, and a shot that misses completely starts again.
public class Volley
{
	private const float PerHit = 0.1f;
	private const int MostHits = 6;

	private readonly Gun _gun;
	private int _left;
	private bool _hasHit;

	public Volley(Gun gun, int bullets)
	{
		_gun = gun;
		_left = bullets;
	}

	// Returns how much stronger this hit is. Several pellets are still one shot.
	public float Hit(Node2D body)
	{
		if (!GodotObject.IsInstanceValid(_gun))
			return 1f;

		if (_gun.RangedOn != body)
		{
			_gun.RangedOn = body;
			_gun.HitsInRow = 0;
		}
		else if (!_hasHit)
		{
			_gun.HitsInRow = Mathf.Min(_gun.HitsInRow + 1, MostHits);
		}

		_hasHit = true;
		return 1f + PerHit * _gun.HitsInRow;
	}

	// One of them is gone without hitting anything
	public void Miss()
	{
		_left--;

		if (_left > 0 || _hasHit || !GodotObject.IsInstanceValid(_gun))
			return;

		_gun.RangedOn = null;
		_gun.HitsInRow = 0;
	}
}
