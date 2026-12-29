using System.Linq;
using Godot;

// Energy weapons need less power, and shields charge slower. Lightning far away
// shows that something is different here.
public partial class IonStorm : FightCondition
{
	private const float ShortestPause = 0.6f;
	private const float LongestPause = 2.6f;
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
			_nextIn = Run.Luck.RandfRange(ShortestPause, LongestPause);
			_flashLeft = FlashTime;
			_bolt = CreateBolt();
		}

		QueueRedraw();
	}

	// Somewhere around what the players here see
	private Vector2[] CreateBolt()
	{
		Vector2[] centers = Run.ViewCenters.ToArray();
		Vector2 place = centers[GD.Randi() % centers.Length] +
			Vector2.FromAngle(Run.Luck.Randf() * Mathf.Tau) * Run.Luck.RandfRange(250.0f, 1100.0f);
		Vector2 way = Vector2.FromAngle(Run.Luck.Randf() * Mathf.Tau) * 46f;
		var points = new Vector2[10];

		for (int i = 0; i < points.Length; i++)
		{
			points[i] = place;
			place += way.Rotated(Run.Luck.RandfRange(-0.9f, 0.9f));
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
