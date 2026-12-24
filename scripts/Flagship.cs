using System.Collections.Generic;
using System.Linq;
using Godot;

// The other boss of the first sector. Three hulls next to each other, each with a hangar
// of its own (see FlagshipHangar). It gives its three wings new orders all the time, and
// shows everybody a moment before what they are going to do, see FlagshipOrders.
public partial class Flagship : OrbitingEnemy
{
	// From its middle, pointing up. The number of a hangar is its Chain, and the one in the
	// middle is for the bombers.
	public static readonly Vector2[] HangarPlaces = { new(-156f, -3f), new(0f, -146f), new(156f, -3f) };
	public const int Middle = 1;

	// So that every machine finds the wing of a hangar, see WingSet.Find
	private const int FirstWing = 10;

	private const int WingSize = 4;
	private const int MorePerPlayer = 2;
	private const double BuildTime = 9.0;

	// How much faster the other hangars build for each one that is lost
	private const float FasterPerLoss = 0.25f;

	// Seconds between two orders, and how long they are shown before
	private const double FirstOrder = 5.0;
	private const double OrderPause = 10.0;
	private const double FastPause = 7.0;
	private const double PlanTime = 2.5;

	private readonly record struct Order(Wing Wing, WingOrder Kind, long Target);

	private readonly HangarBay[] _bays = new HangarBay[HangarPlaces.Length];
	private readonly List<Order> _plans = new();
	private double _orderIn = FirstOrder;
	private int _round;
	private bool _isAngry;
	private bool _hasSaid;

	// What is hit where a hangar has been. As long as that is there it is in front.
	private CollisionShape2D[] _hulls;

	public int CraftPerWing => WingSize + MorePerPlayer * (Run.PlayerCount - 1);

	// Only around the hull in the middle, so the hangars on both sides stick out
	protected override Vector2 BubbleSize => new(150f, 500f);

	public FlagshipHangar FindHangar(int number)
	{
		return Run.Enemies.OfType<FlagshipHangar>().FirstOrDefault(hangar => hangar.Chain == number && hangar.IsAlive);
	}

	// Null on a client that hasn't heard of it yet
	public Wing FindWing(int number) => Run.Wings.Find(0, FirstWing + number);

	public override void _Ready()
	{
		base._Ready();
		_hulls = new[] { "LeftHull", "Bow", "RightHull" }.Select(name => GetNode<CollisionShape2D>(name)).ToArray();

		GetNode<FlagshipDecks>("Decks").Setup(this);
		AddChild(new FlagshipOrders(this, Run));
	}

	// On every machine, because each of them draws its own shots
	public override void _Process(double delta)
	{
		if (!_isAngry && !Run.IsPaused && Hull < MaxHull / 2f)
		{
			_isAngry = true;
			FightSounds.PlayWarning(FightSound.BossPhase);
			MusicPlayer.MakeTense();
		}

		for (int i = 0; i < _hulls.Length; i++)
		{
			bool isCovered = FindHangar(i) != null;

			if (_hulls[i].Disabled != isCovered)
				_hulls[i].SetDeferred(CollisionShape2D.PropertyName.Disabled, isCovered);
		}
	}

	// =========================
	// HOST
	// =========================

	protected override void Arrive()
	{
		base.Arrive();

		for (int i = 0; i < _bays.Length; i++)
		{
			if (FindHangar(i) is not { } hangar)
				continue;

			_bays[i] = new HangarBay(
				Run,
				hangar,
				0,
				FirstWing + i,
				Effects.Load(i == Middle ? "res://enemies/enemy_bomber.tscn" : "res://enemies/enemy_fighter.tscn"),
				CraftPerWing,
				BuildTime
			);
			_bays[i].Wing.TakesOrders = true;
		}
	}

	protected override void Move(double delta)
	{
		base.Move(delta);

		int[] left = Enumerable.Range(0, _bays.Length)
			.Where(i => _bays[i] != null && FindHangar(i) != null)
			.ToArray();

		foreach (int i in left)
			_bays[i].Tick(delta * (1f + FasterPerLoss * (_bays.Length - left.Length)));

		if (_isAngry && !_hasSaid)
		{
			_hasSaid = true;
			Run.Say("The Flagship gives its orders faster!", true);
		}

		TickOrders(left, delta);
	}

	private void TickOrders(int[] left, double delta)
	{
		_orderIn -= delta;

		if (_orderIn > 0.0 || Run.Ships.Count == 0)
			return;

		if (_plans.Count > 0)
		{
			GiveOrders();
			_orderIn = (_isAngry ? FastPause : OrderPause) - PlanTime;
			return;
		}

		MakePlans(left);
		_orderIn = PlanTime;

		foreach (Order plan in _plans.Where(plan => plan.Wing.Count > 0))
			Run.SendWingPlan(plan.Wing, plan.Kind, plan.Target, PlanTime);
	}

	private void GiveOrders()
	{
		foreach (Order plan in _plans)
		{
			// Destroyed in the meantime
			long target = plan.Kind == WingOrder.Defend || Run.FindBody(plan.Target) != null
				? plan.Target
				: Run.Ships.First().OwnerId;

			Run.Wings.Give(plan.Wing, plan.Kind, target);
		}

		_plans.Clear();
	}

	// Three rounds that repeat, so that one can learn them: the bombers attack, the
	// fighters attack, and then all of them, when nobody is left at home
	private void MakePlans(int[] left)
	{
		int step = _round % 3;
		bool isMirrored = _round / 3 % 2 == 1;

		// Everybody in turns, and the closest one first
		Ship[] ships = Run.Ships
			.OrderBy(ship => ship.GlobalPosition.DistanceSquaredTo(GlobalPosition))
			.ToArray();
		long[] owners = Run.Wings.All
			.Where(wing => wing.IsOwn && wing.Count > 0)
			.Select(wing => wing.OwnerId)
			.Distinct()
			.ToArray();
		int attacks = 0;

		_round++;

		foreach (int i in left)
		{
			bool isSecond = i == (isMirrored ? 0 : 2);
			bool attacksNow = step == 2 || (i == Middle ? step == 0 : step == 1);

			// One of the fighter wings goes for the craft of the party, if it has any
			if (isSecond && step < 2 && owners.Length > 0)
			{
				_plans.Add(new Order(_bays[i].Wing, WingOrder.Hunt, owners[_round % owners.Length]));
				continue;
			}

			// With only one hangar left it never takes a break
			if (attacksNow || left.Length == 1)
				_plans.Add(new Order(_bays[i].Wing, WingOrder.Attack, ships[(_round + attacks++) % ships.Length].OwnerId));
			else
				_plans.Add(new Order(_bays[i].Wing, WingOrder.Defend, Id));
		}
	}
}
