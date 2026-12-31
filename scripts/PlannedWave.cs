using System.Collections.Generic;
using System.Linq;
using Godot;

// Some enemies of the same kind in a wave.
public class PlannedMember
{
	public PackedScene Enemy;
	public int Count;
	public EnemyVariant Variant;

	// Only for prime ones
	public PrimeTrick Trick;

	// In the second row of a squad
	public bool IsBehind;

	// Left out when there are fewer players by then
	public int MinPlayers = 1;

	// The invader who flies it, 0 for nobody
	public long FlownBy;

	public int Cost => GameData.GetEnemy(Enemy).Cost * Count *
		(Variant == EnemyVariant.Prime ? global::Enemy.PrimeCostFactor : 1);
}

// A wave the way it will really come, after the planner has decided who is in
// it and how it arrives.
public class PlannedWave
{
	public List<PlannedMember> Members = new();

	// Null for the waves that belong to the fight itself
	public SquadData Squad;

	public ArrivalKind Kind;

	// Only for ArrivalKind.AtPlace
	public Vector2 Position;
	public float FacingDegrees;
	public float Spacing;

	// Seconds after the start of the fight, and after the wave before it
	public float Time;
	public float Delay;
	public bool ComesWhenClear;

	// The one time that more of them come in the middle of a fight
	public bool IsReinforcement;

	// Most of it are strong enemies that have taken the place of its small ones
	public bool IsHeavy;

	// An invader has picked it, so it always comes at the start
	public bool IsBought;

	// Already in the arena when the party gets there
	public bool IsThere => Time <= 0f && Kind != ArrivalKind.Hangar;

	// Left out when there are fewer players by then
	public int MinPlayers = 1;

	public bool IsFixed;
	public bool IsLeader;

	// See WaveData
	public int Chain;
	public float Toughness = 1f;

	// Where everyone appears, null until somebody has to know it
	public List<Arrival> Arrivals;

	public int Cost => Members.Sum(member => member.Cost);
}
