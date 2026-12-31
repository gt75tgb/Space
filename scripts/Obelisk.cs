using Godot;

// Lithoid artillery. Fires three heavy slugs along the line that it has shown, from far away,
// and stands still for it. Its small guns only help when somebody comes close.
public partial class Obelisk : Enemy
{
	[Export]
	public float StayDistance = 880f;

	private RailCycle _rail;

	public override bool DrawsOwnWarning => true;

	public override double? StrikeIn => _rail?.RestLeft;

	protected override bool MayFire(int mount) => Mounts[mount].SlotType != SlotType.Large;

	public override void _Ready()
	{
		base._Ready();
		_rail = GetNode<RailCycle>("Rail");
		_rail.Setup(this);
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 way = Target.GlobalPosition - GlobalPosition;

		if (_rail.Tick(delta, () => CanAim(way), i => Run.FireGun(Id, Mounts, i)))
			Warn(_rail.AimTime);

		if (!_rail.IsLocked)
			TurnToward(way, delta);

		if (_rail.IsBusy)
			Fly(Vector2.Zero, delta);
		else
			FlyToFight(Run.Encounter.KeepInside(Target.GlobalPosition - way.Normalized() * StayDistance), delta);
	}

	private bool CanAim(Vector2 way)
	{
		return !IsQuiet &&
			way.Length() < FireRange &&
			Mathf.Abs(Vector2.Up.Rotated(Rotation).AngleTo(way)) < _rail.StartAngle &&
			Run.Encounter.HasClearView(this, Target.GlobalPosition) &&
			Run.Encounter.Director.MayAttack(this);
	}

	public override void Stun(double seconds)
	{
		base.Stun(seconds);
		_rail.Break();
	}
}
