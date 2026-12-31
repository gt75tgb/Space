using Godot;

// The boss of the first sector. A large ship with everything that the party has met so
// far: two hangars, two launchers for heavy missiles and two small guns. Below half of
// its hull it fires more missiles and builds its craft faster.
public partial class Vanguard : HangarShip
{
	// From its middle, pointing up
	private static readonly Vector2[] Launchers = { new(-78f, -96f), new(78f, -96f) };

	private const double SalvoPause = 8.0;
	private const double FastPause = 5.5;
	private const double WarningTime = 1.1;

	// Seconds between two missiles of the same salvo
	private const double ShotPause = 0.35;
	private const int SalvoSize = 2;
	private const int BigSalvoSize = 4;

	private const float FastBuild = 1.8f;

	[Export]
	public PackedScene HeavyMissile;

	private double _salvoIn = SalvoPause;
	private double _shotIn;
	private int _left;
	private bool _isAngry;

	// It shows its launchers instead of a lane
	public override bool DrawsOwnWarning => true;

	protected override void Move(double delta)
	{
		base.Move(_isAngry ? delta * FastBuild : delta);

		if (Target == null)
			return;

		if (!_isAngry && Hull < MaxHull / 2f)
		{
			_isAngry = true;
			Run.Say("The Vanguard opens all of its launchers!", true);
		}

		if (_left > 0)
		{
			FireNext(delta);
			return;
		}

		bool wasWaiting = _salvoIn > WarningTime;

		// Shows its salvo only when an invader wants it
		if (wasWaiting && _salvoIn - delta <= WarningTime && !MayStrike)
			return;

		_salvoIn -= delta;

		if (wasWaiting && _salvoIn <= WarningTime)
			Warn(WarningTime);

		if (_salvoIn > 0.0)
			return;

		_salvoIn = _isAngry ? FastPause : SalvoPause;
		_left = _isAngry ? BigSalvoSize : SalvoSize;
		_shotIn = 0.0;
	}

	// One launcher after the other
	private void FireNext(double delta)
	{
		_shotIn -= delta;

		if (_shotIn > 0.0)
			return;

		_shotIn = ShotPause;
		_left--;

		Vector2 place = ToGlobal(Launchers[_left % Launchers.Length]);
		HandOver(Run.SpawnEnemy(HeavyMissile, place, place.AngleToPoint(Target.GlobalPosition) + Mathf.Pi / 2f));
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (WarningLeft <= 0.0)
			return;

		float part = 1f - (float)(WarningLeft / WarningTime);

		foreach (Vector2 place in Launchers)
		{
			DrawCircle(place, 10f + 14f * part, new Color(2.4f, 0.6f, 0.3f, 0.35f));
			DrawArc(place, 34f - 18f * part, 0f, Mathf.Tau, 28, new Color(2.4f, 0.6f, 0.3f, 0.9f), 3f);
		}
	}
}
