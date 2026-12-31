using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Host only, one for every ship in a fight that has an augment which isn't an Upgrade. Every
// augment works alone and only for the weapon that it is on. Here is what happens to those
// that this weapon hits; what only changes the numbers of the gun is in Prepare.
//
// Hits only write things down, because they often come from inside of a collision. What
// follows from them happens in Tick, and is done by Attacker.Augment: no augment works on it
// again, so nothing can go in circles.
public sealed class ShipAugments
{
	// What is on an enemy that was hit. Its place stays for a moment when it is gone.
	private sealed class Mark
	{
		public Enemy Enemy;
		public Vector2 Position;
		public double LastHit;

		public float Burn;
		public int BurnSteps;
		public float Charge;
		public float Pull;
		public double ColdUntil;
		public bool IsNewlyCold;
		public bool IsNewlyWeak;

		// For every weapon with a Grudge, by its mount
		public readonly Dictionary<int, (double Since, double Until)> Grudges = new();

		public bool IsThere => GodotObject.IsInstanceValid(Enemy) && !Enemy.IsQueuedForDeletion() && Enemy.IsAlive;
	}

	// Something that a destroyed enemy leaves behind
	private readonly record struct Death(Augment Augment, Vector2 Position, float Damage, DamageKind Kind);

	private readonly Run _run;
	private readonly RunManager _manager;
	private readonly Ship _ship;
	private readonly RunState.PlayerState _player;

	private readonly Dictionary<long, Mark> _marks = new();
	private readonly List<Death> _deaths = new();

	private double _time;
	private double _stepIn = AugmentRules.StepTime;
	private double _sparkIn = AugmentRules.SparkTime;
	private double _pullIn = AugmentRules.PullTime;
	private int _steps;

	private float _siphoned;
	private int _recycled;
	private int _reloads;

	// For every weapon with a Rampage, by its mount
	private readonly Dictionary<int, (float Bonus, double Until)> _rampages = new();

	private Attacker Self => new(_ship.OwnerId, Attacker.Augment);

	public ShipAugments(Run run, RunManager manager, Ship ship, RunState.PlayerState player)
	{
		_run = run;
		_manager = manager;
		_ship = ship;
		_player = player;
	}

	// On every machine, when the ship is built: everybody draws the shots by themselves
	public static void Prepare(Ship ship, RunState.PlayerState player)
	{
		foreach (GunMountScript mount in ship.Mounts)
		{
			if (mount.Gun is not { } gun)
				continue;

			if (player.HasAugment(mount.MountId, Augment.HighVelocity))
			{
				gun.Pace = AugmentRules.VelocityPace;
				gun.DamageFactor *= AugmentRules.VelocityDamage;
			}

			if (player.HasAugment(mount.MountId, Augment.BeamSustainer))
			{
				gun.PowerCost *= AugmentRules.SustainerPower;
				gun.DamageFactor *= AugmentRules.SustainerDamage;
			}

			if (player.HasAugment(mount.MountId, Augment.HeavyProjectiles))
			{
				gun.LoadSlower(AugmentRules.HeavyLoading);
				gun.DamageFactor *= AugmentRules.HeavyDamage;
			}
		}
	}

	// Item ID is the one of the attacker, which says on which mount the weapon is
	private bool Has(Augment augment, int itemId) => _player.HasAugment(Attacker.GetMount(itemId), augment);

	private void Show(Augment augment, float strength, Vector2 position, params long[] targets)
	{
		_manager.SendAugment(_ship.OwnerId, augment, strength, position, targets);
	}

	// Missiles and craft are gone with one hit anyway
	private static bool CanBeMarked(Enemy enemy) =>
		!enemy.IsObstacle && !enemy.IsFriendly && enemy is not Missile and not WingCraft;

	// =========================
	// HITS
	// =========================

	// How much more than normal a hit does to that enemy
	public float GetFactor(int itemId, Enemy enemy)
	{
		if (!CanBeMarked(enemy))
			return 1f;

		float factor = 1f;

		if (Has(Augment.PointBlank, itemId))
		{
			float distance = enemy.Position.DistanceTo(_ship.Position) - enemy.Size;
			float close = Mathf.InverseLerp(AugmentRules.PointBlankFar, AugmentRules.PointBlankNear, distance);
			factor += AugmentRules.PointBlankMost * Mathf.Clamp(close, 0f, 1f);
		}

		if (Has(Augment.Ambush, itemId) && enemy.LifePart >= AugmentRules.AmbushLife)
			factor += AugmentRules.AmbushDamage;

		if (Has(Augment.Finisher, itemId) && enemy.Hull < enemy.MaxHull * AugmentRules.FinisherHull)
			factor += AugmentRules.FinisherDamage;

		if (Has(Augment.BlindSide, itemId) && IsBehind(enemy))
			factor += AugmentRules.BlindSideDamage;

		if (Has(Augment.Rampage, itemId))
			factor += GetRampage(Attacker.GetMount(itemId));

		if (Has(Augment.Grudge, itemId) &&
			_marks.TryGetValue(enemy.Id, out Mark mark) &&
			mark.Grudges.TryGetValue(Attacker.GetMount(itemId), out var grudge) &&
			_time < grudge.Until)
		{
			float seconds = (float)(_time - grudge.Since);
			factor += Mathf.Min(seconds * AugmentRules.GrudgePerSecond, AugmentRules.GrudgeMost);
		}

		return factor;
	}

	// It counts from the ship, also for craft and missiles, so that players know where to fly
	private bool IsBehind(Enemy enemy)
	{
		Vector2 ahead = Vector2.Up.Rotated(enemy.GlobalRotation);

		return ahead.Dot(enemy.GlobalPosition.DirectionTo(_ship.GlobalPosition)) < AugmentRules.BlindSideBehind;
	}

	private float GetRampage(int mountId) =>
		_rampages.TryGetValue(mountId, out var rampage) && _time < rampage.Until ? rampage.Bonus : 0f;

	// How much of a hit goes past shield and armor. Nothing when there is neither.
	public float GetBypass(int itemId, Enemy enemy)
	{
		bool isCovered = enemy.Armor > 0f || enemy.Shield is { Current: > 0f };

		return isCovered && CanBeMarked(enemy) && Has(Augment.Bypass, itemId) ? AugmentRules.BypassPart : 0f;
	}

	// What an enemy has really lost: from its shield, and from armor and hull
	public void OnHit(int itemId, Enemy enemy, float shield, float past)
	{
		if (shield + past <= 0f || !_player.HasAugments(Attacker.GetMount(itemId)) || !CanBeMarked(enemy))
			return;

		if (!_marks.TryGetValue(enemy.Id, out Mark mark))
			_marks[enemy.Id] = mark = new Mark { Enemy = enemy };

		mark.Position = enemy.Position;
		mark.LastHit = _time;

		if (past > 0f && Has(Augment.PlasmaFire, itemId))
		{
			mark.Burn += past * AugmentRules.BurnPart;
			mark.BurnSteps = AugmentRules.BurnSteps;
		}

		if (Has(Augment.Electrified, itemId))
			mark.Charge += (shield + past) * AugmentRules.SparkPart;

		if (Has(Augment.Undertow, itemId))
			mark.Pull += shield + past;

		if (Has(Augment.Siphon, itemId))
			_siphoned += shield * AugmentRules.SiphonFromShield + past * AugmentRules.SiphonFromRest;

		if (Has(Augment.DeepFrost, itemId))
		{
			enemy.Slow(AugmentRules.ColdTime, AugmentRules.ColdSpeed);
			mark.ColdUntil = _time + AugmentRules.ColdTime;
			mark.IsNewlyCold = true;
		}

		if (Has(Augment.Suppression, itemId))
			mark.IsNewlyWeak = true;

		if (Has(Augment.Grudge, itemId))
		{
			int mountId = Attacker.GetMount(itemId);
			bool isKnown = mark.Grudges.TryGetValue(mountId, out var grudge) && _time < grudge.Until;

			mark.Grudges[mountId] = (isKnown ? grudge.Since : _time, _time + AugmentRules.GrudgeMemory);
		}
	}

	public void OnKill(int itemId, Enemy enemy, DamageKind kind)
	{
		if (enemy is Missile or WingCraft)
		{
			if (Has(Augment.Recycler, itemId))
				Recycle();

			return;
		}

		if (!CanBeMarked(enemy))
			return;

		float life = enemy.MaxHull + enemy.MaxArmor;

		// Also when a fire or splinters have finished it, so that ice can go from one to the
		// next. Everybody only bursts once, so that ends.
		if (_marks.TryGetValue(enemy.Id, out Mark mark) && _time < mark.ColdUntil)
			_deaths.Add(new Death(Augment.DeepFrost, enemy.Position, GetBlast(life * AugmentRules.SplinterPart), DamageKind.Kinetic));

		if (enemy.Counts && Has(Augment.Rampage, itemId))
			GoOn(Attacker.GetMount(itemId));

		if (enemy.Counts && Has(Augment.ChainReaction, itemId))
			_deaths.Add(new Death(Augment.ChainReaction, enemy.Position, GetBlast(life * AugmentRules.ChainPart), DamageKind.Normal));

		if (enemy.Overkill > 0f && Has(Augment.Overkill, itemId))
			_deaths.Add(new Death(Augment.Overkill, enemy.Position, enemy.Overkill * AugmentRules.OverkillPart, kind));
	}

	private void GoOn(int mountId)
	{
		float bonus = Mathf.Min(GetRampage(mountId) + AugmentRules.RampagePerKill, AugmentRules.RampageMost);

		_rampages[mountId] = (bonus, _time + AugmentRules.RampageTime);

		// The place of a target is the mount here, because only that weapon glows
		Show(Augment.Rampage, bonus, _ship.Position, mountId);
	}

	// Also worth it for a drone, and never a bomb when a boss is gone
	private static float GetBlast(float damage) => Mathf.Clamp(damage, AugmentRules.LeastBlast, AugmentRules.MostBlast);

	// Ammo stays after the fight, so there is a limit for every fight
	private void Recycle()
	{
		_ship.Power.Give(AugmentRules.RecyclerPower);

		if (++_recycled % AugmentRules.RecyclerKills != 0 || _reloads >= AugmentRules.MostReloads)
			return;

		Gun gun = _ship.Mounts
			.Where(mount => mount.Gun is { MaxAmmo: > 0 } and not Hangar && mount.Gun.Ammo < mount.Gun.MaxAmmo)
			.Select(mount => mount.Gun)
			.MinBy(gun => (float)gun.Ammo / gun.MaxAmmo);

		if (gun == null)
			return;

		_reloads++;
		gun.Ammo = Math.Min(gun.Ammo + Mathf.CeilToInt(gun.MaxAmmo * AugmentRules.RecyclerAmmo), gun.MaxAmmo);
		Show(Augment.Recycler, 1f, _ship.Position);
	}

	// =========================
	// EVERY TICK
	// =========================

	public void Tick(double delta)
	{
		_time += delta;

		foreach (Mark mark in _marks.Values)
		{
			if (mark.IsThere)
				mark.Position = mark.Enemy.Position;
		}

		// What happens now can destroy more of them, and those come in the next tick
		if (_deaths.Count > 0)
		{
			Death[] deaths = _deaths.ToArray();

			_deaths.Clear();

			foreach (Death death in deaths)
				Leave(death);
		}

		if ((_stepIn -= delta) <= 0.0)
		{
			_stepIn += AugmentRules.StepTime;
			_steps++;
			Step();
		}

		if ((_sparkIn -= delta) <= 0.0)
		{
			_sparkIn += AugmentRules.SparkTime;
			ThrowSparks();
		}

		if ((_pullIn -= delta) <= 0.0)
		{
			_pullIn += AugmentRules.PullTime;
			PullTogether();
		}
	}

	private void Step()
	{
		if (_siphoned > 0f)
		{
			_ship.Shield?.Give(_siphoned);
			_siphoned = 0f;
		}

		Mark[] marks = _marks.Values.ToArray();

		// Shown before it hurts, or those that it destroys would never burn
		if (_steps % AugmentRules.StepsPerFlame == 0)
			ShowOn(Augment.PlasmaFire, marks.Where(mark => mark.BurnSteps > 0));

		ShowOn(Augment.DeepFrost, marks.Where(mark => mark.IsNewlyCold));
		ShowOn(Augment.Suppression, marks.Where(mark => mark.IsNewlyWeak));

		foreach (Mark mark in marks)
		{
			mark.IsNewlyCold = false;
			mark.IsNewlyWeak = false;

			if (mark.BurnSteps > 0)
			{
				float damage = mark.Burn / mark.BurnSteps;

				mark.Burn -= damage;
				mark.BurnSteps--;

				if (mark.IsThere)
					mark.Enemy.TakeImpact(damage, Self);
			}
		}

		foreach (long id in _marks.Where(pair => _time - pair.Value.LastHit > AugmentRules.ForgetTime).Select(pair => pair.Key).ToArray())
			_marks.Remove(id);
	}

	private void ShowOn(Augment augment, IEnumerable<Mark> marks)
	{
		long[] ids = marks.Where(mark => mark.IsThere).Select(mark => mark.Enemy.Id).ToArray();

		if (ids.Length > 0)
			Show(augment, 0f, _ship.Position, ids);
	}

	// From everybody who was hit into those that are close to them
	private void ThrowSparks()
	{
		foreach (Mark mark in _marks.Values.Where(mark => mark.Charge > 0f).OrderByDescending(mark => mark.Charge).Take(AugmentRules.MostSparks).ToArray())
		{
			long[] targets = FindOthers(mark, AugmentRules.SparkRange)
				.Take(AugmentRules.SparkTargets)
				.Select(enemy => enemy.Id)
				.ToArray();

			if (targets.Length > 0)
				Show(Augment.Electrified, mark.Charge, mark.Position, targets);
		}

		foreach (Mark mark in _marks.Values)
			mark.Charge = 0f;
	}

	private void PullTogether()
	{
		foreach (Mark mark in _marks.Values.Where(mark => mark.Pull > 0f).OrderByDescending(mark => mark.Pull).Take(AugmentRules.MostPulls).ToArray())
		{
			Enemy[] others = FindOthers(mark, AugmentRules.PullRange).ToArray();
			float push = Mathf.Min(AugmentRules.LeastPull + mark.Pull, AugmentRules.MostPull);

			foreach (Enemy other in others)
				other.Shove(other.Position.DirectionTo(mark.Position) * push);

			if (others.Length > 0)
				Show(Augment.Undertow, 1f, mark.Position);
		}

		foreach (Mark mark in _marks.Values)
			mark.Pull = 0f;
	}

	private IEnumerable<Enemy> FindOthers(Mark mark, float range)
	{
		return FindEnemies(_run, _ship, mark.Position, range).Where(enemy => enemy != mark.Enemy);
	}

	// The closest ones first, and only those that the ship can see
	private static IEnumerable<Enemy> FindEnemies(Run run, Ship ship, Vector2 center, float range)
	{
		return run.Enemies
			.Where(enemy =>
				enemy.IsAlive &&
				!enemy.IsObstacle &&
				!enemy.IsFriendly &&
				!enemy.IsProtected &&
				!enemy.IsUnseen &&
				enemy is not TrebuchetBomb { IsHere: false } &&
				enemy.Position.DistanceTo(center) - enemy.Size < range)
			.OrderBy(enemy => enemy.Position.DistanceSquaredTo(center))
			.Where(enemy => run.Encounter.HasClearView(ship, enemy.Position));
	}

	private void Leave(Death death)
	{
		if (death.Augment != Augment.Overkill)
		{
			Show(death.Augment, death.Damage, death.Position);
			return;
		}

		// What was too much goes on into the next one, and what is too much for that one too
		Vector2 from = death.Position;
		float damage = death.Damage;

		for (int i = 0; i < AugmentRules.OverkillJumps && damage >= AugmentRules.LeastOverkill; i++)
		{
			Enemy next = FindEnemies(_run, _ship, from, AugmentRules.OverkillRange).FirstOrDefault(CanBeMarked);

			if (next == null)
				return;

			// Everybody has to see it before the enemy is gone
			Show(Augment.Overkill, damage, from, next.Id);
			from = next.Position;
			next.TakeDamage(damage, death.Kind, Self);

			if (next.IsAlive)
				return;

			damage = next.Overkill * AugmentRules.OverkillPart;
		}
	}
}
