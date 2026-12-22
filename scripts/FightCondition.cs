using Godot;

// A special rule for a whole fight. Every machine has one of these, and only the
// host calls Tick. What comes by itself at the same time everywhere isn't sent.
public abstract partial class FightCondition : Node2D
{
	protected Run Run { get; private set; }
	protected CombatEncounter Encounter { get; private set; }

	public static FightCondition Create(TwistKind kind)
	{
		return kind switch
		{
			TwistKind.MeteorShower => new MeteorShower(),
			TwistKind.SolarFlare => new SolarFlare(),
			TwistKind.JumpGate => new JumpGateCondition(),
			TwistKind.DarkSpace => new DarkSpace(),
			TwistKind.IonStorm => new IonStorm(),
			_ => null
		};
	}

	// Called before it enters the tree
	public void Setup(Run run, CombatEncounter encounter)
	{
		Run = run;
		Encounter = encounter;
	}

	// Host only, while the game is still paused
	public virtual void Prepare(ArrivalPlanner arrivals)
	{
	}

	// Host only, every tick of the fight
	public virtual void Tick(double delta)
	{
	}

	// The host has said something about it
	public virtual void Show(TwistView view, Vector2 place, float seconds)
	{
	}

	// Changes for the ships of the party, 1 is normal
	public virtual float EnergyCost => 1f;
	public virtual float ShieldSpeed => 1f;

	// Whether an enemy can be seen, and has an arrow
	public virtual bool CanBeSeen(Enemy enemy) => true;
	public virtual bool HasArrows => true;
}
