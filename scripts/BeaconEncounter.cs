using System.Linq;
using Godot;

// Won by staying near the beacon long enough. A full party has two beacons to
// hold at the same time. Progress is the seconds left.
public partial class BeaconEncounter : CombatEncounter
{
	private static readonly Color ZoneColor = new(0.4f, 1.3f, 0.8f);

	[Export]
	public float HoldSeconds = 90f;

	[Export]
	public float ZoneRadius = 600f;

	private const int PlayersForTwo = 4;

	// Where two beacons are, and how big their circles
	private static readonly Vector2 TwoBeaconsAt = new(720f, 0f);
	private const float TwoZonesRadius = 520f;

	// The middle of every circle
	private Vector2[] _zones = { Vector2.Zero };

	protected override MoreEnemies More => MoreEnemies.WhenQuiet;

	public override bool IsWon => Progress <= 0f;

	public override void _Ready()
	{
		base._Ready();
		Progress = HoldSeconds;

		// Everyone has the same party when the fight opens
		if (Run.PlayerCount < PlayersForTwo)
			return;

		_zones = new[] { -TwoBeaconsAt, TwoBeaconsAt };
		ZoneRadius = TwoZonesRadius;

		Node2D beacon = GetNode<Node2D>("Beacon");
		var second = (Node2D)beacon.Duplicate();

		beacon.Position = _zones[0];
		second.Position = _zones[1];
		AddChild(second);
	}

	public override void Tick(double delta)
	{
		base.Tick(delta);

		// One ship in a circle is enough. With only one of two circles held it
		// takes twice as long.
		int held = _zones.Count(zone =>
			Run.Ships.Any(ship => ship.GlobalPosition.DistanceTo(zone) < ZoneRadius));

		Progress = Mathf.Max(Progress - (float)delta * held / _zones.Length, 0f);
	}

	public override string GetStatus()
	{
		return Words.T($"{base.GetStatus()} ({Mathf.CeilToInt(Progress)} s left)");
	}

	public override void _Draw()
	{
		base._Draw();

		foreach (Vector2 zone in _zones)
		{
			DrawCircle(zone, ZoneRadius, new Color(ZoneColor, 0.05f));
			DrawArc(zone, ZoneRadius, 0f, Mathf.Tau, 96, new Color(ZoneColor, 0.7f), 4f);
		}
	}
}
