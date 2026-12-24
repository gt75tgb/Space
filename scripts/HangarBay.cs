using System;
using Godot;

// Host only. Keeps one wing complete: lets all of it out when the fight starts, and
// builds a new craft whenever one is lost.
public class HangarBay
{
	private const double LaunchPause = 0.25;
	private const float DropRoom = 20f;

	private readonly Run _run;
	private readonly Node2D _home;
	private readonly long _ownerId;
	private readonly PackedScene _craft;
	private readonly int _size;
	private readonly double _buildTime;
	private readonly float _power;

	private int _launched;
	private double _launchIn = LaunchPause;

	// Whether there is a spare craft, and takes it. Always without this.
	public Func<bool> TakeSpare { get; init; }

	// Where they come out, seen from the middle of the ship
	public Vector2 Exit { get; init; }

	// For a hangar that isn't a part of the ship itself: where they fly first
	public Func<Enemy, Vector2> FliesTo { get; init; }

	public Wing Wing { get; }

	// Off while its wing has to stay inside, see FlightDeck
	public bool MayLaunch { get; set; } = true;

	// All of them came out, and none of them is left
	public bool IsSpent => _launched >= _size && Wing.Craft.Count == 0;

	public HangarBay(
		Run run,
		Node2D home,
		long ownerId,
		int mountIndex,
		PackedScene craft,
		int size,
		double buildTime,
		float power = 1f,
		Upgrade upgrades = Upgrade.None,
		int itemId = Attacker.Other)
	{
		_run = run;
		_home = home;
		_ownerId = ownerId;
		_craft = craft;
		_size = size;
		_buildTime = buildTime;
		_power = power;
		Wing = run.Wings.Create(ownerId, mountIndex, home, upgrades, itemId);
		Wing.LandsAt = () => _home.ToGlobal(Exit);
		Wing.Landed = Land;
	}

	public void Tick(double delta)
	{
		if (!MayLaunch)
		{
			Refill(delta);
			return;
		}

		bool isFirst = _launched < _size;

		// Those that were inside don't have to be built
		if (isFirst)
			_launchIn = Math.Min(_launchIn, LaunchPause);

		if (!isFirst && Wing.Craft.Count >= _size)
		{
			_launchIn = _buildTime;
			return;
		}

		_launchIn -= delta;

		if (_launchIn > 0.0 ||
			(_ownerId == 0 && !_run.Wings.HasRoomForEnemies) ||
			(!isFirst && TakeSpare?.Invoke() == false))
		{
			return;
		}

		_launched++;
		_launchIn = _launched < _size ? LaunchPause : _buildTime;
		Launch();
	}

	// Craft that were lost are also built while the others are inside
	private void Refill(double delta)
	{
		if (_launched <= Wing.Craft.Count)
		{
			_launchIn = _buildTime;
			return;
		}

		_launchIn -= delta;

		if (_launchIn > 0.0 || TakeSpare?.Invoke() == false)
			return;

		_launchIn = _buildTime;
		_launched--;
	}

	// It can start again without a spare one
	private void Land(WingCraft craft)
	{
		_launched--;
		Wing.Craft.Remove(craft);
		_run.RemoveEnemy(craft);
	}

	private void Launch()
	{
		var craft = (WingCraft)_run.SpawnEnemy(
			_craft,
			_home.ToGlobal(Exit + new Vector2((float)GD.RandRange(-DropRoom, DropRoom), 0f)),
			_home.GlobalRotation + (float)GD.RandRange(-0.5, 0.5),
			ownerId: _ownerId
		);

		craft.PassDamage *= _power;
		craft.CraftDamage *= _power;
		craft.Wing = Wing;
		craft.LeavesTo = FliesTo?.Invoke(craft);
		Wing.Craft.Add(craft);
	}
}
