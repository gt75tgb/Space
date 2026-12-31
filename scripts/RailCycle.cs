using System;
using Godot;

// Aims a gun that is built into a ship and only points straight ahead: a line follows the
// target, then it stands still for a moment, and then heavy slugs fly along it. Put a node
// called Rail with this script into the scene, next to a mount with a large slot.
public partial class RailCycle : Node2D
{
	private static readonly Color AimColor = new(1.9f, 0.7f, 0.25f, 0.3f);
	private static readonly Color LockColor = new(2.6f, 1f, 0.35f, 0.85f);

	private const float LineLength = 1700f;

	[Export]
	public double AimTime = 2.2;

	// The end of it, when the line doesn't move any more. Flying away then works.
	[Export]
	public double LockTime = 0.8;

	[Export]
	public double RestTime = 6.0;

	// How many slugs fly along the same line, and the seconds between two of them
	[Export]
	public int Shots = 2;

	[Export]
	public double ShotPause = 0.28;

	// How far away from straight ahead it already starts, in radians
	[Export]
	public float StartAngle = 0.2f;

	private Enemy _ship;
	private GunMountScript _mount;

	// Host only
	private double _aimLeft;
	private double _restLeft;
	private double _shotIn;
	private int _shotsLeft;

	// Seconds until it can aim again, below 0 when it can
	public double RestLeft => IsBusy ? RestTime : _restLeft;

	public bool IsAiming => _aimLeft > 0.0;

	// Whether the ship has to keep pointing where it points
	public bool IsLocked => _shotsLeft > 0 || (IsAiming && _aimLeft <= LockTime);
	public bool IsBusy => IsAiming || _shotsLeft > 0;

	public void Setup(Enemy ship)
	{
		_ship = ship;
		RestTime *= ship.PauseFactor;
		_mount = ship.Mounts.Find(mount => mount.SlotType == SlotType.Large);
		_restLeft = 2.0 + Mathf.PosMod(ship.Id, 4);
	}

	// Host only. True when everybody has to see the warning now. Can start is asked last,
	// because asking takes the turn of the ship.
	public bool Tick(double delta, Func<bool> canStart, Action<int> fire)
	{
		if (_shotsLeft > 0)
		{
			_shotIn -= delta;

			if (_shotIn > 0.0)
				return false;

			_shotsLeft--;
			_shotIn = ShotPause;
			fire(_ship.Mounts.IndexOf(_mount));

			if (_shotsLeft == 0)
				_restLeft = RestTime;

			return false;
		}

		if (IsAiming)
		{
			_aimLeft -= delta;

			if (!IsAiming)
			{
				_shotsLeft = Shots;
				_shotIn = 0.0;
			}

			return false;
		}

		_restLeft -= delta;

		if (_restLeft > 0.0 || !canStart())
			return false;

		_aimLeft = AimTime;
		return true;
	}

	// Host only
	public void Break()
	{
		_aimLeft = 0.0;
		_shotsLeft = 0;
		_restLeft = RestTime;
	}

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		if (_ship == null || _ship.WarningLeft <= 0.0 || !_ship.IsAlive)
			return;

		bool isLocked = _ship.WarningLeft <= LockTime;
		Vector2 from = _mount.Gun.MuzzlePosition;
		Vector2 to = from + Vector2.Right.Rotated(_mount.Gun.FireRotation) * LineLength;

		DrawLine(ToLocal(from), ToLocal(to), isLocked ? LockColor : AimColor, isLocked ? 4f : 2f, true);
	}
}
