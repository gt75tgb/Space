using System.Collections.Generic;
using System.Linq;
using Godot;

// All wings of a fight. The host makes them and gives the orders of the enemies,
// and sends every order to everyone.
public class WingSet
{
	// How many craft the enemies can have at once
	private const int EnemyCraft = 12;
	private const int MorePerPlayer = 6;

	// Craft that arrive on their own form wings of this size
	private const int LooseWing = 4;

	// Fighters that defend shoot down the missiles of players like a Screener does
	private const float ShotReach = 210f;
	private const double ShotPause = 1.5;

	private readonly Run _run;
	private readonly Dictionary<byte, Wing> _wings = new();
	private readonly Dictionary<WingCraft, double> _shotIn = new();
	private int _lastId;

	public WingSet(Run run)
	{
		_run = run;
	}

	public IEnumerable<Wing> All => _wings.Values;

	public Wing Find(byte id) => _wings.GetValueOrDefault(id);

	public Wing Find(long ownerId, int mountIndex)
	{
		return _wings.Values.FirstOrDefault(wing => wing.OwnerId == ownerId && wing.MountIndex == mountIndex);
	}

	public void Clear()
	{
		_wings.Clear();
		_shotIn.Clear();
		_lastId = 0;
	}

	// The closest craft of a player there, null without one
	public WingCraft FindOwnCraft(Vector2 place, float reach)
	{
		return _wings.Values
			.Where(wing => wing.IsOwn)
			.SelectMany(wing => wing.Craft)
			.Where(craft =>
				GodotObject.IsInstanceValid(craft) &&
				craft.IsAlive &&
				!craft.IsQueuedForDeletion() &&
				craft.GlobalPosition.DistanceTo(place) < reach)
			.MinBy(craft => craft.GlobalPosition.DistanceSquaredTo(place));
	}

	public bool HasRoomForEnemies =>
		_run.Enemies.Count(enemy => enemy is WingCraft { IsOwn: false }) <
		EnemyCraft + MorePerPlayer * (_run.PlayerCount - 1);

	// Host only
	public Wing Create(long ownerId, int mountIndex, Node2D home, Upgrade upgrades, int itemId = Attacker.Other)
	{
		_lastId = _lastId % byte.MaxValue + 1;

		var wing = new Wing(_run, (byte)_lastId, ownerId, mountIndex)
		{
			Home = home,
			HasHangar = home != null,
			Upgrades = upgrades,
			ItemId = itemId
		};

		_wings[wing.Id] = wing;
		Give(wing, WingOrder.Defend, ownerId != 0 ? ownerId : (home as Enemy)?.Id ?? 0);
		return wing;
	}

	// Host only. For craft without a hangar.
	public Wing Join(WingCraft craft)
	{
		Wing wing = _wings.Values.FirstOrDefault(other =>
			!other.IsOwn &&
			!other.HasHangar &&
			other.Craft.Count is > 0 and < LooseWing &&
			other.Craft[0].IsBomber == craft.IsBomber);

		if (wing == null)
		{
			wing = Create(0, -1, null, Upgrade.None);
			wing.OnlyAttacks = true;
		}

		wing.Craft.Add(craft);
		return wing;
	}

	// Host only. Everyone gets to know it.
	public void Give(Wing wing, WingOrder order, long targetId)
	{
		_run.SendWingOrder(wing, order, targetId);
	}

	// Host only, from a player. Mount is -1 for all of them. A jammer keeps orders
	// from getting through.
	public void Command(long playerId, int mountIndex, long targetId)
	{
		Ship ship = _run.Ships.FirstOrDefault(other => other.OwnerId == playerId);

		if (ship == null || ship.IsJammed || _run.FindBody(targetId) is not { } target)
			return;

		bool isFriend = target is Ship or Enemy { IsFriendly: true };

		if (!isFriend && target is not Enemy { IsObstacle: false })
			return;

		if (mountIndex >= 0)
			ship.CallWing(mountIndex);

		foreach (Wing wing in _wings.Values.Where(wing => wing.OwnerId == playerId).ToArray())
		{
			// An order for all is only for those that are outside
			if (mountIndex < 0 ? wing.Order != WingOrder.Land : wing.MountIndex == mountIndex)
				Give(wing, isFriend ? WingOrder.Defend : WingOrder.Attack, targetId);
		}
	}

	// On every machine
	public void ShowOrder(byte id, long ownerId, int mountIndex, WingOrder order, long targetId)
	{
		if (!_wings.TryGetValue(id, out Wing wing) || wing.OwnerId != ownerId)
			_wings[id] = wing = new Wing(_run, id, ownerId, mountIndex);

		// Those that have shown it before were heard then, see ShowPlan
		bool isNewAttack = order == WingOrder.Attack &&
			(wing.Order != order || wing.TargetId != targetId) &&
			(wing.Plan != order || wing.PlanTarget != targetId || wing.PlanLeft < -PlanEcho);

		wing.ShowOrder(order, targetId);

		if (isNewAttack && !wing.IsOwn && targetId == _run.OwnShip?.OwnerId)
			FightSounds.PlayWarning(FightSound.WarnAim);
	}

	// An order this many seconds after its plan is the same one
	private const double PlanEcho = 1.0;

	// On every machine
	public void ShowPlan(byte id, WingOrder plan, long targetId, double seconds)
	{
		Find(id)?.ShowPlan(plan, targetId, seconds);

		if (plan == WingOrder.Attack && targetId == _run.OwnShip?.OwnerId)
			FightSounds.PlayWarning(FightSound.WarnAim);
	}

	// On clients, from the snapshots
	public void Assign(WingCraft craft, byte wingId)
	{
		if (craft.Wing?.Id == wingId || Find(wingId) is not { } wing)
			return;

		craft.Wing?.Craft.Remove(craft);
		craft.Wing = wing;
		wing.Craft.Add(craft);
	}

	// On every machine
	public void Tick(double delta, bool isHost)
	{
		// A copy, because a new order can come in between
		foreach (Wing wing in _wings.Values.ToArray())
		{
			wing.Tick(delta);

			if (isHost)
				wing.Think(delta);
		}

		ShootDownMissiles(delta);
	}

	// Every machine does that by itself with the missiles that it shows, so nothing
	// is sent
	private void ShootDownMissiles(double delta)
	{
		foreach (WingCraft craft in _shotIn.Keys.ToArray())
		{
			_shotIn[craft] -= delta;

			if (_shotIn[craft] <= 0.0 || !GodotObject.IsInstanceValid(craft))
				_shotIn.Remove(craft);
		}

		Wing[] defenders = _wings.Values
			.Where(wing => !wing.IsOwn && wing.Order == WingOrder.Defend && wing.Craft.Count > 0)
			.ToArray();

		if (defenders.Length == 0)
			return;

		Bullet[] missiles = _run.Shots.Where(shot => shot.CanBeShotDown).ToArray();

		if (missiles.Length == 0)
			return;

		foreach (WingCraft craft in defenders.SelectMany(wing => wing.Craft))
		{
			if (craft.IsBomber || _shotIn.ContainsKey(craft))
				continue;

			Bullet missile = missiles.FirstOrDefault(shot =>
				shot.CanBeShotDown &&
				shot.GlobalPosition.DistanceTo(craft.GlobalPosition) < ShotReach);

			if (missile == null)
				continue;

			_shotIn[craft] = ShotPause;
			_run.AddEffect(new CraftShot(craft)
			{
				Rotation = craft.GlobalPosition.AngleToPoint(missile.GlobalPosition) + Mathf.Pi / 2f
			});
			missile.ShootDown();
		}
	}
}
