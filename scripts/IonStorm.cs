using Godot;

// Energy weapons need less power, and shields charge slower. Lightning far away
// shows that something is different here.
public partial class IonStorm : FightCondition
{
	private const double ShortestPause = 0.6;
	private const double LongestPause = 2.6;
	private const double FlashTime = 0.35;

	private static readonly Color BoltColor = new(0.9f, 0.75f, 2.1f);

	private Vector2[] _bolt = { };
	private double _nextIn = 1.0;
	private double _flashLeft;

	public override float EnergyCost => 0.5f;
	public override float ShieldSpeed => 0.5f;

	public override void _Ready()
	{
		ZIndex = -6;
	}

	public override void _Process(double delta)
	{
		_nextIn -= delta;
		_flashLeft -= delta;

		if (_nextIn <= 0.0)
		{
			_nextIn = GD.RandRange(ShortestPause, LongestPause);
			_flashLeft = FlashTime;
			_bolt = CreateBolt();
		}

		QueueRedraw();
	}

	// Somewhere around what this player sees
	private Vector2[] CreateBolt()
	{
		Vector2 place = Run.ViewCenter +
			Vector2.FromAngle(GD.Randf() * Mathf.Tau) * (float)GD.RandRange(250.0, 1100.0);
		Vector2 way = Vector2.FromAngle(GD.Randf() * Mathf.Tau) * 46f;
		var points = new Vector2[10];

		for (int i = 0; i < points.Length; i++)
		{
			points[i] = place;
			place += way.Rotated((float)GD.RandRange(-0.9, 0.9));
		}

		return points;
	}

	public override void _Draw()
	{
		if (_flashLeft <= 0.0 || _bolt.Length < 2)
			return;

		float strength = (float)(_flashLeft / FlashTime);

		DrawPolyline(_bolt, new Color(BoltColor, 0.10f * strength), 22f);
		DrawPolyline(_bolt, new Color(BoltColor, 0.5f * strength), 2.5f);
	}
}
