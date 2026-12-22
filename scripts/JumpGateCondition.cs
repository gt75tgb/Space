using Godot;

// A gate that lets enemies through until it is destroyed.
public partial class JumpGateCondition : FightCondition
{
	public const string GateScene = "res://enemies/jump_gate.tscn";

	private const float Closest = 900f;
	private const float Furthest = 1500f;

	public override void Prepare(ArrivalPlanner arrivals)
	{
		PackedScene gate = Effects.Load(GateScene);
		float size = GameData.GetEnemy(gate).Size;

		Vector2 place = arrivals.FindSpot(size, Closest, Furthest) ??
			arrivals.FindFree(arrivals.PartyCenter + Vector2.Up * Closest, size);

		Run.SpawnEnemy(gate, place, 0f);
	}
}
