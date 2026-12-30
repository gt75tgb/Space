using Godot;

// Once, when most of its hull is gone, plates close over it. That is new armor, and then it
// fires everything that it has for a while. The state is 1 while they close, and 2 after that.
public class LastStandTrick : Trick
{
	private const float Below = 0.35f;
	private const double CloseTime = 1.0;

	// As a part of its hull
	private const float Plates = 0.25f;

	private const float RageSpeed = 1.6f;
	private const double RageTime = 5.0;

	private const int Closing = 1;
	private const int Closed = 2;

	private const int Pieces = 6;

	private double _closesIn;
	private double _rageLeft;
	private double _shownSince;

	public override float FireSpeed => _rageLeft > 0.0 ? RageSpeed : 1f;

	public override void Tick(double delta)
	{
		_rageLeft -= delta;

		if (State == 0 && Enemy.Hull < Enemy.MaxHull * Below)
		{
			_closesIn = CloseTime;
			SetState(Closing);
		}
		else if (State == Closing)
		{
			_closesIn -= delta;

			if (_closesIn > 0.0)
				return;

			SetState(Closed);
			Enemy.AddArmor(Enemy.MaxHull * Plates);
			Enemy.LaunchNow();
			_rageLeft = RageTime;
		}
	}

	// Every machine needs the room for it, to draw the bar
	protected override void OnChanged(int before)
	{
		_shownSince = Run.Time;

		if (State == Closed)
			Enemy.MaxArmor += Enemy.MaxHull * Plates;
	}

	public override void Draw(EnemyStatus canvas)
	{
		if (State == 0 || (State == Closed && Enemy.Armor <= 0f))
			return;

		// They come from further away
		float open = State == Closing ? 1f - Mathf.Clamp((float)((Run.Time - _shownSince) / CloseTime), 0f, 1f) : 0f;
		float reach = Enemy.Size * (1.1f + 0.7f * open);
		float half = Mathf.Pi / Pieces * 0.82f;

		for (int i = 0; i < Pieces; i++)
		{
			float middle = i * Mathf.Tau / Pieces;
			canvas.DrawArc(Vector2.Zero, reach, middle - half, middle + half, 8, new Color(SignColor, 0.85f - 0.5f * open), 6f);
		}
	}
}
