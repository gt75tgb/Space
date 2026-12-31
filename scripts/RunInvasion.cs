using System.Collections.Generic;
using System.Linq;
using Godot;

// The part of a fight that is about invaders. The host has an EnemyPilot for each of them that
// flies something, and everybody else only knows who flies what.
public partial class Run
{
	// Seconds until an invader who has lost their enemy can take over another one. The same
	// after leaving one, or they would jump from one to the next.
	private const double TakeOverPause = 5.0;

	// The messages take a moment, so the host isn't that strict
	private const double TakeOverSlack = 0.6;

	// In ticks
	private const int PilotStatusInterval = 6;

	// Nothing to wait for, see Enemy.StrikeIn
	private const float NoStrike = -1000f;

	// Host only
	private readonly Dictionary<long, EnemyPilot> _pilots = new();
	private readonly Dictionary<long, double> _mayFlyFrom = new();

	// Invader -> enemy, on every machine
	private readonly Dictionary<long, long> _flown = new();

	// What the host tells an invader about their enemy. Strike is null when it has only guns.
	public readonly record struct PilotStatus(float Charge, bool IsEmpty, double? StrikeIn);

	public PilotStatus OwnPilotStatus { get; private set; } = new(1f, false, null);

	// Seconds until the invader at this PC can take over an enemy
	public double TakeOverIn { get; private set; }

	public bool IsInvasion => _runManager.State.IsInvasion;
	public bool AreInvadersOut => _runManager.State.AreInvadersOut;

	// Empty for 0 and for whoever isn't here any more
	public string GetInvaderName(long id) => _runManager.State.Invaders.GetValueOrDefault(id)?.Name ?? "";

	// Whoever is at this PC is one. They see what hides from the party, and not what hides
	// from the enemies.
	public bool IsInvaderHere => _views.Count > 0 && _views[0].IsInvader;

	// Null while they fly nothing
	public Enemy FindFlown(long invaderId)
	{
		return _flown.TryGetValue(invaderId, out long id) && FindEnemy(id) is { IsAlive: true } enemy && !enemy.IsQueuedForDeletion()
			? enemy
			: null;
	}

	// The name of whoever flies it, empty for the game
	public string FindFlier(Enemy enemy)
	{
		foreach (var (invader, id) in _flown)
		{
			if (id == enemy.Id)
				return GetInvaderName(invader);
		}

		return "";
	}

	// What an invader can take over, as far as this machine knows
	public IEnumerable<Enemy> FreeEnemies => _enemies.Values.Where(enemy => enemy.CanBeFlown && !_flown.ContainsValue(enemy.Id));

	// =========================
	// CHOOSING
	// =========================

	// Host only. Bought is one wave for each invader.
	public void PlanFight(IReadOnlyCollection<PlannedWave> bought)
	{
		_runManager.StartWhenReady(Encounter.Prepare(bought));
	}

	public void ShowOffer()
	{
		if (Encounter != null)
			_views[0].ShowOffer();
	}

	// =========================
	// HOST
	// =========================

	public void AssignPilot(long invaderId, Enemy enemy)
	{
		if (!_runManager.State.Invaders.TryGetValue(invaderId, out RunState.InvaderState invader) ||
			!enemy.CanBeFlown ||
			enemy.Pilot != null)
		{
			return;
		}

		EndPilot(invaderId);

		var pilot = new EnemyPilot(this, invaderId, enemy);

		enemy.SetPilot(pilot, Attacker.GetCode(invader.Number));
		_pilots[invaderId] = pilot;
		invader.EnemiesFlown++;
		invader.CurrentEnemy = Enemy.GetName(enemy.SceneFilePath);
		invader.CurrentDamage = 0f;
		_runManager.Log?.WatchEnemy(enemy, true, FightTime);
		SendFlown();
	}

	// From an invader. 0 leaves their enemy.
	public void TakeOver(long invaderId, long enemyId)
	{
		if (Encounter == null || IsPaused || _hasResult)
			return;

		if (enemyId == 0)
		{
			ReleasePilot(invaderId);
			return;
		}

		if (!_pilots.ContainsKey(invaderId) &&
			_time >= _mayFlyFrom.GetValueOrDefault(invaderId) - TakeOverSlack &&
			_enemies.TryGetValue(enemyId, out Enemy enemy))
		{
			AssignPilot(invaderId, enemy);
		}
	}

	// The game flies it on, if it is still there
	public void ReleasePilot(long invaderId)
	{
		if (!_pilots.ContainsKey(invaderId))
			return;

		EndPilot(invaderId);
		_mayFlyFrom[invaderId] = _time + TakeOverPause;
		SendFlown();
	}

	private void EndPilot(long invaderId)
	{
		if (!_pilots.Remove(invaderId, out EnemyPilot pilot))
			return;

		if (IsInstanceValid(pilot.Enemy) && _enemies.ContainsKey(pilot.Enemy.Id))
			WatchEnemy(pilot.Enemy);

		pilot.End();
	}

	private void SendFlown()
	{
		_runManager.SendFlown(_pilots.Keys.ToArray(), _pilots.Values.Select(pilot => pilot.Enemy.Id).ToArray());
	}

	private void TickPilots(double delta)
	{
		foreach (var (id, pilot) in _pilots.ToArray())
		{
			Enemy enemy = pilot.Enemy;

			if (!IsInstanceValid(enemy) || !_enemies.ContainsKey(enemy.Id) || !enemy.CanBeFlown || pilot.IsGone)
			{
				ReleasePilot(id);
				continue;
			}

			pilot.Tick(delta);

			if (_tick % PilotStatusInterval == 0)
				_runManager.SendPilotStatus(id, pilot.Charge, pilot.IsEmpty, (float?)enemy.StrikeIn ?? NoStrike);
		}
	}

	// The kinds that have flown in this run, for the RunLog
	private readonly List<string> _kinds = new();

	// From now on the game flies it
	private void WatchEnemy(Enemy enemy)
	{
		string name = Enemy.GetName(enemy.SceneFilePath);

		if (!_kinds.Contains(name))
			_kinds.Add(name);

		enemy.SetPilot(null, Attacker.GetKindCode(_kinds.IndexOf(name)));
		_runManager.Log?.WatchEnemy(enemy, false, FightTime);
	}

	// What an enemy has done to a ship, before its shield
	public void CreditEnemy(Attacker attacker, float damage)
	{
		if (attacker.EnemyKind is var kind && kind >= 0 && kind < _kinds.Count)
			_runManager.Log?.AddEnemyDamage(_kinds[kind], false, damage);

		if (_runManager.State.FindInvader(attacker.Invader) is not { } invader)
			return;

		invader.Damage += damage;
		invader.CurrentDamage += damage;
		_runManager.Log?.AddEnemyDamage(invader.CurrentEnemy, true, damage);

		if (invader.CurrentDamage <= invader.BestDamage)
			return;

		invader.BestDamage = invader.CurrentDamage;
		invader.BestEnemy = invader.CurrentEnemy;
	}

	// The wings of the carrier that this invader flies: at a ship, or home for anything else
	public void CommandInvaderWings(long invaderId, long targetId)
	{
		if (!IsPaused && _pilots.TryGetValue(invaderId, out EnemyPilot pilot) && pilot.Enemy is HangarShip carrier)
			carrier.Command(FindBody(targetId));
	}

	// =========================
	// EVERY MACHINE
	// =========================

	public void ShowFlown(long[] invaders, long[] enemies)
	{
		long own = Seats.First.Id;
		bool wasFlying = _flown.ContainsKey(own);

		_flown.Clear();

		for (int i = 0; i < invaders.Length; i++)
			_flown[invaders[i]] = enemies[i];

		if (wasFlying && !_flown.ContainsKey(own))
			TakeOverIn = TakeOverPause;
		else if (!wasFlying && _flown.ContainsKey(own))
			OwnPilotStatus = new PilotStatus(1f, false, null);
	}

	public void ShowPilotStatus(float charge, bool isEmpty, float strikeIn)
	{
		OwnPilotStatus = new PilotStatus(charge, isEmpty, strikeIn <= NoStrike ? null : strikeIn);
	}

	private void ClearInvaders()
	{
		foreach (EnemyPilot pilot in _pilots.Values)
			pilot.End();

		_pilots.Clear();
		_mayFlyFrom.Clear();
		_flown.Clear();
		TakeOverIn = 0.0;
	}
}
