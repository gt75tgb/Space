using Godot;

// One enemy that is on its way, and where it is going to appear. With Jumps it
// comes out of hyperspace there, and a flash warns of it.
public readonly record struct Arrival(
	PackedScene Enemy,
	EnemyVariant Variant,
	PrimeTrick Trick,
	bool IsLeader,
	bool IsFixed,
	Vector2 Position,
	float Rotation,
	bool Jumps,
	int Chain = 0,
	float Toughness = 1f)
{
	// The invader who flies it, 0 for nobody
	public long FlownBy { get; init; }
}
