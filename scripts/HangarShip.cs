using System.Collections.Generic;
using Godot;

// An enemy with one or two hangars. The Carrier lets its fighters defend it while
// the bombers attack, and the Escort carrier only defends others.
public partial class HangarShip : OrbitingEnemy
{
	[Export]
	public int Fighters = 0;

	[Export]
	public int Bombers = 0;

	// Normal ones without this
	[Export]
	public PackedScene FighterScene;

	// Seconds until a lost craft is replaced
	[Export]
	public double BuildTime = 8.0;

	// Its fighters protect the biggest one close by instead of only this ship
	[Export]
	public bool Escorts = false;

	// How far to each side of the middle the two hangars are
	[Export]
	public float HangarSide = 30f;

	private readonly List<HangarBay> _bays = new();

	// How much faster than normal it builds right now
	protected float BuildPace { get; set; } = 1f;

	protected override void Arrive()
	{
		base.Arrive();

		// A leader gets more of them with more players, like it gets tougher
		int more = IsLeader ? Run.PlayerCount - 1 : 0;

		if (Fighters > 0)
			AddBay(FighterScene ?? Effects.Load("res://enemies/enemy_fighter.tscn"), Fighters + more).Wing.OnlyDefends = Escorts;

		if (Bombers > 0)
			AddBay(Effects.Load("res://enemies/enemy_bomber.tscn"), Bombers + more).Wing.OnlyAttacks = true;
	}

	private HangarBay AddBay(PackedScene scene, int size)
	{
		var bay = new HangarBay(Run, this, 0, _bays.Count, scene, size, BuildTime)
		{
			Exit = new Vector2(_bays.Count == 0 ? -HangarSide : HangarSide, 0f)
		};

		_bays.Add(bay);
		return bay;
	}

	protected override void Move(double delta)
	{
		base.Move(delta);

		foreach (HangarBay bay in _bays)
			bay.Tick(delta * BuildPace);
	}
}
