using System.Linq;
using Godot;

// Host only. Something that happens once in the middle of a fight, and that
// nobody knows before.
public abstract class Surprise
{
	// It never comes in the first seconds, and not much later than that when the
	// enemies take long to destroy
	private const double EarliestTime = 20.0;
	private const double LatestTime = 60.0;
	private const float HalfGone = 0.5f;

	protected Run Run { get; private set; }
	protected CombatEncounter Encounter { get; private set; }
	protected ArrivalPlanner Arrivals { get; private set; }

	protected double Time { get; private set; }

	public bool HasStarted { get; private set; }

	// The fight can't be won before this is over
	public virtual bool KeepsFightOpen => false;

	public static Surprise Create(TwistKind kind)
	{
		return kind switch
		{
			TwistKind.Wormhole => new WormholeSurprise(),
			TwistKind.Veteran => new VeteranSurprise(),
			TwistKind.FallingBack => new FallingBackSurprise(),
			TwistKind.Friend => new FriendSurprise(),
			TwistKind.Wreck => new WreckSurprise(),
			TwistKind.Overload => new OverloadSurprise(),
			TwistKind.CutOff => new CutOffSurprise(),
			TwistKind.Nemesis => new NemesisSurprise(),
			_ => null
		};
	}

	public void Setup(Run run, CombatEncounter encounter, ArrivalPlanner arrivals)
	{
		Run = run;
		Encounter = encounter;
		Arrivals = arrivals;
	}

	// Called every tick, also after it has started
	public void Tick(double delta)
	{
		Time += delta;

		if (HasStarted)
		{
			Go(delta);
			return;
		}

		if (Time < EarliestTime || (Encounter.ShareLeft > HalfGone && Time < LatestTime))
			return;

		HasStarted = true;
		Start();
	}

	protected abstract void Start();

	// Every tick after that
	protected virtual void Go(double delta)
	{
	}

	// The fight is won
	public virtual void Finish()
	{
	}

	protected static PackedScene Load(string enemy) => Effects.Load($"res://enemies/{enemy}.tscn");

	protected static bool IsGone(Enemy enemy)
	{
		return !GodotObject.IsInstanceValid(enemy) || enemy.IsQueuedForDeletion() || !enemy.IsAlive;
	}

	protected Ship PickShip()
	{
		Ship[] ships = Run.Ships.Where(ship => !ship.IsQueuedForDeletion()).ToArray();
		return ships.Length > 0 ? ships[Run.Luck.Randi() % (uint)ships.Length] : null;
	}
}
