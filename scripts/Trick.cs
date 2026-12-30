using Godot;

// What a prime enemy does besides being stronger. The host decides everything, and only
// tells the others a new State when it changes. Every machine draws the sign for it.
public abstract class Trick
{
	// Above 1, so that it glows. All signs are red, because the other colors mean
	// something else.
	protected static readonly Color SignColor = new(2.2f, 0.4f, 0.55f);

	protected Enemy Enemy { get; private set; }
	protected Run Run { get; private set; }

	// The same on every machine. What it means is different for each of them, 0 is the start.
	public int State { get; private set; }

	public void Setup(Run run, Enemy enemy)
	{
		Run = run;
		Enemy = enemy;
	}

	// Host only
	protected void SetState(int state)
	{
		if (state != State)
			Run.SendTrick(Enemy, state);
	}

	// Called on every machine
	public void Show(int state)
	{
		int before = State;

		State = state;
		OnChanged(before);
	}

	protected virtual void OnChanged(int before)
	{
	}

	// Host only, every tick while it is awake
	public virtual void Tick(double delta)
	{
	}

	// Host only. What is left of the damage of a hit, before it is counted.
	public virtual float GetFactor(DamageKind kind) => 1f;

	// Host only. Can give a part of a hit to somebody else, and returns the rest.
	public virtual float Share(float damage, DamageKind kind, Attacker attacker) => damage;

	// Host only, after a hit that has really taken something away
	public virtual void OnHurt(float damage, DamageKind kind, Attacker attacker)
	{
	}

	// Host only, when one of its guns has fired
	public virtual void OnFired()
	{
	}

	// Host only, when another enemy was destroyed
	public virtual void OnLoss(Enemy other)
	{
	}

	// Host only
	public virtual bool MayFire => true;
	public virtual float FireSpeed => 1f;

	// Host only. Who it attacks, null to leave that to the director.
	public virtual Node2D PickTarget() => null;

	// On every machine. The canvas has its middle on the enemy and never turns.
	public virtual void Draw(EnemyStatus canvas)
	{
	}

	// Who can be helped, or can help
	protected bool IsMate(Enemy other)
	{
		return other != Enemy &&
			GodotObject.IsInstanceValid(other) &&
			!other.IsQueuedForDeletion() &&
			other.IsAlive &&
			other.Counts &&
			!other.IsFriendly &&
			!other.IsObstacle;
	}

	protected float GetDistance(Node2D other) => Enemy.GlobalPosition.DistanceTo(other.GlobalPosition);

	// From the edge of the one to the edge of the other
	protected void DrawLineTo(EnemyStatus canvas, Node2D other, float size, float strength, float width)
	{
		Vector2 way = canvas.ToLocal(other.GlobalPosition);

		if (way.Length() < Enemy.Size + size)
			return;

		Vector2 ahead = way.Normalized();

		canvas.DrawLine(ahead * Enemy.Size * 1.1f, way - ahead * size, new Color(SignColor, strength), width);
	}
}
