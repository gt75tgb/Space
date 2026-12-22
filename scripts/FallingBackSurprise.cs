using System.Linq;
using Godot;

// Everybody who is left gathers behind a rock and waits there.
public class FallingBackSurprise : Surprise
{
	// They come out again when a ship is this close, or after this long
	private const float FoundDistance = 620f;
	private const double LongestTime = 35.0;

	private Vector2 _place;
	private double _time;
	private Enemy[] _enemies = { };

	protected override void Start()
	{
		_enemies = Run.Enemies
			.Where(enemy =>
				enemy.Counts &&
				enemy.IsAlive &&
				!enemy.IsFriendly &&
				!enemy.IsObstacle &&
				enemy.Speed > 0f &&
				enemy.TakesTurns &&
				!enemy.IsSmall &&
				!enemy.IsFleeing)
			.ToArray();

		// Too few of them to look like anything
		if (_enemies.Length < 2)
			return;

		_place = Arrivals.FindRefuge();

		for (int i = 0; i < _enemies.Length; i++)
		{
			Vector2 around = Vector2.FromAngle(i * Mathf.Tau / _enemies.Length) * (70f + 14f * _enemies.Length);
			_enemies[i].Refuge = Encounter.KeepInside(_place + around);
		}

		Run.Say($"They are falling back to the {Radio.GetDirection(Arrivals.PartyCenter, _place)}", false);
	}

	protected override void Go(double delta)
	{
		if (_enemies.Length == 0)
			return;

		_time += delta;

		bool isFound = Run.Ships.Any(ship => ship.Position.DistanceTo(_place) < FoundDistance);

		if (!isFound && _time < LongestTime)
			return;

		foreach (Enemy enemy in _enemies.Where(enemy => !IsGone(enemy)))
			enemy.Refuge = null;

		_enemies = new Enemy[0];
	}
}
