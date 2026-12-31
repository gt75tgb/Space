using System;
using System.Linq;
using Godot;

// Host only: an invader who flies an enemy instead of the game. The enemy keeps its speed, its
// guns, its warnings and its pauses. What changes is who decides: it goes where the invader
// steers, and it attacks when they hold the trigger.
//
// The trick behind it: the target of a flown enemy is no ship, but a point that nobody sees,
// where the invader aims. So everything that an enemy does with its target follows the aim, and
// hardly any of them have to know about invaders.
public class EnemyPilot
{
	// After this many seconds without any input the game flies it on, so that nobody can hide
	// in a corner
	private const double PatienceTime = 15.0;

	// The point is never closer to the edge of the enemy than this, or it would spin around
	private const float ClosestAim = 45f;

	// And always a bit closer than it can fire
	private const float ReachPart = 0.95f;

	// An empty store has to fill up to this part before it fires again
	private const float LeastCharge = 0.35f;

	private readonly Run _run;
	private ShipInput _input;
	private double _quietFor;
	private bool _isEmpty;

	public long PlayerId { get; }
	public Enemy Enemy { get; }

	// What the enemy has as its target
	public Node2D AimPoint { get; } = new() { Name = "InvaderAim" };

	// Where the mouse of the invader really is
	public Vector2 Aim => _input.Aim;

	// How long it can still fire, from 0 to 1. Fills up while it doesn't.
	public float Charge { get; private set; } = 1f;

	public bool IsEmpty => _isEmpty;

	// For attacks that have a pause of their own
	public bool HoldsTrigger => _input.Fire;

	// For guns that would never stop
	public bool MayShoot => _input.Fire && !_isEmpty;

	public bool IsGone => _quietFor > PatienceTime;

	// In every direction, on the screen
	public Vector2 Way => new Vector2(_input.Turn, -_input.Thrust).LimitLength(1f);

	public EnemyPilot(Run run, long playerId, Enemy enemy)
	{
		_run = run;
		PlayerId = playerId;
		Enemy = enemy;
		_input = new ShipInput(0f, 0f, enemy.GlobalPosition + Vector2.Up.Rotated(enemy.Rotation) * 400f, false, 0, 0, true);
		run.AddEffect(AimPoint);
		PlaceAim();
	}

	public void SetInput(ShipInput input)
	{
		// A mouse that somebody has bumped into doesn't fly anything
		if (input.Fire || input.Thrust != 0f || input.Turn != 0f)
			_quietFor = 0.0;

		_input = input;
	}

	// Nobody has the trigger any more, for example while the menu is open
	public void LetGo() => _input = _input with { Fire = false, Thrust = 0f, Turn = 0f };

	public void Tick(double delta)
	{
		_quietFor += delta;
		PlaceAim();
	}

	private void PlaceAim()
	{
		Vector2 way = _input.Aim - Enemy.GlobalPosition;
		float closest = Enemy.Size + ClosestAim;

		if (way.Length() < closest)
			way = (way.Length() > 1f ? way.Normalized() : Vector2.Up.Rotated(Enemy.Rotation)) * closest;

		AimPoint.GlobalPosition = Enemy.GlobalPosition + way.LimitLength(Mathf.Max(Enemy.PilotReach * ReachPart, closest));
	}

	// Called by the enemy after its guns. The pause between two shots counts too, or somebody
	// who only taps would fire twice as much as the game does.
	public void CountFire(bool isFiring, (double Fire, double Pause) rhythm, double delta)
	{
		if (rhythm.Fire <= 0.0)
		{
			Charge = 1f;
			_isEmpty = false;
			return;
		}

		Charge = Mathf.Clamp(Charge + (float)(isFiring ? -delta / rhythm.Fire : delta / Math.Max(rhythm.Pause, 0.01)), 0f, 1f);

		if (Charge <= 0f)
			_isEmpty = true;
		else if (Charge >= LeastCharge)
			_isEmpty = false;
	}

	// The ship of the party that is closest to where they aim, for what flies by itself after
	// it was fired. Null when there is none.
	public Ship FindPrey()
	{
		return _run.Ships
			.Where(ship => !ship.IsQueuedForDeletion() && !ship.IsHidden)
			.MinBy(ship => ship.GlobalPosition.DistanceSquaredTo(Aim));
	}

	public void End()
	{
		if (GodotObject.IsInstanceValid(AimPoint))
			AimPoint.QueueFree();
	}
}
