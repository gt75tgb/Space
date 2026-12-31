using Godot;

// The elite. Its small weapons fire most of the time, the medium ones take turns,
// and a line shows where the large one is going to fire. Darts come out of its
// hold, and below half of its hull Cutters too.
public partial class Reaver : ReaverShip
{
	private const double SmallRound = 3.4;
	private const double SmallTime = 2.0;

	// One medium weapon after the other, with a break after both
	private const double MediumRound = 7.5;
	private const double MediumTime = 2.5;

	private const double LargePause = 5.5;
	private const double AimTime = 1.8;

	// It can fire this long after the line is gone
	private const double LargeTime = 0.6;

	private const float DesperateBelow = 0.5f;
	private const float DesperateFire = 1.35f;
	private const double CutterPause = 18.0;
	private const int CuttersAtOnce = 2;

	private const float LineLength = 1300f;
	private static readonly Color LineColor = new(2.2f, 0.5f, 0.35f);

	[Export]
	public PackedScene Cutters;

	private double _largeIn = LargePause;
	private double _cuttersIn = 2.0;
	private bool _isDesperate;

	// The line starts at its large weapon, not at the ship
	public override double? StrikeIn => _largeIn - AimTime;

	public override bool DrawsOwnWarning => true;

	protected override bool MayFire(int mount)
	{
		if (!base.MayFire(mount))
			return false;

		switch (Mounts[mount].SlotType)
		{
			case SlotType.Small:
				// Not all of them in the same moment
				return Mathf.PosMod(Age + mount * 0.8, SmallRound) < SmallTime;

			case SlotType.Medium:
				// The first two mounts after the large one
				return Mathf.PosMod(Age + mount * MediumTime, MediumRound) < MediumTime;

			default:
				return _largeIn <= 0.0;
		}
	}

	protected override void Move(double delta)
	{
		base.Move(delta);

		if (Target == null)
			return;

		AimLarge(delta);

		if (!_isDesperate && Hull < MaxHull * DesperateBelow)
			GetDesperate();

		if (_isDesperate)
			SendCutters(delta);
	}

	private void AimLarge(double delta)
	{
		bool wasWaiting = _largeIn > AimTime;

		// Nobody should get a warning when it can't reach them
		if (wasWaiting && _largeIn - delta <= AimTime && (TargetDistance > FireRange || !MayStrike))
			return;

		_largeIn -= delta;

		if (wasWaiting && _largeIn <= AimTime)
			Warn(AimTime);

		if (_largeIn <= -LargeTime)
			_largeIn = LargePause;
	}

	private void GetDesperate()
	{
		_isDesperate = true;
		Run.Say("The Reaver throws everything at you that it has left!", true);

		foreach (GunMountScript mount in Mounts)
			mount.Gun.FireRate *= DesperateFire;
	}

	private void SendCutters(double delta)
	{
		_cuttersIn -= delta;

		if (_cuttersIn > 0.0)
			return;

		_cuttersIn = CutterPause;

		for (int i = 0; i < CuttersAtOnce && Run.Encounter.HasRoom; i++)
		{
			var side = new Vector2(i == 0 ? -120f : 120f, 60f);
			Run.SpawnEnemy(Cutters, ToGlobal(side), Rotation);
		}
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (WarningLeft <= 0.0)
			return;

		GunMountScript large = Mounts.Find(mount => mount.SlotType == SlotType.Large);
		Vector2 ahead = Vector2.Up.Rotated(large.Rotation);
		float part = 1f - (float)(WarningLeft / AimTime);

		DrawLine(large.Position, large.Position + ahead * LineLength, new Color(LineColor, 0.15f + 0.6f * part), 2f + 4f * part);
		DrawArc(large.Position, 46f - 24f * part, 0f, Mathf.Tau, 32, new Color(LineColor, 0.9f), 3f);
	}
}
