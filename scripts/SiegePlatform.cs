using System.Linq;
using Godot;

// Artillery that never moves. Circles show where its shells land, and it can't
// reach anybody who is close.
public partial class SiegePlatform : Enemy
{
	// It picks a ship by itself
	public override bool CanBeFlown => false;

	// Closer than this nobody gets hit
	[Export]
	public float SafeDistance = 450f;

	[Export]
	public int Shells = 4;

	[Export]
	public double ShellPause = 0.75;

	[Export]
	public double SalvoPause = 6.5;

	[Export]
	public float Scatter = 150f;

	// It can't be hurt while a flak turret still guards it
	[Export]
	public bool IsGuarded = false;

	// The same as in the scene of its shells
	private const float ShellSpeed = 620f;

	private static readonly Color SafeColor = new(0.45f, 1.4f, 0.8f);

	private double _fireIn = 4.0;
	private int _shellsLeft;
	private float _shotDistance;
	private Ship _aim;

	public override float ShotDistance => _shotDistance;
	public override bool TakesTurns => false;

	// It decides by itself when every shell comes
	protected override bool WantsToFire => false;

	protected override bool IsShut =>
		IsGuarded && Run.Enemies.Any(enemy => enemy is FlakTurret && enemy.IsAlive);

	public override void _Process(double delta) => QueueRedraw();

	protected override void Move(double delta)
	{
		_fireIn -= delta;

		if (_fireIn > 0.0)
			return;

		if (_shellsLeft == 0)
		{
			Ship[] ships = Run.Ships.Where(CanReach).ToArray();

			if (ships.Length == 0)
			{
				_fireIn = 1.0;
				return;
			}

			_aim = ships[GD.Randi() % (uint)ships.Length];
			_shellsLeft = Shells + Run.PlayerCount - 1;
		}

		_shellsLeft--;
		_fireIn = _shellsLeft > 0 ? ShellPause : SalvoPause;

		if (!IsInstanceValid(_aim) || !CanReach(_aim))
			return;

		GunMountScript mount = Mounts[0];
		float flight = GlobalPosition.DistanceTo(_aim.Position) / ShellSpeed;
		Vector2 place = _aim.Position + _aim.LinearVelocity * flight +
			Vector2.FromAngle(GD.Randf() * Mathf.Tau) * GD.Randf() * Scatter;

		mount.GlobalRotation = mount.GlobalPosition.AngleToPoint(place) + Mathf.Pi / 2f;
		_shotDistance = mount.Gun.MuzzlePosition.DistanceTo(place);
		Run.FireGun(Id, Mounts, 0);
	}

	// Its armor is made against everything that comes from far away
	private const float FarRoom = 140f;
	private const float FarDamage = 0.3f;

	protected override void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
		bool isClose = Run.Ships.Any(ship =>
			ship.Position.DistanceTo(GlobalPosition) < SafeDistance + FarRoom);

		base.Hurt(isClose ? damage : damage * FarDamage, kind, ignoresShields);
	}

	private bool CanReach(Ship ship)
	{
		return !ship.IsQueuedForDeletion() &&
			Run.Encounter.CanSee(this, ship) &&
			ship.Position.DistanceTo(GlobalPosition) > SafeDistance;
	}

	public override void _Draw()
	{
		DrawArc(Vector2.Zero, SafeDistance, 0f, Mathf.Tau, 90, new Color(SafeColor, 0.4f), 3f);
		DrawCircle(Vector2.Zero, SafeDistance, new Color(SafeColor, 0.02f));
	}
}
