using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// When the lasers of an enemy are on: a thin line shows where they point, then they burn
// and get stronger, and then they rest. Put a node called Lasers with this script into the
// scene of an enemy with a GrowingBeamGun. Everything else on the ship fires as always.
public partial class LaserCycle : Node2D
{
	private static readonly Color LineColor = new(1.9f, 0.22f, 0.15f);

	// Not all enemies of a kind start at the same time
	private const int Starts = 4;

	[Export]
	public double WarnTime = 0.6;

	[Export]
	public double BurnTime = 4.0;

	[Export]
	public double RestTime = 5.0;

	// Until the first time, and up to three seconds more
	[Export]
	public double FirstRest = 1.0;

	// One of them after the other instead of all together
	[Export]
	public bool TakesTurns = false;

	// At the end of the warning. The first moment of it is thinner.
	[Export]
	public float LineWidth = 1.8f;

	private readonly List<GunMountScript> _lasers = new();
	private Enemy _ship;

	// Host only
	private double _warnLeft;
	private double _burnLeft;
	private double _restLeft;

	// How many warnings there were, which says whose turn it is. Every machine counts them.
	private int _warnings;

	// Seconds until they can burn again, below 0 when they can
	public double RestLeft => IsBusy ? RestTime : _restLeft;

	public bool IsWarning => _warnLeft > 0.0;
	public bool IsBurningNow => _burnLeft > 0.0;
	public bool IsBusy => IsWarning || IsBurningNow;

	public void Setup(Enemy ship, List<GunMountScript> mounts)
	{
		_ship = ship;
		RestTime *= ship.PauseFactor;
		_lasers.AddRange(mounts.Where(mount => mount.Gun is GrowingBeamGun));
		_restLeft = FirstRest + Mathf.PosMod(ship.Id, Starts);

		foreach (GunMountScript mount in _lasers)
			mount.Gun.Kind = DamageKind.Energy;
	}

	// Host only
	public bool IsBurning(GunMountScript mount) => IsBurningNow && HasTurn(mount);

	private bool HasTurn(GunMountScript mount)
	{
		return !TakesTurns || _lasers.IndexOf(mount) == _warnings % _lasers.Count;
	}

	// Host only. True when everybody has to see the warning now. Can start is only asked
	// when they have rested, because asking takes the turn of the ship.
	public bool Tick(double delta, Func<bool> canStart)
	{
		if (IsWarning)
		{
			_warnLeft -= delta;

			if (!IsWarning)
				_burnLeft = BurnTime;

			return false;
		}

		if (IsBurningNow)
		{
			_burnLeft -= delta;

			if (!IsBurningNow)
				_restLeft = RestTime;

			return false;
		}

		_restLeft -= delta;

		if (_restLeft > 0.0 || !canStart())
			return false;

		_warnLeft = WarnTime;
		return true;
	}

	// On every machine
	public void OnWarned() => _warnings++;

	// Host only, when something stops the ship
	public void Break()
	{
		foreach (GunMountScript mount in _lasers)
			mount.Gun.TryFire(false, 0.0);

		_warnLeft = 0.0;
		_burnLeft = 0.0;
		_restLeft = RestTime;
	}

	public override void _Process(double delta) => QueueRedraw();

	// Lines where the beams are going to be
	public override void _Draw()
	{
		if (_ship == null || _ship.WarningLeft <= 0.0 || !_ship.IsAlive)
			return;

		float part = 1f - (float)(_ship.WarningLeft / WarnTime);
		var color = new Color(LineColor, 0.25f + 0.4f * part);

		foreach (GunMountScript mount in _lasers.Where(HasTurn))
		{
			Vector2 from = mount.Gun.MuzzlePosition;
			Vector2 to = from + Vector2.Right.Rotated(mount.Gun.FireRotation) * _ship.FireRange;

			DrawLine(ToLocal(from), ToLocal(to), color, LineWidth * (0.5f + 0.5f * part), true);
		}
	}
}
