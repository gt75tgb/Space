using Godot;

// Two small wormholes on both sides of the party, with small craft.
public class CutOffSurprise : Surprise
{
	private const double OpenTime = 2.6;
	private const double CloseTime = 1.4;
	private const float Distance = 720f;
	private const float Size = 62f;

	// Out of each of them, for every player
	private const int Drones = 3;
	private const int Bombers = 2;
	private const int MostPlayers = 2;

	private readonly Vector2[] _places = new Vector2[2];
	private double _opensIn;
	private bool _hasCome;

	public override bool KeepsFightOpen => HasStarted && !_hasCome;

	protected override void Start()
	{
		Vector2 center = Arrivals.PartyCenter;
		float angle = Run.Luck.Randf() * Mathf.Tau;

		for (int i = 0; i < _places.Length; i++)
		{
			_places[i] = Arrivals.FindFree(center + Vector2.FromAngle(angle + i * Mathf.Pi) * Distance, Size);
			Run.SendTwist(TwistView.Wormhole, _places[i], Size, (float)(OpenTime + CloseTime));
		}

		_opensIn = OpenTime;
		Run.Say("Two wormholes, one on each side of us!", true);
	}

	protected override void Go(double delta)
	{
		if (_hasCome)
			return;

		_opensIn -= delta;

		if (_opensIn > 0.0)
			return;

		_hasCome = true;

		int parties = Mathf.Min(Run.PlayerCount, MostPlayers);

		foreach (Vector2 place in _places)
		{
			Send("drone", Drones * parties, place);
			Send("strike_craft", Bombers * parties, place);
		}
	}

	private void Send(string scene, int count, Vector2 place)
	{
		for (int i = 0; i < count; i++)
		{
			Vector2 way = Vector2.FromAngle(i * Mathf.Tau / count + (scene == "drone" ? 0f : 0.6f));
			Enemy enemy = Run.SpawnEnemy(Load(scene), place + way * 22f, way.Angle() + Mathf.Pi / 2f);

			enemy.LeavesTo = Encounter.KeepInside(place + way * 130f);
		}
	}
}
