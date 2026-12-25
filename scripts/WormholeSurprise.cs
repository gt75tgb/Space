using System.Collections.Generic;
using System.Linq;
using Godot;

// A wormhole opens close to a ship, and something much bigger than the others
// comes out of it.
public class WormholeSurprise : Surprise
{
	// Seconds until somebody comes out, and how long it stays open after that
	private const double OpenTime = 3.0;
	private const double CloseTime = 2.0;

	// Free space between the ship and what comes out. Normal enemies arrive a lot
	// further away.
	private const float Room = 250f;

	// How far it flies before it starts to fight
	private const float ExitDistance = 190f;
	private const float ExitAngle = 1.25f;

	private const int Bounty = 75;

	// When the party is nearly gone, help comes instead
	private const float TooWeak = 0.3f;

	private const int LateRow = 8;
	private const int PlayersForEscort = 3;
	private const int EscortSize = 2;
	private const int WardenLevel = 8;

	private readonly record struct Opponent(
		string Scene,
		float HullShare,
		string Companion = null,
		int Companions = 0);

	private Opponent _opponent;
	private Vector2 _place;
	private Vector2 _exit;
	private double _opensIn;
	private Enemy _enemy;
	private bool _isOver;
	private FriendSurprise _help;

	public override bool KeepsFightOpen => HasStarted && !_isOver;

	private Opponent PickOpponent()
	{
		var options = new List<Opponent>();

		if (Run.Depth < LateRow)
		{
			// They have already lost a fight somewhere else
			options.Add(new Opponent("cruiser", 0.5f));
			options.Add(new Opponent("carrier", 0.6f));
		}
		else
		{
			options.Add(new Opponent("cruiser", 1f));
			options.Add(new Opponent("carrier", 1f, "drone", 2));
			options.Add(new Opponent("ace", 1f));

			if (Run.Rules.Level >= WardenLevel)
				options.Add(new Opponent("warden", 0.8f));
		}

		return options[(int)(Run.Luck.Randi() % (uint)options.Count)];
	}

	protected override void Start()
	{
		Ship ship = PickShip();

		if (ship == null)
		{
			_isOver = true;
			return;
		}

		if (Run.Ships.Average(other => Run.GetHullShare(other.OwnerId)) < TooWeak)
		{
			_help = new FriendSurprise();
			_help.Setup(Run, Encounter, Arrivals);
			_help.Come();
			_isOver = true;
			return;
		}

		_opponent = PickOpponent();

		float size = GameData.GetEnemy(Load(_opponent.Scene)).Size;

		if (Arrivals.FindCloseTo(ship, size, Room) is not Vector2 place)
		{
			_isOver = true;
			return;
		}

		_place = place;

		// Past the ship and not into it
		float way = place.AngleToPoint(ship.Position);
		float side = Run.Luck.Randf() < 0.5f ? 1f : -1f;
		Vector2 one = place + Vector2.FromAngle(way + ExitAngle * side) * ExitDistance;
		Vector2 other = place + Vector2.FromAngle(way - ExitAngle * side) * ExitDistance;

		_exit = Arrivals.IsFreeFor(one, size) ? one : other;
		_exit = Encounter.KeepInside(_exit);
		_opensIn = OpenTime;

		Run.SendTwist(TwistView.Wormhole, place, size, (float)(OpenTime + CloseTime));
		Run.Say("Wormhole opening! Something big is coming through", true);
	}

	protected override void Go(double delta)
	{
		_help?.KeepGoing(delta);

		if (_isOver)
			return;

		if (_enemy == null)
		{
			_opensIn -= delta;

			if (_opensIn <= 0.0)
				ComeOut();

			return;
		}

		if (!IsGone(_enemy))
			return;

		_isOver = true;
		Run.GiveCredits(Bounty, $"It is destroyed. {Run.DescribePay(Bounty)} for everyone");
	}

	private void ComeOut()
	{
		float rotation = _place.AngleToPoint(_exit) + Mathf.Pi / 2f;

		_enemy = Run.SpawnEnemy(Load(_opponent.Scene), _place, rotation);
		_enemy.LeavesTo = _exit;

		if (_opponent.HullShare < 1f)
			_enemy.ComeDamaged(_opponent.HullShare);

		for (int i = 0; i < _opponent.Companions; i++)
			SendCompanion(_opponent.Companion, i, _opponent.Companions);

		if (Run.PlayerCount < PlayersForEscort)
			return;

		for (int i = 0; i < EscortSize; i++)
			SendCompanion("gunship", i, EscortSize);
	}

	private void SendCompanion(string scene, int index, int count)
	{
		Vector2 ahead = (_exit - _place).Normalized();
		Vector2 side = ahead.Orthogonal() * (index - (count - 1) / 2f) * 90f;
		Enemy enemy = Run.SpawnEnemy(Load(scene), _place + side, ahead.Angle() + Mathf.Pi / 2f);

		enemy.LeavesTo = Encounter.KeepInside(_place + side * 3f + ahead * ExitDistance);
	}

	public override void Finish() => _help?.Finish();
}
