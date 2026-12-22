using System.Collections.Generic;
using System.Linq;
using Godot;

// A small weapon that never fires. While it is on a ship, the shield of that ship
// charges faster, and so does the one of the closest teammate in its range. Every
// machine finds the teammate by itself, so nothing is sent. Only the host charges.
public partial class ShieldCharger : Gun
{
	// How much faster shields charge, as a part of their normal speed
	[Export]
	public float Boost = 0.2f;

	// Another teammate has to be this much closer, so that it doesn't jump
	// between two of them all the time
	private const float Loyalty = 80f;

	private const double GlowTime = 4.0;

	private class Link
	{
		public ChargeLine Line;
		public double TimeLeft;
	}

	private readonly Dictionary<Ship, Link> _links = new();
	private bool _isWorking;

	// Set before it enters the tree
	public Ship Ship { get; set; }
	public GunMountScript Mount { get; set; }

	// Who it turns to, null when nobody is close enough
	public Ship Closest { get; private set; }

	// Nothing to fire
	public override bool TryFire(bool triggerHeld, double delta) => false;

	// How much faster that ship charges because of this one
	public float GetBoost(Ship ship)
	{
		bool helps = ship == Ship
			? _isWorking
			: _links.TryGetValue(ship, out Link link) && link.TimeLeft > 0.0;

		return helps ? Boost * DamageFactor : 0f;
	}

	public override void _PhysicsProcess(double delta)
	{
		// Not while a Breacher holds on to it
		_isWorking = !Ship.IsBlocked(Mount);

		List<Ship> close = _isWorking ? FindTeammates() : new List<Ship>();
		Closest = close.FirstOrDefault();

		foreach (Ship gone in _links.Keys.Where(ship => !IsInstanceValid(ship)).ToArray())
			_links.Remove(gone);

		foreach (Ship ship in close)
		{
			if (!_links.TryGetValue(ship, out Link link))
			{
				link = new Link { Line = new ChargeLine { From = this, To = ship } };
				_links[ship] = link;
				AddChild(link.Line);
			}

			link.TimeLeft = Upgrades.HasFlag(Upgrade.Afterglow) ? GlowTime : 0.05;
		}

		foreach (var pair in _links)
		{
			pair.Value.Line.IsOn = close.Contains(pair.Key);

			if (!pair.Value.Line.IsOn)
				pair.Value.TimeLeft -= delta;
		}
	}

	private List<Ship> FindTeammates()
	{
		float range = Mount.Weapon.AutoRange * ReachFactor;

		return Ship.Run.Ships
			.Where(other => other != Ship && other.Shield != null && !other.IsQueuedForDeletion())
			.Select(other => (Ship: other, Distance: other.GlobalPosition.DistanceTo(GlobalPosition)))
			.Where(other => other.Distance < range)
			.OrderBy(other => other.Distance - (other.Ship == Closest ? Loyalty : 0f))
			.Take(Upgrades.HasFlag(Upgrade.TwoAtOnce) ? 2 : 1)
			.Select(other => other.Ship)
			.ToList();
	}
}
