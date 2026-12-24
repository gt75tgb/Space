using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// A few craft that fly, fight and get orders together. Everything that thinks is
// in here and only runs on the host. Clients only know who belongs to it and what
// its order is.
public class Wing
{
	// Seconds between two runs at the same target, and for how much of that it
	// flies on before it turns around
	public const float PassTime = 5f;
	private const float FlyOnTime = 2.5f;
	private const float PassRoom = 200f;
	private const float PassAngle = 0.4f;

	// How far from a target the formation splits up
	private const float SplitDistance = 520f;
	private const float SlotSide = 24f;
	private const float SlotBehind = 21f;

	// Around whoever it defends, how far it looks for trouble from there, and how
	// far it follows that
	private const float RingRoom = 140f;
	private const float RingPace = 0.55f;
	private const float GuardReach = 650f;
	private const float Leash = 800f;

	// What gets that close keeps one of them busy during an attack
	private const float EscortReach = 300f;

	// When two craft fight each other
	private const float ChaseRange = 190f;
	private const float ChaseAngle = 0.55f;
	private const double ChasePause = 1.4;
	private const float ChaseHits = 0.5f;
	private const float MissileHits = 0.75f;

	// Ships up to this size are small enough to defend against
	private const float SmallShip = 62f;

	// A bit more than the smallest circle that a craft can fly at that pace, or it could
	// fly around the hangar forever
	private const float LandReach = 48f;
	private const float LandPace = 0.55f;

	private const double ThinkInterval = 0.25;
	private const double DecideInterval = 1.0;

	// A ship with a wing around it counts as this much further away
	private const float DefenderDistance = 350f;

	// Without their carrier they go on for this long
	private const double OrphanTime = 7.0;

	public readonly byte Id;
	public readonly long OwnerId;

	// Which mount of the ship it comes from, -1 when it is built in
	public readonly int MountIndex;

	public List<WingCraft> Craft { get; } = new();

	public WingOrder Order { get; private set; } = WingOrder.Defend;
	public long TargetId { get; private set; }

	// Seconds since the last order, to show it for a moment
	public double OrderAge { get; private set; } = 100.0;

	private readonly Run _run;
	private readonly List<(double Time, Node2D Target, float Damage, DamageKind Kind)> _hits = new();

	private double _time = GD.Randf() * 10.0;
	private double _thinkIn;
	private double _decideIn;
	private double _orphanFor;
	private Vector2 _lastPlace;

	// Who it attacks or defends right now, looked up once every tick
	private Node2D _target;

	// Host only. The ship that it starts from, null for one that came alone.
	public Node2D Home { get; init; }
	public bool HasHangar { get; init; }
	public Upgrade Upgrades { get; init; }

	// Host only. The hangar, see Attacker
	public int ItemId { get; init; }

	// Host only: where its craft fly into the hangar, and what happens then
	public Func<Vector2> LandsAt { get; set; }
	public Action<WingCraft> Landed { get; set; }

	// Host only, for enemies: never attacks, or always does
	public bool OnlyDefends { get; set; }
	public bool OnlyAttacks { get; set; }

	// Host only, for enemies: its ship gives the orders, for as long as the hangar is there
	public bool TakesOrders { get; set; }

	// What it is going to do in a moment, for a ship that shows it before. On every machine.
	public WingOrder Plan { get; private set; }
	public long PlanTarget { get; private set; }
	public double PlanLeft { get; private set; }

	public void ShowPlan(WingOrder plan, long targetId, double seconds)
	{
		Plan = plan;
		PlanTarget = targetId;
		PlanLeft = seconds;
	}

	public Wing(Run run, byte id, long ownerId, int mountIndex)
	{
		_run = run;
		Id = id;
		OwnerId = ownerId;
		MountIndex = mountIndex;
	}

	public bool IsOwn => OwnerId != 0;

	public WingCraft Lead => Craft.Find(IsThere);

	public int Count => Craft.Count(IsThere);

	public Vector2 Center
	{
		get
		{
			WingCraft[] there = Craft.Where(IsThere).ToArray();

			return there.Length == 0
				? Vector2.Zero
				: there.Aggregate(Vector2.Zero, (sum, craft) => sum + craft.GlobalPosition) / there.Length;
		}
	}

	private static bool IsThere(WingCraft craft)
	{
		return GodotObject.IsInstanceValid(craft) && craft.IsAlive && !craft.IsQueuedForDeletion();
	}

	public void ShowOrder(WingOrder order, long targetId)
	{
		Order = order;
		TargetId = targetId;
		OrderAge = 0.0;
	}

	// On every machine
	public void Tick(double delta)
	{
		OrderAge += delta;
		PlanLeft -= delta;
		Craft.RemoveAll(craft => !IsThere(craft));
	}

	// =========================
	// HOST: DECIDING
	// =========================

	public void Think(double delta)
	{
		_time += delta;
		_thinkIn -= delta;
		_decideIn -= delta;
		TickHits(delta);

		if (Craft.Count == 0)
			return;

		_target = FindTarget();

		if (HasHangar && !IsHomeThere)
			EndWithoutHome(delta);

		if (!IsOwn && _decideIn <= 0.0)
		{
			_decideIn = DecideInterval;
			Decide();
		}

		if (_thinkIn > 0.0)
			return;

		_thinkIn = ThinkInterval;

		// The target is gone or can't be seen any more, so they come home
		if (IsOwn && Order == WingOrder.Attack && _run.FindBody(TargetId) is null or Enemy { IsUnseen: true })
			_run.Wings.Give(this, WingOrder.Defend, OwnerId);

		// Nothing else matters on the way home
		if (Order != WingOrder.Land)
			PickPrey();
	}

	private bool IsHomeThere => GodotObject.IsInstanceValid(Home) && !Home.IsQueuedForDeletion();

	private void EndWithoutHome(double delta)
	{
		_orphanFor += delta;

		if (_orphanFor < OrphanTime)
			return;

		foreach (WingCraft craft in Craft.Where(craft => !craft.IsFleeing))
			craft.Flee();
	}

	// For enemies. They defend when somebody comes for their carrier, and attack
	// otherwise.
	private void Decide()
	{
		Enemy home = IsHomeThere ? Home as Enemy : null;

		if (TakesOrders && home != null)
			return;

		if (OnlyDefends && home != null)
		{
			// The biggest one that is close
			Enemy biggest = _run.Enemies
				.Where(enemy =>
					enemy.Counts &&
					enemy.IsAlive &&
					!enemy.IsFriendly &&
					!enemy.IsObstacle &&
					enemy is not WingCraft &&
					enemy.GlobalPosition.DistanceTo(home.GlobalPosition) < Leash)
				.MaxBy(enemy => enemy.Size);

			GiveOnce(WingOrder.Defend, (biggest ?? home).Id);
			return;
		}

		bool isThreatened = home != null && !OnlyAttacks && _run.Wings.All.Any(other =>
			other.IsOwn &&
			other.Count > 0 &&
			other.Center.DistanceTo(home.GlobalPosition) < Leash);

		if (isThreatened)
			GiveOnce(WingOrder.Defend, home.Id);
		else if (PickShip() is { } ship)
			GiveOnce(WingOrder.Attack, ship.OwnerId);
		else if (home != null)
			GiveOnce(WingOrder.Defend, home.Id);
	}

	private void GiveOnce(WingOrder order, long targetId)
	{
		if (Order != order || TargetId != targetId)
			_run.Wings.Give(this, order, targetId);
	}

	// Close, and with few wings around it
	private Ship PickShip()
	{
		Vector2 center = Center;
		WingCraft lead = Lead;

		return _run.Ships
			.Where(ship => !ship.IsQueuedForDeletion() && _run.Encounter.CanSee(lead, ship))
			.MinBy(ship =>
				ship.GlobalPosition.DistanceTo(center) +
				DefenderDistance * _run.Wings.All.Count(other =>
					other.IsOwn &&
					other.Count > 0 &&
					other.Order == WingOrder.Defend &&
					other.TargetId == ship.OwnerId) -
				(ship.OwnerId == TargetId ? DefenderDistance : 0f));
	}

	// Who it attacks or defends. A decoy is better than any ship.
	private Node2D FindTarget()
	{
		if (Order == WingOrder.Hunt)
			return FindQuarry();

		Node2D body = _run.FindBody(TargetId);

		if (IsOwn || Order != WingOrder.Attack || body == null)
			return body ?? (IsHomeThere ? Home : null);

		Decoy decoy = _run.Decoys
			.Where(other =>
				!other.IsQueuedForDeletion() &&
				other.GlobalPosition.DistanceTo(body.GlobalPosition) < Leash)
			.MinBy(other => other.GlobalPosition.DistanceSquaredTo(body.GlobalPosition));

		return decoy ?? body;
	}

	// The closest craft of the player it hunts, null without any
	private WingCraft FindQuarry()
	{
		Vector2 center = Center;

		return _run.Wings.All
			.Where(wing => wing.OwnerId == TargetId)
			.SelectMany(wing => wing.Craft)
			.Where(IsThere)
			.MinBy(craft => craft.GlobalPosition.DistanceSquaredTo(center));
	}

	// =========================
	// HOST: WHO CHASES WHAT
	// =========================

	private readonly record struct Threat(Node2D Body, int Rank, int Needs, float Distance);

	private void PickPrey()
	{
		bool isDefending = Order == WingOrder.Defend;
		Node2D target = _target = FindTarget();
		Vector2 middle = target?.GlobalPosition ?? Center;

		foreach (WingCraft craft in Craft)
		{
			if (!IsWorthIt(craft.Prey) || craft.Prey.GlobalPosition.DistanceTo(middle) > Leash)
				craft.Prey = null;
		}

		// Bombers have better things to do during an attack
		if (!isDefending && Craft[0].IsBomber)
			return;

		float reach = isDefending ? GuardReach : EscortReach;

		foreach (Threat threat in FindThreats(target, middle, reach, isDefending)
			.OrderBy(threat => threat.Rank)
			.ThenBy(threat => threat.Distance))
		{
			int there = Craft.Count(craft => craft.Prey == threat.Body);

			for (; there < threat.Needs; there++)
			{
				// Small ships can wait when something worse comes
				WingCraft free = Craft
					.Where(craft => craft.Prey == null || (threat.Rank <= 3 && !IsFast(craft.Prey)))
					.MinBy(craft => craft.GlobalPosition.DistanceSquaredTo(threat.Body.GlobalPosition));

				if (free == null)
					break;

				free.Prey = threat.Body;
			}
		}
	}

	private List<Threat> FindThreats(Node2D target, Vector2 middle, float reach, bool isDefending)
	{
		Vector2 center = Center;
		var threats = new List<Threat>();

		foreach (Enemy enemy in _run.Enemies)
		{
			if (enemy == target || !IsWorthIt(enemy) || GetRank(enemy, isDefending) is not int rank)
				continue;

			float distance = enemy.GlobalPosition.DistanceTo(middle);

			if (!isDefending)
				distance = Mathf.Min(distance, enemy.GlobalPosition.DistanceTo(center));

			if (distance - enemy.Size <= reach)
				threats.Add(new Threat(enemy, rank, rank <= 2 ? 2 : rank == 3 ? 1 : Craft.Count, distance));
		}

		if (IsOwn || !isDefending)
			return threats;

		foreach (Ship ship in _run.Ships)
		{
			float distance = ship.GlobalPosition.DistanceTo(middle);

			if (distance < reach && _run.Encounter.CanSee(Craft[0], ship))
				threats.Add(new Threat(ship, 5, Craft.Count, distance));
		}

		return threats;
	}

	private static bool IsFast(Node2D body) => body is Missile or WingCraft;

	private bool IsWorthIt(Node2D body)
	{
		if (!GodotObject.IsInstanceValid(body) || body.IsQueuedForDeletion())
			return false;

		return body switch
		{
			Enemy enemy =>
				enemy.IsAlive &&
				!enemy.IsObstacle &&
				!enemy.IsProtected &&
				!enemy.IsUnseen &&
				enemy.IsFriendly != IsOwn &&
				(IsOwn || enemy is WingCraft),
			Ship => !IsOwn,
			_ => false
		};
	}

	// The worst first, null for what it leaves alone
	private static int? GetRank(Enemy enemy, bool isDefending) => enemy switch
	{
		Missile { IgnoresShields: true } => isDefending ? 0 : null,
		Missile => isDefending ? 1 : null,
		WingCraft { IsBomber: true } => 2,
		WingCraft => 3,
		Mine => null,
		_ => isDefending && enemy.Counts && enemy.Size <= SmallShip ? 4 : null
	};

	// =========================
	// HOST: FLYING
	// =========================

	// Called every tick for every one of them
	public void Steer(WingCraft craft, double delta)
	{
		if (Order == WingOrder.Land && IsHomeThere)
		{
			FlyHome(craft, delta);
			return;
		}

		if (IsWorthIt(craft.Prey))
		{
			if (IsFast(craft.Prey))
				Chase(craft, (Enemy)craft.Prey, delta);
			else
				FlyOver(craft, craft.Prey, delta);

			return;
		}

		Node2D target = GodotObject.IsInstanceValid(_target) && !_target.IsQueuedForDeletion() ? _target : null;

		_lastPlace = target?.GlobalPosition ?? _lastPlace;

		if (target != null && Order == WingOrder.Attack)
			FlyOver(craft, target, delta);
		else if (Order == WingOrder.Hunt && target is WingCraft quarry)
			Chase(craft, quarry, delta);
		else
			Circle(craft, _lastPlace, GetSize(target), delta);
	}

	private void FlyHome(WingCraft craft, double delta)
	{
		Vector2 place = LandsAt();
		float distance = craft.GlobalPosition.DistanceTo(place);

		craft.Prey = null;

		if (distance < LandReach)
			Landed(craft);
		else
			craft.FlyTo(place, craft.Speed * Mathf.Clamp(distance / 260f, LandPace, 1.1f), delta);
	}

	private static float GetSize(Node2D body) => body switch
	{
		Enemy enemy => enemy.Size,
		Ship ship => ship.Radius,
		_ => 40f
	};

	private void Circle(WingCraft craft, Vector2 middle, float size, double delta)
	{
		float ring = size + RingRoom;
		int index = Craft.IndexOf(craft);
		float angle =
			(float)_time * craft.Speed * RingPace / ring +
			index * Mathf.Tau / Mathf.Max(Craft.Count, 1);
		Vector2 goal = middle + Vector2.FromAngle(angle) * ring;
		float distance = craft.GlobalPosition.DistanceTo(goal);

		// A point a bit further along the ring, so that it doesn't turn around when it
		// is there already
		goal += Vector2.FromAngle(angle + Mathf.Pi / 2f) * 45f;
		craft.FlyTo(goal, craft.Speed * Mathf.Clamp(RingPace + (distance - 30f) / 260f, 0.45f, 1.1f), delta);
	}

	// Straight over it, fires once, flies on and comes back
	private void FlyOver(WingCraft craft, Node2D target, double delta)
	{
		Vector2 place = target.GlobalPosition;
		float distance = craft.GlobalPosition.DistanceTo(place);
		float size = GetSize(target);
		int index = Craft.IndexOf(craft);

		if (craft.Cooldown > PassTime - FlyOnTime)
		{
			craft.FlyTo(craft.GlobalPosition + Vector2.Up.Rotated(craft.Rotation) * 100f, craft.Speed, delta);
			return;
		}

		WingCraft lead = Lead;

		// Nobody leads for a moment when the last one of them was just destroyed
		if (distance > SplitDistance + size &&
			lead != null &&
			craft != lead &&
			craft.GlobalPosition.DistanceTo(lead.GlobalPosition) < SplitDistance)
		{
			FlyInFormation(craft, lead, index, delta);
			return;
		}

		// Beside each other, as wide as the target
		Vector2 side = (place - craft.GlobalPosition).Normalized().Orthogonal();
		float spread = Mathf.Min(size, 28f * Craft.Count);

		craft.FlyTo(place + side * ((index + 0.5f) / Craft.Count - 0.5f) * spread, craft.Speed, delta);

		if (craft.Cooldown > 0.0 ||
			distance > size * 0.6f + PassRoom ||
			!craft.IsFacing(place, PassAngle + size / Mathf.Max(distance, 1f) * 0.5f))
		{
			return;
		}

		bool isFirst = craft.LastVictim != target;
		float damage = craft.PassDamage * (isFirst && Upgrades.HasFlag(Upgrade.FirstStrike) ? 2f : 1f);

		craft.LastVictim = target;
		craft.Cooldown = PassTime * GD.RandRange(0.92, 1.08);
		craft.ShowFire();
		_hits.Add((craft.IsBomber ? 0.35 : 0.15, target, damage, GetKind(craft)));
	}

	// A V with the first one in front
	private static void FlyInFormation(WingCraft craft, WingCraft lead, int index, double delta)
	{
		int row = (index + 1) / 2;
		float side = index % 2 == 0 ? 1f : -1f;
		Vector2 slot = lead.GlobalPosition +
			new Vector2(side * row * SlotSide, row * SlotBehind).Rotated(lead.Rotation);
		Vector2 ahead = Vector2.Up.Rotated(lead.Rotation);
		float behind = (slot - craft.GlobalPosition).Dot(ahead);

		craft.FlyTo(
			slot + ahead * 70f,
			craft.Speed * Mathf.Clamp(1f + behind / 120f, 0.7f, 1.3f),
			delta
		);
	}

	private void Chase(WingCraft craft, Enemy prey, double delta)
	{
		craft.FlyTo(prey.GlobalPosition + prey.Velocity * 0.25f, craft.Speed * 1.05f, delta);

		if (craft.Cooldown > 0.0 ||
			craft.GlobalPosition.DistanceTo(prey.GlobalPosition) > ChaseRange ||
			!craft.IsFacing(prey.GlobalPosition, ChaseAngle))
		{
			return;
		}

		craft.Cooldown = ChasePause * GD.RandRange(0.8, 1.2);
		craft.ShowFire();

		if (GD.Randf() > (prey is Missile ? MissileHits : ChaseHits))
			return;

		_hits.Add((0.1, prey, craft.CraftDamage * (Upgrades.HasFlag(Upgrade.Dogfighters) ? 2f : 1f), GetKind(craft)));
	}

	private static DamageKind GetKind(WingCraft craft)
	{
		return craft.HasLaser ? DamageKind.Energy : DamageKind.Kinetic;
	}

	// Shots need a moment to get there
	private void TickHits(double delta)
	{
		for (int i = _hits.Count - 1; i >= 0; i--)
		{
			var hit = _hits[i];

			hit.Time -= delta;
			_hits[i] = hit;

			if (hit.Time > 0.0)
				continue;

			_hits.RemoveAt(i);

			if (GodotObject.IsInstanceValid(hit.Target) &&
				!hit.Target.IsQueuedForDeletion() &&
				hit.Target is IDamageable target)
			{
				target.TakeDamage(hit.Damage, hit.Kind, new Attacker(OwnerId, ItemId));
			}
		}
	}
}
