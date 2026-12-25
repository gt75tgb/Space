using System.Linq;
using Godot;

// Weak, but calls a squad every 16 seconds through one of its antennas. Which one
// comes next can be seen.
public partial class CommanderShip : Enemy
{
	private const double CallPause = 16.0;
	private const double FirstCall = 6.0;
	private const double WarningTime = 5.0;

	private const float KeepDistance = 950f;

	// Without any antenna it fights itself
	private const float LonelyDistance = 480f;
	private const float LonelyFire = 2f;

	private double _callIn = FirstCall;
	private Antenna _next;
	private bool _isLonely;

	public override bool TakesTurns => false;

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Call(delta);

		Vector2 away = (GlobalPosition - Target.GlobalPosition).Normalized();
		float distance = _isLonely ? LonelyDistance : KeepDistance;

		Vector2 place = Run.Encounter.KeepInside(Target.GlobalPosition + away.Rotated(0.35f) * distance);

		// With its antennas it stays out of the fight
		if (_isLonely)
			FlyToFight(place, delta);
		else
			FlyToward(place, delta);

		TurnToward(-away, delta);
	}

	private void Call(double delta)
	{
		Antenna[] antennas = Run.Enemies.OfType<Antenna>().Where(antenna => antenna.IsAlive).ToArray();

		if (antennas.Length == 0)
		{
			if (_isLonely)
				return;

			_isLonely = true;
			SpeedFactor = 1.4f;
			Run.Say("No antennas left. Now the Commander has to fight alone", false);

			foreach (GunMountScript mount in Mounts)
				mount.Gun.FireRate *= LonelyFire;

			return;
		}

		_callIn -= delta;

		if (_next == null && _callIn <= WarningTime)
		{
			_next = antennas[GD.Randi() % (uint)antennas.Length];
			_next.Announce(WarningTime);
		}

		if (_callIn > 0.0)
			return;

		_callIn = CallPause;

		// Destroying it in time stops the squad
		if (IsInstanceValid(_next) && _next.IsAlive && !_next.IsQueuedForDeletion())
			_next.Call();

		_next = null;
	}
}
